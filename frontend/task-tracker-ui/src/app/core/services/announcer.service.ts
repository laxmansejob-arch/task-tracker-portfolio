import { Injectable, signal } from '@angular/core';

/**
 * Sends short status messages ("Project saved") to a polite ARIA live region
 * rendered once in the app shell. The same text shows visually as a toast,
 * so sighted and screen reader users get the same feedback (WCAG 4.1.3).
 */
@Injectable({ providedIn: 'root' })
export class AnnouncerService {
  readonly message = signal('');
  private timer: ReturnType<typeof setTimeout> | undefined;

  announce(text: string, clearAfterMs = 5000): void {
    clearTimeout(this.timer);
    // Clear first so repeating the same message is still announced.
    this.message.set('');
    setTimeout(() => this.message.set(text), 50);
    this.timer = setTimeout(() => this.message.set(''), clearAfterMs);
  }

  clear(): void {
    clearTimeout(this.timer);
    this.message.set('');
  }
}
