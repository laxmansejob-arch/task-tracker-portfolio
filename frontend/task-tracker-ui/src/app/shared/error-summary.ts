import { ChangeDetectionStrategy, Component, ElementRef, afterRenderEffect, input, viewChild } from '@angular/core';
import { FieldErrorItem } from './form-errors';

/**
 * Shown after a failed submit. It receives focus so keyboard and screen reader
 * users learn about every problem at once, and each link jumps to its field
 * (WCAG 3.3.1 Error Identification, 3.3.3 Error Suggestion).
 */
@Component({
  selector: 'app-error-summary',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (errors().length) {
      <div #summary class="error-summary" tabindex="-1" aria-labelledby="error-summary-title">
        <h2 id="error-summary-title" class="error-summary__title">
          {{ errors().length === 1 ? 'There is a problem' : 'There are ' + errors().length + ' problems' }}
        </h2>
        <ul>
          @for (error of errors(); track error.fieldId) {
            <li><a [href]="'#' + error.fieldId" (click)="focusField($event, error.fieldId)">{{ error.message }}</a></li>
          }
        </ul>
      </div>
    }
  `,
})
export class ErrorSummary {
  readonly errors = input.required<FieldErrorItem[]>();
  private readonly summary = viewChild<ElementRef<HTMLElement>>('summary');

  constructor() {
    // Each time a new, non-empty list renders, move focus to the summary.
    afterRenderEffect(() => {
      if (this.errors().length) this.summary()?.nativeElement.focus();
    });
  }

  protected focusField(event: Event, fieldId: string): void {
    event.preventDefault(); // a bare "#id" link would go through the router
    const field = document.getElementById(fieldId);
    field?.focus();
    field?.scrollIntoView({ block: 'center' });
  }
}
