import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { finalize } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { MoneyPipe } from '../../shared/money.pipe';
import { CATEGORY_META, ExpenseCategory, ExpenseItem } from './expense.models';
import { ExpenseService } from './expense.service';

@Component({
  selector: 'wf-claim-items-list',
  imports: [DatePipe, MatButtonModule, MatIconModule, MatProgressSpinnerModule, MatTooltipModule, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (items().length === 0) {
      <p class="muted none">No expense items yet.</p>
    } @else {
      <ul class="list">
        @for (item of items(); track item.id) {
          <li class="item" [class.is-flagged]="item.isPolicyViolation">
            <span class="item__icon"><mat-icon>{{ meta(item.category).icon }}</mat-icon></span>

            <div class="item__main">
              <div class="item__title">
                <strong>{{ meta(item.category).label }}</strong>
                <span class="muted small">{{ item.expenseDate | date: 'd MMM y' }}</span>
                @if (item.isPolicyViolation) {
                  <span class="tag tag--warn" matTooltip="Exceeds category or grade policy limit">
                    <mat-icon>warning_amber</mat-icon> Policy violation
                  </span>
                }
                @if (!item.hasReceipt && item.amountInBase > 500) {
                  <span class="tag tag--danger" matTooltip="Items over ₹500 require a receipt before submission">
                    Receipt missing
                  </span>
                }
              </div>

              @if (item.vendor || item.description) {
                <p class="muted item__sub">
                  @if (item.vendor) {
                    <span>{{ item.vendor }}</span>
                  }
                  @if (item.vendor && item.description) {
                    <span> · </span>
                  }
                  @if (item.description) {
                    <span>{{ item.description }}</span>
                  }
                </p>
              }

              <div class="item__tags">
                @if (item.currency !== 'INR') {
                  <span class="tag">
                    {{ item.amount | money: item.currency }} × {{ item.exchangeRate }}
                  </span>
                }

                @if (item.hasReceipt) {
                  <button
                    mat-stroked-button
                    type="button"
                    class="receipt-btn"
                    [disabled]="openingId() === item.id"
                    (click)="viewReceipt(item.id)"
                  >
                    @if (openingId() === item.id) {
                      <mat-spinner diameter="14" />
                    } @else {
                      <span>View receipt</span>
                    }
                    @if (openingId() !== item.id) {
                      <mat-icon>open_in_new</mat-icon>
                    }
                  </button>
                } @else {
                  <span class="muted small">No receipt</span>
                }
              </div>
            </div>

            <div class="item__end">
              <span class="item__cost">{{ item.amountInBase | money: 'INR' }}</span>

              @if (removable()) {
                <button
                  mat-icon-button
                  type="button"
                  class="item__remove"
                  aria-label="Remove expense item"
                  [disabled]="busy()"
                  (click)="remove.emit(item.id)"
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
    .item {
      display: flex;
      align-items: flex-start;
      gap: 14px;
      padding: 14px 16px;
      border: 1px solid var(--wf-outline);
      border-radius: var(--wf-radius);
      background: var(--wf-surface);
      transition: border-color 0.16s ease, box-shadow 0.16s ease;
    }
    .item:hover {
      border-color: var(--wf-outline-strong);
      box-shadow: var(--wf-shadow-sm);
    }
    .item.is-flagged {
      border-color: #fde68a;
      background: #fffdf5;
    }
    .item__icon {
      flex: none;
      width: 40px;
      height: 40px;
      display: grid;
      place-items: center;
      border-radius: 10px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
    }
    .item__main {
      display: grid;
      gap: 4px;
      min-width: 0;
      flex: 1;
      font-size: 14px;
    }
    .item__title {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 6px 10px;
    }
    .item__sub {
      margin: 0;
      font-size: 13px;
      line-height: 1.4;
      overflow-wrap: anywhere;
    }
    .item__tags {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 8px;
      margin-top: 4px;
    }
    .tag {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 2px 9px;
      border: 1px solid var(--wf-outline);
      border-radius: 999px;
      font-size: 11.5px;
      font-weight: 600;
      background: var(--wf-surface-subtle);
      color: var(--wf-text);
      font-variant-numeric: tabular-nums;
    }
    .tag--warn {
      border-color: #fde68a;
      background: var(--wf-warn-bg);
      color: var(--wf-warn);
    }
    .tag--warn mat-icon {
      width: 13px;
      height: 13px;
      font-size: 13px;
    }
    .tag--danger {
      border-color: #fecaca;
      background: var(--wf-danger-bg);
      color: var(--wf-danger);
    }
    .receipt-btn {
      height: 30px;
      padding: 0 10px;
      font-size: 12px;
      line-height: 1;
    }
    .receipt-btn mat-icon {
      width: 15px;
      height: 15px;
      font-size: 15px;
    }
    .item__end {
      display: flex;
      align-items: center;
      gap: 6px;
      flex: none;
    }
    .item__cost {
      font-size: 15px;
      font-weight: 700;
      font-variant-numeric: tabular-nums;
    }
    .item__remove { flex: none; color: var(--wf-muted); }
    .item__remove:hover { color: var(--wf-danger); }

    @media (max-width: 540px) {
      .item { flex-wrap: wrap; }
      .item__end { width: 100%; justify-content: space-between; padding-left: 54px; }
    }
  `,
})
export class ClaimItemsListComponent {
  private readonly service = inject(ExpenseService);
  private readonly notify = inject(NotifyService);

  readonly claimId = input.required<number>();
  readonly items = input.required<ExpenseItem[]>();
  readonly removable = input(false);
  readonly busy = input(false);
  readonly remove = output<number>();

  protected readonly openingId = signal<number | null>(null);

  protected meta(category: ExpenseCategory) {
    return CATEGORY_META[category] ?? { label: category, icon: 'receipt' };
  }

  protected viewReceipt(itemId: number): void {
    this.openingId.set(itemId);
    this.service
      .openReceipt(this.claimId(), itemId)
      .pipe(finalize(() => this.openingId.set(null)))
      .subscribe({
        next: (openedInTab) => {
          if (!openedInTab) this.notify.info('Popup was blocked — receipt downloaded instead.');
        },
        error: (err) => this.notify.error(getErrorMessage(err, 'Could not open the receipt.')),
      });
  }
}
