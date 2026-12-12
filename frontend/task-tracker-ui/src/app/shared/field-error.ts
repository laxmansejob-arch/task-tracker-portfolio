import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl } from '@angular/forms';
import { map, startWith, switchMap } from 'rxjs';
import { errorMessage } from './form-errors';

/**
 * Renders the first error of a form control as text. The input it belongs to
 * points here with aria-describedby="<id>" and sets aria-invalid, so screen
 * readers read the message when the field is focused (WCAG 3.3.1).
 * The element always exists (empty when valid) so aria-describedby never dangles.
 */
@Component({
  selector: 'app-field-error',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<p class="field-error" [id]="id()">
    @if (message(); as text) {
      <span class="field-error__icon" aria-hidden="true">!</span>{{ text }}
    }
  </p>`,
})
export class FieldError {
  readonly control = input.required<AbstractControl>();
  readonly id = input.required<string>();
  readonly label = input.required<string>();

  /** Re-evaluates whenever the control emits any event (value, status, touched). */
  private readonly state = toSignal(
    toObservable(this.control).pipe(
      switchMap((c) => c.events.pipe(startWith(null), map(() => ({ errors: c.errors, show: c.invalid && c.touched })))),
    ),
  );

  protected readonly message = computed(() => {
    const state = this.state();
    return state?.show ? errorMessage(state.errors, this.label()) : '';
  });
}
