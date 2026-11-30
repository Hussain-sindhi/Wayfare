import { DatePipe, Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, FormControl, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, filter, finalize, map, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { fromIsoDate, startOfToday, toIsoDate } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { ReceiptDropComponent } from '../../shared/receipt-drop.component';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { ApprovalTimelineComponent } from '../travel-requests/approval-timeline.component';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { TravelRequestService } from '../travel-requests/travel-request.service';
import { ClaimItemsListComponent } from './claim-items-list.component';
import { EXPENSE_CATEGORIES, ExchangeRate, ExpenseCategory, ExpenseClaim } from './expense.models';
import { ExpenseService } from './expense.service';

const maxTwoDecimals: ValidatorFn = (control) => {
  const value = control.value as number | null;
  if (value === null || value === undefined || Number.isNaN(value)) return null;
  return Math.abs(value * 100 - Math.round(value * 100)) < 1e-6 ? null : { decimals: true };
};

@Component({
  selector: 'wf-expense-detail',
  imports: [
    RouterLink,
    DatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    StatusBadgeComponent,
    ClaimItemsListComponent,
    ApprovalTimelineComponent,
    ReceiptDropComponent,
    MoneyPipe,
    UtcPipe,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './expense-detail.component.html',
  styleUrl: './expense-detail.component.scss',
})
export class ExpenseDetailComponent {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(ExpenseService);
  private readonly tripService = inject(TravelRequestService);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(NotifyService);
  private readonly confirm = inject(ConfirmService);
  private readonly location = inject(Location);

  protected readonly categories = EXPENSE_CATEGORIES;
  protected readonly today = startOfToday();

  protected readonly claim = signal<ExpenseClaim | null>(null);
  protected readonly trip = signal<TravelRequest | null>(null);
  protected readonly rates = signal<ExchangeRate[]>([]);
  protected readonly ratesFailed = signal(false);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly addingItem = signal(false);
  protected readonly itemError = signal<string | null>(null);
  protected readonly receiptFile = signal<File | null>(null);
  protected readonly receiptAttempted = signal(false);

  protected readonly itemForm = this.fb.nonNullable.group({
    category: ['Meals' as ExpenseCategory, Validators.required],
    expenseDate: new FormControl<Date | null>(this.today, Validators.required),
    amount: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      Validators.max(9_999_999.99),
      maxTwoDecimals,
    ]),
    currency: ['INR', Validators.required],
    vendor: ['', Validators.maxLength(150)],
    description: ['', Validators.maxLength(500)],
  });

  protected readonly selectedCurrency = toSignal(this.itemForm.controls.currency.valueChanges, {
    initialValue: 'INR',
  });
  protected readonly enteredAmount = toSignal(this.itemForm.controls.amount.valueChanges, {
    initialValue: null as number | null,
  });

  protected readonly currencyOptions = computed(() => {
    const extras = [...this.rates()]
      .filter((r) => r.currency !== 'INR')
      .sort((a, b) => a.currency.localeCompare(b.currency));
    return [{ currency: 'INR', rateToBase: 1, updatedAt: '' }, ...extras];
  });

  protected readonly selectedRate = computed(() => {
    const code = this.selectedCurrency();
    if (code === 'INR') return 1;
    return this.rates().find((r) => r.currency === code)?.rateToBase ?? null;
  });

  protected readonly previewInr = computed(() => {
    const amount = Number(this.enteredAmount());
    const rate = this.selectedRate();
    if (!Number.isFinite(amount) || amount <= 0 || rate === null) return null;
    return Math.round(amount * rate * 100) / 100;
  });

  protected readonly needsReceipt = computed(() => (this.previewInr() ?? 0) > 500);
  protected readonly receiptMissingError = computed(() =>
    this.receiptAttempted() && this.needsReceipt() && !this.receiptFile()
      ? 'Expenses above ₹500 require a PDF, JPG, or PNG receipt.'
      : null,
  );

  protected readonly minExpenseDate = computed(() => {
    const t = this.trip();
    if (!t) return null;
    const d = fromIsoDate(t.startDate);
    d.setDate(d.getDate() - 30);
    return d;
  });

  protected readonly isOwner = computed(() => this.claim()?.employeeId === this.auth.user()?.id);
  protected readonly canEdit = computed(() => this.isOwner() && this.claim()?.status === 'Draft');
  protected readonly missingReceiptItems = computed(() =>
    (this.claim()?.items ?? []).filter((item) => item.amountInBase > 500 && !item.hasReceipt),
  );
  protected readonly canSubmit = computed(
    () => this.canEdit() && (this.claim()?.items.length ?? 0) > 0 && this.missingReceiptItems().length === 0,
  );

  constructor() {
    this.service
      .exchangeRates()
      .pipe(
        catchError(() => {
          this.ratesFailed.set(true);
          return of([] as ExchangeRate[]);
        }),
        takeUntilDestroyed(),
      )
      .subscribe((rates) => this.rates.set(rates));

    this.route.paramMap
      .pipe(
        map((params) => Number(params.get('id'))),
        tap(() => {
          this.loading.set(true);
          this.failure.set(null);
          this.trip.set(null);
        }),
        switchMap((id) =>
          this.service.get(id).pipe(
            catchError((err) => {
              this.failure.set(getErrorMessage(err, 'This expense claim could not be loaded.'));
              return of(null);
            }),
          ),
        ),
        switchMap((claim) => {
          if (!claim) return of({ claim: null, trip: null });
          return this.tripService.get(claim.travelRequestId).pipe(
            map((trip) => ({ claim, trip })),
            catchError(() => of({ claim, trip: null })),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe(({ claim, trip }) => {
        this.loading.set(false);
        this.claim.set(claim);
        this.trip.set(trip);
      });
  }

  protected back(): void {
    this.location.back();
  }

  protected addItem(): void {
    const current = this.claim();
    if (!current || !this.canEdit()) return;

    this.receiptAttempted.set(true);
    if (this.itemForm.invalid || (this.needsReceipt() && !this.receiptFile())) {
      this.itemForm.markAllAsTouched();
      return;
    }

    const raw = this.itemForm.getRawValue();
    this.addingItem.set(true);
    this.itemError.set(null);

    this.service
      .addItem(
        current.id,
        {
          category: raw.category,
          expenseDate: toIsoDate(raw.expenseDate!),
          amount: Number(raw.amount),
          currency: raw.currency,
          vendor: raw.vendor.trim() || null,
          description: raw.description.trim() || null,
        },
        this.receiptFile(),
      )
      .pipe(finalize(() => this.addingItem.set(false)))
      .subscribe({
        next: (updated) => {
          this.claim.set(updated);
          this.itemForm.reset({
            category: raw.category,
            expenseDate: raw.expenseDate,
            amount: null,
            currency: 'INR',
            vendor: '',
            description: '',
          });
          this.receiptFile.set(null);
          this.receiptAttempted.set(false);
          this.notify.success('Expense item added');
        },
        error: (err) => this.itemError.set(getErrorMessage(err)),
      });
  }

  protected removeItem(itemId: number): void {
    const current = this.claim();
    if (!current || !this.canEdit()) return;
    const target = current.items.find((i) => i.id === itemId);

    this.confirm
      .confirm({
        title: 'Remove expense item?',
        message: target?.hasReceipt
          ? 'Its attached receipt will also be deleted. To change a receipt, remove the item and add it again.'
          : 'This item will be removed from your draft claim.',
        confirmText: 'Remove',
        destructive: true,
      })
      .pipe(
        filter((ok) => ok),
        tap(() => this.busy.set(true)),
        switchMap(() => this.service.removeItem(current.id, itemId).pipe(finalize(() => this.busy.set(false)))),
      )
      .subscribe({
        next: (updated) => {
          this.claim.set(updated);
          this.notify.info('Expense item removed');
        },
        error: (err) => this.notify.error(getErrorMessage(err)),
      });
  }

  protected submit(): void {
    const current = this.claim();
    if (!current || !this.canSubmit()) return;

    const flaggedNote = current.hasPolicyViolation
      ? ' Policy violations were flagged, so your department head will also review it.'
      : '';

    this.confirm
      .confirm({
        title: 'Submit expense claim?',
        message: `Your claim will be routed to your manager for approval and can no longer be edited.${flaggedNote}`,
        confirmText: 'Submit',
      })
      .pipe(
        filter((ok) => ok),
        tap(() => this.busy.set(true)),
        switchMap(() => this.service.submit(current.id).pipe(finalize(() => this.busy.set(false)))),
      )
      .subscribe({
        next: (updated) => {
          this.claim.set(updated);
          this.notify.success(`${updated.claimNumber} submitted for approval`);
        },
        error: (err) => this.notify.error(getErrorMessage(err)),
      });
  }
}
