import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { applyServerErrors, describeError } from '../../../core/models/problem-details';
import { Project } from '../../../core/models/project.model';
import { STATUS_LABELS, SaveTaskRequest, TASK_PRIORITIES, TASK_STATUSES, TaskPriority, TaskStatus } from '../../../core/models/task.model';
import { AnnouncerService } from '../../../core/services/announcer.service';
import { ProjectService } from '../../../core/services/project.service';
import { TaskService } from '../../../core/services/task.service';
import { ErrorSummary } from '../../../shared/error-summary';
import { FieldError } from '../../../shared/field-error';
import { FieldErrorItem, collectErrors } from '../../../shared/form-errors';

const optionalNumber = (v: unknown) => (v == null || v === '' ? undefined : numberAttribute(v));

const FIELDS: Record<string, [string, string]> = {
  projectId: ['task-project', 'Project'],
  title: ['task-title', 'Title'],
  description: ['task-description', 'Description'],
  status: ['task-status', 'Status'],
  priority: ['task-priority-Low', 'Priority'],
  dueDate: ['task-due', 'Due date'],
};

@Component({
  selector: 'app-task-form',
  imports: [ReactiveFormsModule, RouterLink, FieldError, ErrorSummary],
  templateUrl: './task-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskForm implements OnInit {
  /** :id route param on /tasks/:id/edit. */
  readonly id = input(undefined, { transform: optionalNumber });
  /** ?projectId= query param, pre-selects the project when adding from a project page. */
  readonly projectId = input(undefined, { transform: optionalNumber });

  private readonly fb = inject(FormBuilder);
  private readonly taskService = inject(TaskService);
  private readonly projectService = inject(ProjectService);
  private readonly announcer = inject(AnnouncerService);
  private readonly router = inject(Router);

  protected readonly statuses = TASK_STATUSES;
  protected readonly priorities = TASK_PRIORITIES;
  protected readonly statusLabels = STATUS_LABELS;

  protected readonly isEdit = computed(() => this.id() !== undefined);
  protected readonly projects = signal<Project[]>([]);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected readonly submitError = signal('');
  protected readonly errors = signal<FieldErrorItem[]>([]);

  protected readonly form = this.fb.nonNullable.group({
    projectId: ['', [Validators.required]],
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(2000)]],
    status: ['ToDo' as TaskStatus, [Validators.required]],
    priority: ['Medium' as TaskPriority, [Validators.required]],
    dueDate: [''],
  });

  ngOnInit(): void {
    this.projectService.getAll().subscribe({
      next: (projects) => this.projects.set(projects),
      error: (err) => this.loadError.set(describeError(err)),
    });

    const preselected = this.projectId();
    if (preselected !== undefined) this.form.controls.projectId.setValue(String(preselected));

    const id = this.id();
    if (id === undefined) return;
    this.taskService.getById(id).subscribe({
      next: (t) => this.form.setValue({
        projectId: String(t.projectId),
        title: t.title,
        description: t.description ?? '',
        status: t.status,
        priority: t.priority,
        dueDate: t.dueDate ?? '',
      }),
      error: (err) => this.loadError.set(describeError(err)),
    });
  }

  protected invalid(name: keyof typeof this.form.controls): boolean {
    const c = this.form.controls[name];
    return c.invalid && c.touched;
  }

  protected submit(): void {
    this.submitError.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errors.set(collectErrors(this.form, FIELDS));
      return;
    }
    this.errors.set([]);

    const v = this.form.getRawValue();
    const request: SaveTaskRequest = {
      projectId: Number(v.projectId),
      title: v.title.trim(),
      description: v.description.trim() || null,
      status: v.status,
      priority: v.priority,
      dueDate: v.dueDate || null,
    };

    this.saving.set(true);
    const id = this.id();
    const save$ = id === undefined ? this.taskService.create(request) : this.taskService.update(id, request);
    save$.subscribe({
      next: (task) => {
        this.announcer.announce(`Task "${task.title}" saved.`);
        this.router.navigate(['/tasks']);
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        if (applyServerErrors(this.form, err)) this.errors.set(collectErrors(this.form, FIELDS));
        else this.submitError.set(describeError(err));
      },
    });
  }
}
