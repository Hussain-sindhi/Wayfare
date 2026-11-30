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
  Paid: 'paid',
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
      gap: 6px;
      padding: 3px 10px 3px 8px;
      border: 1px solid transparent;
      border-radius: 999px;
      font-size: 12px;
      font-weight: 600;
      line-height: 1.3;
      white-space: nowrap;
    }
    .dot { width: 6px; height: 6px; border-radius: 50%; background: currentColor; }
    .tone-good { color: #15803d; background: #dcfce7; border-color: #bbf7d0; }
    .tone-paid { color: #14532d; background: #bbf7d0; border-color: #86efac; }
    .tone-warn { color: #a16207; background: #fef3c7; border-color: #fde68a; }
    .tone-bad { color: #b91c1c; background: #fee2e2; border-color: #fecaca; }
    .tone-info { color: #1d4ed8; background: #dbeafe; border-color: #bfdbfe; }
    .tone-neutral { color: #334155; background: #f1f5f9; border-color: #e2e8f0; }
    .tone-muted { color: #64748b; background: #f8fafc; border-color: #e2e8f0; }
  `,
})
export class StatusBadgeComponent {
  readonly status = input.required<string>();
  protected readonly tone = computed(() => TONES[this.status()] ?? 'neutral');
  protected readonly label = computed(() => humanize(this.status()));
}
