import { AbstractControl, FormGroup, ValidationErrors } from '@angular/forms';

/** One message per error type, shared by inline field errors and the error summary. */
export function errorMessage(errors: ValidationErrors | null, label: string): string {
  if (!errors) return '';
  if (errors['required']) return `${label} is required.`;
  if (errors['maxlength']) return `${label} must be ${errors['maxlength'].requiredLength} characters or fewer.`;
  if (errors['dateOrder']) return errors['dateOrder'];
  if (errors['server']) return errors['server'];
  return `${label} is not valid.`;
}

export interface FieldErrorItem {
  /** id of the input, used to link from the summary to the field. */
  fieldId: string;
  message: string;
}

/**
 * Lists the invalid controls of a form in display order.
 * `fields` maps control names to [input id, human label].
 */
export function collectErrors(form: FormGroup, fields: Record<string, [string, string]>): FieldErrorItem[] {
  return Object.entries(fields)
    .map(([name, [fieldId, label]]) => ({ control: form.get(name) as AbstractControl | null, fieldId, label }))
    .filter((f) => f.control?.invalid)
    .map((f) => ({ fieldId: f.fieldId, message: errorMessage(f.control!.errors, f.label) }));
}
