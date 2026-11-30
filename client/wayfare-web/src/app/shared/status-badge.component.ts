import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { humanize } from './format';

const TONES: Record<string, string> = {
  Draft: 'neutral',
  Submitted: 'warn',
  InApproval: 'warn',
  Approved: 'good',
  Rejected: 'bad',
  Cancelled: 'muted',
  ItineraryRecorded: 'info',
  Completed: 'good',
  Pending: 'warn',
  Skipped: 'muted',
  FinanceReview: 'info',
  Paid: 'good',
  Open: 'info',
  InProgress: 'warn',
  Resolved: 'good',
  Closed: 'muted',
};

@Component({
  selector: 'wf-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge" [class]="'badge tone-' + tone()"><span class="dot"></span>{{ label() }}</span>`,
  styles: `
    :host { display: inline-block; }
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 7px;
      padding: 4px 12px 4px 10px;
      border-radius: 999px;
      font-size: 12px;
      font-weight: 600;
      white-space: nowrap;
    }
    .dot { width: 7px; height: 7px; border-radius: 50%; background: currentColor; }
    .tone-good { color: #1e6b3a; background: #e3f4ea; }
    .tone-warn { color: #8a5a00; background: #fff3d6; }
    .tone-bad { color: #b3261e; background: #fde7e5; }
    .tone-info { color: #0b57a4; background: #e1effe; }
    .tone-neutral { color: #475467; background: #eef0f4; }
    .tone-muted { color: #667085; background: #f2f4f7; }
  `,
})
export class StatusBadgeComponent {
  readonly status = input.required<string>();
  protected readonly tone = computed(() => TONES[this.status()] ?? 'neutral');
  protected readonly label = computed(() => humanize(this.status()));
}