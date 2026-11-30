import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

import { humanize } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { ItinerarySegment, MODE_ICONS, TravelMode } from './travel-request.models';

@Component({
  selector: 'wf-segment-list',
  imports: [DatePipe, MatIconModule, MatButtonModule, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (segments().length === 0) {
      <p class="muted none">No itinerary segments yet.</p>
    } @else {
      <ul class="list">
        @for (s of segments(); track s.id) {
          <li class="seg">
            <span class="seg__icon"><mat-icon>{{ icon(s.mode) }}</mat-icon></span>

            <div class="seg__main">
              @if (s.mode === 'Hotel') {
                <strong>{{ s.origin }}</strong>
                <span class="muted">
                  Check-in {{ s.departureAt | date: 'd MMM y' }} · Check-out {{ s.arrivalAt | date: 'd MMM y' }}
                </span>
              } @else {
                <strong>{{ s.origin }} → {{ s.destination }}</strong>
                <span class="muted">
                  {{ s.departureAt | date: 'd MMM y, HH:mm' }} → {{ s.arrivalAt | date: 'd MMM y, HH:mm' }}
                </span>
              }

              @if (s.travelClass || s.bookingReference) {
                <span class="seg__tags">
                  @if (s.travelClass) {
                    <span class="tag">{{ humanize(s.travelClass) }}</span>
                  }
                  @if (s.bookingReference) {
                    <span class="tag tag--ref">Ref {{ s.bookingReference }}</span>
                  }
                </span>
              }
            </div>

            <div class="seg__end">
              <span class="seg__cost">{{ s.estimatedCost | money: currency() }}</span>

              @if (removable()) {
                <button
                  mat-icon-button
                  type="button"
                  class="seg__remove"
                  aria-label="Remove segment"
                  [disabled]="busy()"
                  (click)="remove.emit(s.id)"
                >
                  <mat-icon>delete_outline</mat-icon>
                </button>
              }
            </div>
          </li>
        }
      </ul>
    }
  `,
  styles: `
    .list { display: grid; gap: 10px; margin: 0; padding: 0; list-style: none; }
    .none { margin: 0; padding: 10px 0; font-size: 13.5px; }
    .seg {
      display: flex;
      align-items: center;
      gap: 14px;
      padding: 14px 16px;
      border: 1px solid var(--wf-outline);
      border-radius: var(--wf-radius);
      background: var(--wf-surface);
      transition: border-color 0.16s ease, box-shadow 0.16s ease;
    }
    .seg:hover {
      border-color: var(--wf-outline-strong);
      box-shadow: var(--wf-shadow-sm);
    }
    .seg__icon {
      flex: none;
      width: 40px;
      height: 40px;
      display: grid;
      place-items: center;
      border-radius: 10px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
    }
    .seg__main { display: grid; gap: 3px; min-width: 0; flex: 1; font-size: 14px; }
    .seg__main .muted { font-size: 13px; }
    .seg__tags { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 2px; }
    .tag {
      padding: 2px 9px;
      border: 1px solid var(--wf-outline);
      border-radius: 999px;
      font-size: 11px;
      font-weight: 600;
      background: var(--wf-surface-subtle);
      color: var(--wf-text);
    }
    .tag--ref {
      border-color: #bfdbfe;
      background: var(--wf-info-bg);
      color: var(--wf-info);
    }
    .seg__end {
      display: flex;
      align-items: center;
      gap: 6px;
      flex: none;
    }
    .seg__cost { font-weight: 600; font-variant-numeric: tabular-nums; }
    .seg__remove { flex: none; color: var(--wf-muted); }
    .seg__remove:hover { color: var(--wf-danger); }

    @media (max-width: 520px) {
      .seg { align-items: flex-start; flex-wrap: wrap; }
      .seg__end { width: 100%; justify-content: space-between; padding-left: 54px; }
    }
  `,
})
export class SegmentListComponent {
  readonly segments = input.required<ItinerarySegment[]>();
  readonly currency = input('INR');
  readonly removable = input(false);
  readonly busy = input(false);
  readonly remove = output<number>();

  protected readonly humanize = humanize;
  protected icon(mode: TravelMode): string {
    return MODE_ICONS[mode] ?? 'more_horiz';
  }
}
