import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, input, numberAttribute, signal, viewChild } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { describeError } from '../../../core/models/problem-details';
import { Project } from '../../../core/models/project.model';
import { Task } from '../../../core/models/task.model';
import { AnnouncerService } from '../../../core/services/announcer.service';
import { ProjectService } from '../../../core/services/project.service';
import { TaskService } from '../../../core/services/task.service';
import { ConfirmDialog } from '../../../shared/confirm-dialog';
import { PriorityBadge, StatusBadge } from '../../../shared/status-badge';

@Component({
  selector: 'app-project-detail',
  imports: [RouterLink, DatePipe, StatusBadge, PriorityBadge, ConfirmDialog],
  templateUrl: './project-detail.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectDetail implements OnInit {
  /** Bound from the :id route parameter (withComponentInputBinding). */
  readonly id = input.required({ transform: numberAttribute });

  private readonly projectService = inject(ProjectService);
  private readonly taskService = inject(TaskService);
  private readonly announcer = inject(AnnouncerService);
  private readonly router = inject(Router);

  protected readonly project = signal<Project | null>(null);
  protected readonly tasks = signal<Task[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly confirmDialog = viewChild.required(ConfirmDialog);

  ngOnInit(): void {
    forkJoin({
      project: this.projectService.getById(this.id()),
      tasks: this.taskService.search({ projectId: this.id(), pageSize: 100 }),
    }).subscribe({
      next: ({ project, tasks }) => {
        this.project.set(project);
        this.tasks.set(tasks.items);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(describeError(err));
        this.loading.set(false);
      },
    });
  }

  protected deleteProject(): void {
    const project = this.project();
    if (!project) return;
    this.projectService.delete(project.id).subscribe({
      next: () => {
        this.announcer.announce(`Project "${project.name}" deleted.`);
        this.router.navigate(['/projects']);
      },
      error: (err) => this.error.set(describeError(err)),
    });
  }
}
