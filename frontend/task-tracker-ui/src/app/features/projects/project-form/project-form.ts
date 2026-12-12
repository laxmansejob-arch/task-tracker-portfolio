import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { applyServerErrors, describeError } from '../../../core/models/problem-details';
import { SaveProjectRequest } from '../../../core/models/project.model';
import { AnnouncerService } from '../../../core/services/announcer.service';
import { ProjectService } from '../../../core/services/project.service';
import { ErrorSummary } from '../../../shared/error-summary';
import { FieldError } from '../../../shared/field-error';
import { FieldErrorItem, collectErrors } from '../../../shared/form-errors';

/** Due date must not be before the start date. Mirrors the API's FluentValidation rule. */
export function dueAfterStart(control: AbstractControl): ValidationErrors | null {
  const start = control.parent?.get('startDate')?.value as string | undefined;
  const due = control.value as string | null;
  return start && due && due < start ? { dateOrder: 'Due date must be on or after the start date.' } : null;
}

const FIELDS: Record<string, [string, string]> = {
  name: ['project-name', 'Name'],
  description: ['project-description', 'Description'],
  startDate: ['project-start', 'Start date'],
  dueDate: ['project-due', 'Due date'],
};

@Component({
  selector: 'app-project-form',
  imports: [ReactiveFormsModule, RouterLink, FieldError, ErrorSummary],
  templateUrl: './project-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProjectForm implements OnInit {
  /** Present on /projects/:id/edit, absent on /projects/new. */
  readonly id = input(undefined, { transform: (v: unknown) => (v == null ? undefined : numberAttribute(v)) });

  private readonly fb = inject(FormBuilder);
  private readonly projectService = inject(ProjectService);
  private readonly announcer = inject(AnnouncerService);
  private readonly router = inject(Router);

  protected readonly isEdit = computed(() => this.id() !== undefined);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected readonly submitError = signal('');
  protected readonly errors = signal<FieldErrorItem[]>([]);

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(1000)]],
    startDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
    dueDate: ['', [dueAfterStart]],
  });

  constructor() {
    // Re-check the due date whenever the start date moves.
    this.form.controls.startDate.valueChanges.subscribe(() => this.form.controls.dueDate.updateValueAndValidity());
  }

  ngOnInit(): void {
    const id = this.id();
    if (id === undefined) return;
    this.projectService.getById(id).subscribe({
      next: (p) => this.form.setValue({
        name: p.name,
        description: p.description ?? '',
        startDate: p.startDate,
        dueDate: p.dueDate ?? '',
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
    const request: SaveProjectRequest = {
      name: v.name.trim(),
      description: v.description.trim() || null,
      startDate: v.startDate,
      dueDate: v.dueDate || null,
    };

    this.saving.set(true);
    const id = this.id();
    const save$ = id === undefined ? this.projectService.create(request) : this.projectService.update(id, request);
    save$.subscribe({
      next: (project) => {
        this.announcer.announce(`Project "${project.name}" saved.`);
        this.router.navigate(['/projects', project.id]);
      },
      error: (err: unknown) => {
        this.saving.set(false);
        if (err instanceof HttpErrorResponse && err.status === 409) {
          this.form.controls.name.setErrors({ server: describeError(err) });
          this.errors.set(collectErrors(this.form, FIELDS));
        } else if (applyServerErrors(this.form, err)) {
          this.errors.set(collectErrors(this.form, FIELDS));
        } else {
          this.submitError.set(describeError(err));
        }
      },
    });
  }
}
