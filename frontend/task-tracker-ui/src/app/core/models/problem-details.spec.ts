import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { applyServerErrors, describeError } from './problem-details';

describe('problem-details helpers', () => {
  it('maps API validation keys (PascalCase) to form controls (camelCase)', () => {
    const form = new FormGroup({ name: new FormControl(''), dueDate: new FormControl('') });
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { Name: ['Name taken.'], DueDate: ['Too early.'], Unknown: ['ignored'] } },
    });

    expect(applyServerErrors(form, error)).toBe(true);
    expect(form.controls.name.errors).toEqual({ server: 'Name taken.' });
    expect(form.controls.dueDate.touched).toBe(true);
  });

  it('ignores non-400 errors', () => {
    const form = new FormGroup({ name: new FormControl('') });
    expect(applyServerErrors(form, new HttpErrorResponse({ status: 500 }))).toBe(false);
  });

  it('describes network failures, ProblemDetails and unknown errors', () => {
    expect(describeError(new HttpErrorResponse({ status: 0 }))).toContain('Cannot reach the server');
    expect(describeError(new HttpErrorResponse({ status: 404, error: { detail: 'Task with id 9 was not found.' } })))
      .toBe('Task with id 9 was not found.');
    expect(describeError(new Error('boom'))).toBe('Something went wrong. Please try again.');
  });
});
