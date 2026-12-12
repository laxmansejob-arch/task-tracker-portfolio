import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';

/** RFC 9457 error body returned by the API's global exception handler. */
export interface ProblemDetails {
  status?: number;
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Turns any HTTP failure into one sentence suitable for an alert. */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'Cannot reach the server. Check that the API is running and try again.';
    const problem = error.error as ProblemDetails | null;
    if (problem?.detail) return problem.detail;
    if (problem?.title) return problem.title;
  }
  return 'Something went wrong. Please try again.';
}

/**
 * Copies server-side validation errors (keys like "Name") onto the matching
 * form controls ("name") so they show next to the field, like client-side errors.
 * Returns true when at least one error was mapped to a field.
 */
export function applyServerErrors(form: FormGroup, error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse) || error.status !== 400) return false;
  const errors = (error.error as ProblemDetails | null)?.errors ?? {};
  let mapped = false;
  for (const [key, messages] of Object.entries(errors)) {
    const control = form.get(key.charAt(0).toLowerCase() + key.slice(1));
    if (control && messages.length) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
      mapped = true;
    }
  }
  return mapped;
}
