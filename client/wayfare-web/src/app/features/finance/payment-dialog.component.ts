import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { finalize } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { ExpenseClaim } from '../expenses/expense.models';
import { ExpenseService } from '../expenses/expense.service';

export interface PaymentDialogData {
  claim: ExpenseClaim;
}

@Component({
  selector: 'wf-payment-dialog',
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title>Record payment — {{ data.claim.claimNumber }}</h2>
    <mat-dialog-content>
      @if (serverError()) {
        <div class="notice danger" role="alert">
          <mat-icon>error_outline</mat-icon>
          <span>{{ serverError() }}</span>
        </div>
      }
      <form [formGroup]="form" class="form">
        <p class="muted info">
          Net payable:
          <strong>{{ data.claim.netPayable | number: '1.2-2' }} INR</strong>
        </p>
        <mat-form-field appearance="outline" class="full">
          <mat-label>Payment reference</mat-label>
          <input
            matInput
            formControlName="paymentReference"
            maxlength="100"
            placeholder="NEFT/IMPS transaction ID or cheque number"
            aria-label="Payment reference"
            cdkFocusInitial
          />
          @if (form.controls.paymentReference.hasError('required')) {
            <mat-error>Payment reference is required.</mat-error>
          }
          @if (form.controls.paymentReference.hasError('maxlength')) {
            <mat-error>Maximum 100 characters.</mat-error>
          }
        </mat-form-field>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="null">Cancel</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="save()">
        @if (saving()) { <mat-spinner diameter="16" /> } @else { <span>Record payment</span> }
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .form { display: grid; gap: 4px; padding-top: 8px; min-width: min(400px, 86vw); }
    .full { width: 100%; }
    .info { margin: 0 0 12px; font-size: 14px; }
    .notice { display: flex; align-items: flex-start; gap: 10px; padding: 10px 14px; border: 1px solid #fecaca;
      border-radius: 10px; background: #fef2f2; color: #991b1b; font-size: 13px; margin-bottom: 12px; }
    .notice mat-icon { flex: none; color: #dc2626; font-size: 18px; width: 18px; height: 18px; }
  `,
})
export class PaymentDialogComponent {
  protected readonly data = inject<PaymentDialogData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<PaymentDialogComponent, ExpenseClaim | null>);
  private readonly service = inject(ExpenseService);
  private readonly notify = inject(NotifyService);
  private readonly fb = inject(FormBuilder);

  protected readonly saving = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    paymentReference: ['', [Validators.required, Validators.maxLength(100)]],
  });

  protected save(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    if (this.saving()) return;

    const ref = this.form.controls.paymentReference.value.trim();
    if (!ref) { this.form.controls.paymentReference.setErrors({ required: true }); return; }

    this.saving.set(true);
    this.serverError.set(null);
    this.service
      .pay(this.data.claim.id, ref)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (claim) => {
          this.notify.success(`${claim.claimNumber} marked as paid.`);
          this.ref.close(claim);
        },
        error: (err) => this.serverError.set(getErrorMessage(err)),
      });
  }
}
