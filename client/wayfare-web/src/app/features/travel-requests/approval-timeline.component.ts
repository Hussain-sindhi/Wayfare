import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

import { humanize } from '../../shared/format';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { ApprovalDecision, ApprovalStep } from './travel-request.models';

const ICONS: Record<ApprovalDecision, string> = {
  Pending: 'hourglass_top',
  Approved: 'check_circle',
  Rejected: 'cancel',
  Skipped: 'remove_circle_outline',
};

@Component({
  selector: 'wf-approval-timeline',
  imports: [DatePipe, MatIconModule, StatusBadgeComponent, UtcPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (sorted().length === 0) {
      <p class="muted none">The approval chain is created when the request is submitted.</p>
    } @else {
      <ol class="tl">
        @for (s of sorted(); track s.id; let i = $index) {
          <li class="tl__item" [class]="'tl__item tone-' + s.decision.toLowerCase()" [class.is-current]="s.id === currentId()" [style.--i]="i">
            <span class="tl__marker"><mat-icon>{{ icon(s.decision) }}</mat-icon></span>

            <div class="tl__body">
              <div class="tl__top">
                <strong>{{ humanize(s.role) }}</strong>
                <wf-status-badge [status]="s.decision" />
              </div>

              <span class="muted">{{ s.approverName ?? 'Approver' }}</span>

              @if (s.decidedAt) {
                <span class="muted small">Decided {{ s.decidedAt | utc | date: 'd MMM y, HH:mm' }}</span>
              } @else if (s.dueAt && s.decision === 'Pending') {
                <span class="small">Waiting · due {{ s.dueAt | utc | date: 'd MMM y, HH:mm' }}</span>
              } @else if (s.decision === 'Pending') {
                <span class="muted small">Starts after the previous step</span>
              }

              @if (s.comments) {
                <p class="tl__comment">“{{ s.comments }}”</p>
              }
            </div>
          </li>
        }
      </ol>
    }
  `,
  styles: `
    .none { margin: 0; }
    .tl { margin: 0; padding: 0; list-style: none; }
    .tl__item {
      position: relative;
      display: flex;
      gap: 14px;
      padding-bottom: 22px;
      opacity: 0;
      animation: wf-fade-up 0.45s var(--wf-ease) forwards;
      animation-delay: calc(var(--i, 0) * 90ms);
    }
    .tl__item:last-child { padding-bottom: 0; }
    .tl__item::before {
      content: '';
      position: absolute;
      left: 17px;
      top: 38px;
      bottom: 2px;
      width: 2px;
      background: var(--wf-outline);
    }
    .tl__item:last-child::before { display: none; }

    .tl__marker {
      position: relative;
      z-index: 1;
      flex: none;
      width: 36px;
      height: 36px;
      display: grid;
      place-items: center;
      border-radius: 50%;
      background: #eef0f4;
      color: #667085;
    }
    .tl__marker mat-icon { font-size: 20px; width: 20px; height: 20px; }
    .tone-approved .tl__marker { background: #e3f4ea; color: #1e6b3a; }
    .tone-rejected .tl__marker { background: #fde7e5; color: #b3261e; }
    .tone-pending .tl__marker { background: #fff3d6; color: #8a5a00; }
    .tone-approved::before { background: #9fd3b2; }

    .is-current .tl__marker { animation: pulse 1.8s ease-in-out infinite; }
    @keyframes pulse {
      0%, 100% { box-shadow: 0 0 0 0 rgba(183, 120, 0, 0.35); }
      50% { box-shadow: 0 0 0 8px rgba(183, 120, 0, 0); }
    }

    .tl__body { display: grid; gap: 3px; min-width: 0; font-size: 14px; }
    .tl__top { display: flex; align-items: center; flex-wrap: wrap; gap: 10px; }
    .small { font-size: 12px; }
    .tl__comment {
      margin: 6px 0 0;
      padding: 8px 12px;
      border-left: 3px solid var(--wf-outline);
      border-radius: 0 8px 8px 0;
      background: var(--wf-surface-alt);
      font-size: 13px;
      font-style: italic;
    }
  `,
})
export class ApprovalTimelineComponent {
  readonly steps = input.required<ApprovalStep[]>();

  protected readonly sorted = computed(() => [...this.steps()].sort((a, b) => a.sequence - b.sequence));
  protected readonly currentId = computed(() => this.sorted().find((s) => s.decision === 'Pending')?.id ?? null);

  protected readonly humanize = humanize;
  protected icon(decision: ApprovalDecision): string {
    return ICONS[decision];
  }
}