import { ChangeDetectionStrategy, Component, ElementRef, input, output, viewChild } from '@angular/core';

/**
 * Confirmation built on the native <dialog> element. showModal() gives us a
 * focus trap, Escape-to-close, an inert background and focus restoration
 * for free, so no ARIA or custom keyboard code is needed.
 */
@Component({
  selector: 'app-confirm-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog class="dialog" aria-labelledby="confirm-title" aria-describedby="confirm-message" (close)="onClose()">
      <h2 id="confirm-title" class="dialog__title">{{ heading() }}</h2>
      <p id="confirm-message">{{ message() }}</p>
      <div class="dialog__actions">
        <button type="button" class="btn btn--secondary" (click)="close(false)" autofocus>Cancel</button>
        <button type="button" class="btn btn--danger" (click)="close(true)">{{ confirmLabel() }}</button>
      </div>
    </dialog>
  `,
})
export class ConfirmDialog {
  readonly heading = input('Are you sure?');
  readonly message = input.required<string>();
  readonly confirmLabel = input('Delete');
  readonly confirmed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private result = false;

  open(): void {
    this.result = false;
    this.dialog().nativeElement.showModal?.();
  }

  protected close(confirm: boolean): void {
    this.result = confirm;
    this.dialog().nativeElement.close?.();
    // jsdom (unit tests) has no <dialog> support, so emit directly when close() is unavailable.
    if (!this.dialog().nativeElement.close) this.onClose();
  }

  protected onClose(): void {
    if (this.result) this.confirmed.emit();
    this.result = false;
  }
}
