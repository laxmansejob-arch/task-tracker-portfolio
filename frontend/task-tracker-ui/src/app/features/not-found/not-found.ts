import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="empty-state">
      <h1 class="page-title">Page not found</h1>
      <p>The page you were looking for doesn't exist or has moved.</p>
      <a routerLink="/projects" class="btn btn--primary">Go to projects</a>
    </div>
  `,
})
export class NotFound {}
