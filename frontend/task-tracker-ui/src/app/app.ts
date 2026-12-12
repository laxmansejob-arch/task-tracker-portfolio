import { ChangeDetectionStrategy, Component, Injector, afterNextRender, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, skip } from 'rxjs';
import { AnnouncerService } from './core/services/announcer.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  protected readonly announcer = inject(AnnouncerService);
  private readonly injector = inject(Injector);

  constructor() {
    // In a single-page app the browser doesn't move focus on navigation.
    // After each route change (not the first load) focus the new page's <h1>
    // so screen reader users hear where they are, and Tab starts from the content.
    inject(Router).events
      .pipe(filter((e) => e instanceof NavigationEnd), skip(1), takeUntilDestroyed())
      .subscribe(() => afterNextRender(() => this.focusPageHeading(), { injector: this.injector }));
  }

  private focusPageHeading(): void {
    const heading = document.querySelector<HTMLElement>('#main-content h1');
    if (!heading) return;
    heading.setAttribute('tabindex', '-1');
    heading.focus({ preventScroll: true });
  }

  protected skipToMain(event: Event): void {
    event.preventDefault(); // "#main-content" would otherwise be treated as a route
    const main = document.getElementById('main-content');
    main?.focus();
    main?.scrollIntoView();
  }
}
