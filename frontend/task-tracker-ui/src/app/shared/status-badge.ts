import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { STATUS_LABELS, TaskPriority, TaskStatus } from '../core/models/task.model';

/** Status shown as text plus color, never color alone (WCAG 1.4.1). */
@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge" [class]="'badge badge--' + status().toLowerCase()">{{ label() }}</span>`,
})
export class StatusBadge {
  readonly status = input.required<TaskStatus>();
  protected readonly label = computed(() => STATUS_LABELS[this.status()]);
}

@Component({
  selector: 'app-priority-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span [class]="'priority priority--' + priority().toLowerCase()">
    <span class="priority__dot" aria-hidden="true"></span>{{ priority() }}<span class="visually-hidden"> priority</span>
  </span>`,
})
export class PriorityBadge {
  readonly priority = input.required<TaskPriority>();
}
