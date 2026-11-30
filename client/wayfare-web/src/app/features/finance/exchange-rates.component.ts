import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { DatePipe, DecimalPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Subject, catchError, finalize, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { UtcPipe } from '../../shared/utc.pipe';
import { ExchangeRate } from '../expenses/expense.models';
import { ExpenseService } from '../expenses/expense.service';

// ──────────────────────────────────────────────────────────────────────────────
// Edit-rate dialog
// ──────────────────────────────────────────────────────────────────────────────

export interface RateDialogData {
  currency: string;
  rateToBase: number | null; // null = new entry
}

@Component({
  selector: 'wf-rate-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule, MatProgressSpinnerModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title>{{ isNew ? 'Add currency' : 'Edit rate — ' + data.currency }}</h2>
    <mat-dialog-content>
      @if (serverError()) {
        <div class="notice danger" role="alert">
          <mat-icon>error_outline</mat-icon>
          <span>{{ serverError() }}</span>
        </div>
      }
      <form [formGroup]="form" class="form">
        @if (isNew) {
          <mat-form-field appearance="outline" class="full">
            <mat-label>Currency code</mat-label>
            <input matInput formControlName="currency" maxlength="3" placeholder="USD" aria-label="Currency code (3 uppercase letters)" />
            @if (form.controls.currency.hasError('required')) {
              <mat-error>Currency code is required.</mat-error>
            }
            @if (form.controls.currency.hasError('pattern')) {
              <mat-error>Must be exactly 3 uppercase letters (not INR).</mat-error>
            }
          </mat-form-field>
        }
        <mat-form-field appearance="outline" class="full">
          <mat-label>Rate to INR (1 unit = ? INR)</mat-label>
          <input matInput type="number" formControlName="rateToBase" min="0.000001" max="999999" step="any" aria-label="Rate to base currency INR" />
          @if (form.controls.rateToBase.hasError('required')) {
            <mat-error>Rate is required.</mat-error>
          }
          @if (form.controls.rateToBase.hasError('min') || form.controls.rateToBase.hasError('max')) {
            <mat-error>Rate must be between 0 and 1,000,000.</mat-error>
          }
        </mat-form-field>
        <p class="muted hint">Existing claims keep the rate they were created with.</p>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="null">Cancel</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="save()">
        @if (saving()) { <mat-spinner diameter="16" /> } @else { <span>{{ isNew ? 'Add' : 'Save' }}</span> }
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .form { display: grid; gap: 4px; padding-top: 8px; min-width: min(380px, 80vw); }
    .full { width: 100%; }
    .hint { margin: 0; font-size: 12.5px; }
    .notice { display: flex; align-items: flex-start; gap: 10px; padding: 10px 14px; border: 1px solid #fecaca;
      border-radius: 10px; background: #fef2f2; color: #991b1b; font-size: 13px; margin-bottom: 12px; }
    .notice mat-icon { flex: none; color: #dc2626; font-size: 18px; width: 18px; height: 18px; }
  `,
})
export class RateDialogComponent {
  protected readonly data = inject<RateDialogData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<RateDialogComponent, ExchangeRate | null>);
  private readonly service = inject(ExpenseService);
  private readonly notify = inject(NotifyService);

  protected readonly isNew = this.data.rateToBase === null;
  protected readonly saving = signal(false);
  protected readonly serverError = signal<string | null>(null);

  private readonly fb = inject(FormBuilder);
  protected readonly form = this.fb.nonNullable.group({
    currency: [
      this.data.currency ?? '',
      this.isNew
        ? [Validators.required, Validators.pattern(/^[A-Z]{3}$(?<!INR)/)]
        : [],
    ],
    rateToBase: [
      this.data.rateToBase ?? (null as unknown as number),
      [Validators.required, Validators.min(0.000001), Validators.max(999999.999999)],
    ],
  });

  protected save(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    if (this.saving()) return;

    const currency = this.isNew ? this.form.controls.currency.value.trim().toUpperCase() : this.data.currency;
    const rateToBase = Number(this.form.controls.rateToBase.value);

    // Validate: currency must be 3 uppercase letters, not INR
    if (!/^[A-Z]{3}$/.test(currency) || currency === 'INR') {
      this.serverError.set('Currency must be exactly 3 uppercase letters and not INR.');
      return;
    }
    if (rateToBase <= 0 || rateToBase >= 1_000_000) {
      this.serverError.set('Rate must be greater than 0 and less than 1,000,000.');
      return;
    }
    const rawRate = String(this.form.controls.rateToBase.value).trim();
    if (/^\d+\.\d{7,}$/.test(rawRate)) {
      this.serverError.set('Rate can have at most 6 decimal places.');
      return;
    }

    this.saving.set(true);
    this.serverError.set(null);
    this.service
      .updateExchangeRate(currency, rateToBase)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (rate) => {
          this.notify.success(`Rate for ${currency} updated.`);
          this.ref.close(rate);
        },
        error: (err) => this.serverError.set(getErrorMessage(err)),
      });
  }
}

// ──────────────────────────────────────────────────────────────────────────────
// Exchange rates panel (standalone, reused in Finance and Admin)
// ──────────────────────────────────────────────────────────────────────────────

@Component({
  selector: 'wf-exchange-rates',
  imports: [DatePipe, DecimalPipe, MatButtonModule, MatIconModule, MatProgressSpinnerModule, UtcPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="er-head">
      <div>
        <h3 class="er-title">Exchange rates</h3>
        <p class="muted er-sub">Existing claims keep the rate they were created with.</p>
      </div>
      <button mat-stroked-button type="button" (click)="openAdd()" aria-label="Add currency">
        <mat-icon>add</mat-icon>
        <span>Add currency</span>
      </button>
    </div>

    @if (failed()) {
      <div class="state">
        <span class="state__icon"><mat-icon>cloud_off</mat-icon></span>
        <h3>Could not load exchange rates</h3>
        <p class="muted">Check your connection and try again.</p>
        <button mat-stroked-button type="button" (click)="load()">Try again</button>
      </div>
    } @else if (loading()) {
      <div class="skel-rows">
        @for (n of skeletons; track n) {
          <div class="skel-row">
            <span class="skeleton" style="width: 60px; height: 16px"></span>
            <span class="skeleton" style="width: 80px; height: 16px"></span>
            <span class="skeleton" style="width: 120px; height: 16px"></span>
          </div>
        }
      </div>
    } @else {
      <table class="er-table" role="table" aria-label="Exchange rates">
        <thead>
          <tr>
            <th scope="col">Currency</th>
            <th scope="col" class="num">Rate to INR</th>
            <th scope="col">Last updated</th>
            <th scope="col"><span class="sr-only">Actions</span></th>
          </tr>
        </thead>
        <tbody>
          <tr class="er-table__row er-table__row--base">
            <td><strong>INR</strong></td>
            <td class="num">1 (base)</td>
            <td class="muted">—</td>
            <td></td>
          </tr>
          @for (rate of rates(); track rate.currency) {
            <tr class="er-table__row">
              <td><strong>{{ rate.currency }}</strong></td>
              <td class="num">{{ rate.rateToBase | number: '1.2-6' }}</td>
              <td class="muted small">{{ rate.updatedAt | utc | date: 'd MMM y, HH:mm' }}</td>
              <td>
                <button mat-icon-button type="button" [attr.aria-label]="'Edit rate for ' + rate.currency" (click)="openEdit(rate)">
                  <mat-icon>edit</mat-icon>
                </button>
              </td>
            </tr>
          }
          @if (rates().length === 0) {
            <tr><td colspan="4" class="muted empty-cell">No currencies added yet.</td></tr>
          }
        </tbody>
      </table>
    }
  `,
  styles: `
    .er-head { display: flex; align-items: flex-start; justify-content: space-between; gap: 12px; flex-wrap: wrap; margin-bottom: 16px; }
    .er-title { margin: 0; font-size: 17px; font-weight: 600; }
    .er-sub { margin: 2px 0 0; font-size: 13px; }
    .er-table { width: 100%; border-collapse: collapse; font-size: 14px; }
    .er-table th, .er-table td { padding: 10px 12px; border-bottom: 1px solid var(--wf-outline); text-align: left; }
    .er-table th { font-weight: 600; font-size: 12.5px; color: var(--wf-muted); background: var(--wf-surface-alt); }
    .er-table td.num { font-variant-numeric: tabular-nums; }
    .er-table th.num { text-align: right; }
    .er-table td.num { text-align: right; }
    .er-table__row:hover td { background: var(--wf-surface-alt); }
    .er-table__row--base td { color: var(--wf-muted); }
    .empty-cell { text-align: center; padding: 24px; }
    .skel-rows { display: grid; gap: 10px; }
    .skel-row { display: flex; gap: 24px; padding: 10px 12px; border-bottom: 1px solid var(--wf-outline); }
    .sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0,0,0,0); white-space: nowrap; }
  `,
})
export class ExchangeRatesComponent {
  private readonly service = inject(ExpenseService);
  private readonly dialog = inject(MatDialog);
  private readonly notify = inject(NotifyService);

  protected readonly rates = signal<ExchangeRate[]>([]);
  protected readonly loading = signal(true);
  protected readonly failed = signal(false);
  protected readonly skeletons = [1, 2, 3];

  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => { this.loading.set(true); this.failed.set(false); }),
        switchMap(() =>
          this.service.exchangeRates().pipe(
            catchError(() => { this.failed.set(true); return of(null); }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        this.loading.set(false);
        if (data) this.rates.set(data.sort((a, b) => a.currency.localeCompare(b.currency)));
      });

    this.reload$.next();
  }

  load(): void { this.reload$.next(); }

  protected openAdd(): void {
    this.dialog
      .open<RateDialogComponent, RateDialogData, ExchangeRate | null>(RateDialogComponent, {
        data: { currency: '', rateToBase: null },
      })
      .afterClosed()
      .subscribe((rate) => { if (rate) this.reload$.next(); });
  }

  protected openEdit(rate: ExchangeRate): void {
    this.dialog
      .open<RateDialogComponent, RateDialogData, ExchangeRate | null>(RateDialogComponent, {
        data: { currency: rate.currency, rateToBase: rate.rateToBase },
      })
      .afterClosed()
      .subscribe((updated) => { if (updated) this.reload$.next(); });
  }
}
