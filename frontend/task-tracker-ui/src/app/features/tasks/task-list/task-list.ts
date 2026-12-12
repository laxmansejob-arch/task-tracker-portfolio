import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, of, switchMap, tap } from 'rxjs';
import { describeError } from '../../../core/models/problem-details';
import { Project } from '../../../core/models/project.model';
import {
  PagedResult, STATUS_LABELS, TASK_PRIORITIES, TASK_STATUSES, Task, TaskPriority, TaskQuery, TaskStatus,
} from '../../../core/models/task.model';
import { AnnouncerService } from '../../../core/services/announcer.service';
import { ProjectService } from '../../../core/services/project.service';
import { TaskService } from '../../../core/services/task.service';
import { ConfirmDialog } from '../../../shared/confirm-dialog';
import { PriorityBadge } from '../../../shared/status-badge';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-task-list',
  imports: [ReactiveFormsModule, RouterLink, DatePipe, PriorityBadge, ConfirmDialog],
  templateUrl: './task-list.html',
  styleUrl: './task-list.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskList {
  private readonly taskService = inject(TaskService);
  private readonly projectService = inject(ProjectService);
  private readonly announcer = inject(AnnouncerService);
  private readonly fb = inject(FormBuilder);

  protected readonly statuses = TASK_STATUSES;
  protected readonly priorities = TASK_PRIORITIES;
  protected readonly statusLabels = STATUS_LABELS;

  protected readonly filters = this.fb.nonNullable.group({
    search: [''],
    projectId: [''],
    status: [''],
    priority: [''],
  });

  /** Single source of truth for what is being shown; every change triggers a reload. */
  protected readonly query = signal<TaskQuery>({ page: 1, pageSize: PAGE_SIZE });
  protected readonly result = signal<PagedResult<Task> | null>(null);
  protected readonly projects = signal<Project[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly pendingDelete = signal<Task | null>(null);
  protected readonly confirmDialog = viewChild.required(ConfirmDialog);

  protected readonly rangeText = computed(() => {
    const r = this.result();
    if (!r || r.totalCount === 0) return 'No tasks match these filters.';
    const first = (r.page - 1) * r.pageSize + 1;
    const last = Math.min(r.page * r.pageSize, r.totalCount);
    return `Showing ${first}–${last} of ${r.totalCount} tasks`;
  });

  constructor() {
    this.projectService.getAll().pipe(takeUntilDestroyed()).subscribe({
      next: (p) => this.projects.set(p),
      error: () => this.projects.set([]),
    });

    // Filters → query. Search is debounced so typing doesn't fire a request per key.
    this.filters.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged((a, b) => JSON.stringify(a) === JSON.stringify(b)), takeUntilDestroyed())
      .subscribe((f) => {
        this.query.set({
          search: f.search?.trim() || null,
          projectId: f.projectId ? Number(f.projectId) : null,
          status: (f.status || null) as TaskStatus | null,
          priority: (f.priority || null) as TaskPriority | null,
          page: 1,
          pageSize: PAGE_SIZE,
        });
      });

    // Query → API. switchMap cancels an in-flight request when the query changes.
    toObservable(this.query)
      .pipe(
        tap(() => { this.loading.set(true); this.error.set(''); }),
        switchMap((q) => this.taskService.search(q).pipe(
          catchError((err) => { this.error.set(describeError(err)); return of(null); }),
        )),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });
  }

  protected goToPage(page: number): void {
    this.query.update((q) => ({ ...q, page }));
  }

  protected clearFilters(): void {
    this.filters.reset();
  }

  protected reload(): void {
    this.query.update((q) => ({ ...q }));
  }

  protected changeStatus(task: Task, status: string): void {
    this.taskService.updateStatus(task.id, status as TaskStatus).subscribe({
      next: (updated) => {
        this.result.update((r) => r && { ...r, items: r.items.map((t) => (t.id === updated.id ? updated : t)) });
        this.announcer.announce(`"${task.title}" marked as ${STATUS_LABELS[updated.status]}.`);
      },
      error: (err) => this.error.set(describeError(err)),
    });
  }

  protected askDelete(task: Task): void {
    this.pendingDelete.set(task);
    this.confirmDialog().open();
  }

  protected confirmDelete(): void {
    const task = this.pendingDelete();
    if (!task) return;
    this.taskService.delete(task.id).subscribe({
      next: () => {
        this.announcer.announce(`Task "${task.title}" deleted.`);
        this.pendingDelete.set(null);
        this.reload();
      },
      error: (err) => this.error.set(describeError(err)),
    });
  }
}
