import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

import { humanize } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { ItinerarySegment, MODE_ICONS, TravelMode } from '../travel-requests/travel-request.models';

export interface SegmentBookingSave {
  segmentId: number;
  bookingReference: string;
}

@Component({
  selector: 'wf-booking-segments',
  imports: [
    DatePipe,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MoneyPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (segments().length === 0) {
      <p class="muted none">No itinerary segments.</p>
    } @else {
      <ul class="list">
        @for (s of segments(); track s.id) {
          <li class="seg">
            <div class="seg__top">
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

                <span class="seg__tags">
                  @if (s.travelClass) {
                    <span class="tag">{{ humanize(s.travelClass) }}</span>
                  }
                  @if (s.bookingReference) {
                    <span class="tag tag--ref">Ref: {{ s.bookingReference }}</span>
                  } @else {
                    <span class="tag tag--missing">No reference</span>
                  }
                </span>
              </div>

              <span class="seg__cost">{{ s.estimatedCost | money: currency() }}</span>
            </div>

            @if (editable()) {
              <div class="seg__edit">
                <mat-form-field appearance="outline" class="ref-field" subscriptSizing="dynamic">
                  <mat-label>Booking reference</mat-label>
                  <input
                    matInput
                    maxlength="50"
                    [ngModel]="draft(s.id)"
                    (ngModelChange)="setDraft(s.id, $event)"
                    placeholder="PNR / confirmation #"
                    [attr.aria-label]="'Booking reference for ' + s.origin"
                  />
                </mat-form-field>

                <button
                  mat-stroked-button
                  type="button"
                  class="na-chip"
                  [disabled]="savingSegmentId() === s.id || busy()"
                  (click)="fillNa(s.id)"
                  aria-label="Fill N/A booking reference"
                >
                  N/A
                </button>

                <button
                  mat-flat-button
                  type="button"
                  [disabled]="!canSave(s) || savingSegmentId() === s.id || busy()"
                  (click)="onSave(s.id)"
                >
                  @if (savingSegmentId() === s.id) {
                    <mat-spinner diameter="16" />
                  } @else {
                    <span>Save</span>
                  }
                </button>
              </div>
            }
          </li>
        }
      </ul>
    }
  `,
  styles: `
    .list { display: grid; gap: 10px; margin: 0; padding: 0; list-style: none; }
    .none { margin: 0; padding: 8px 0; font-size: 13.5px; }
    .seg {
      display: grid;
      gap: 12px;
      padding: 14px 16px;
      border: 1px solid var(--wf-outline);
      border-radius: var(--wf-radius);
      background: var(--wf-surface);
    }
    .seg__top { display: flex; align-items: center; gap: 14px; }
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
    .tag--missing {
      border-color: #fde68a;
      background: var(--wf-warn-bg);
      color: var(--wf-warn);
    }
    .seg__cost { font-weight: 600; font-variant-numeric: tabular-nums; flex: none; }
    .seg__edit {
      display: flex;
      align-items: center;
      gap: 8px;
      flex-wrap: wrap;
      padding-left: 54px;
    }
    .ref-field { flex: 1; min-width: 180px; max-width: 320px; }
    .na-chip { border-radius: 999px; min-width: 56px; }
    @media (max-width: 560px) {
      .seg__edit { padding-left: 0; }
      .ref-field { max-width: none; width: 100%; }
    }
  `,
})
export class BookingSegmentsComponent {
  readonly segments = input.required<ItinerarySegment[]>();
  readonly currency = input('INR');
  readonly editable = input(false);
  readonly busy = input(false);
  readonly savingSegmentId = input<number | null>(null);
  readonly saveBooking = output<SegmentBookingSave>();

  private readonly drafts = signal<Record<number, string>>({});
  protected readonly humanize = humanize;

  constructor() {
    effect(() => {
      const segs = this.segments();
      const next: Record<number, string> = {};
      for (const s of segs) {
        next[s.id] = s.bookingReference ?? '';
      }
      this.drafts.set(next);
    });
  }

  protected icon(mode: TravelMode): string {
    return MODE_ICONS[mode] ?? 'more_horiz';
  }

  protected draft(segmentId: number): string {
    return this.drafts()[segmentId] ?? '';
  }

  protected setDraft(segmentId: number, value: string): void {
    this.drafts.update((d) => ({ ...d, [segmentId]: value }));
  }

  protected fillNa(segmentId: number): void {
    this.setDraft(segmentId, 'N/A');
  }

  protected canSave(seg: ItinerarySegment): boolean {
    const val = this.draft(seg.id).trim();
    return val.length > 0 && val.length <= 50;
  }

  protected onSave(segmentId: number): void {
    const ref = this.draft(segmentId).trim();
    if (!ref || ref.length > 50) return;
    this.saveBooking.emit({ segmentId, bookingReference: ref });
  }
}
