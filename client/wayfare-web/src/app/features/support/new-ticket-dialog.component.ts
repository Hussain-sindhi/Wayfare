import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { catchError, finalize, of } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { NotifyService } from '../../core/notify.service';
import { TravelRequest } from '../travel-requests/travel-request.models';
import { TravelRequestService } from '../travel-requests/travel-request.service';
import { TicketDto } from './support.models';
import { SupportService } from './support.service';

@Component({
  selector: 'wf-new-ticket-dialog',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatSelectModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 mat-dialog-title>New support ticket</h2>
    <mat-dialog-content>
      @if (serverError()) {
        <div class="notice danger err" role="alert">
          <mat-icon>error_outline</mat-icon>
          <span>{{ serverError() }}</span>
        </div>
      }
      <form [formGroup]="form" class="form">
        <mat-form-field appearance="outline" class="full">
          <mat-label>Subject</mat-label>
          <input
            matInput
            formControlName="subject"
            maxlength="200"
            placeholder="Brief summary of your issue"
            cdkFocusInitial
          />
          <mat-hint align="end">{{ form.controls.subject.value.length }}/200</mat-hint>
          @if (form.controls.subject.hasError('required') || form.controls.subject.hasError('whitespace')) {
            <mat-error>Subject is required.</mat-error>
          }
        </mat-form-field>

        <mat-form-field appearance="outline" class="full">
          <mat-label>Related trip (optional)</mat-label>
          <mat-select formControlName="travelRequestId">
            <mat-option [value]="null">None</mat-option>
            @for (trip of trips(); track trip.id) {
              <mat-option [value]="trip.id">
                {{ trip.requestNumber }} · {{ trip.fromCity }} → {{ trip.toCity }} ({{ trip.startDate | date: 'd MMM y' }})
              </mat-option>
            }
          </mat-select>
        </mat-form-field>

        <mat-form-field appearance="outline" class="full">
          <mat-label>Description</mat-label>
          <textarea
            matInput
            rows="4"
            formControlName="description"
            maxlength="4000"
            placeholder="Provide details so the support team can help..."
          ></textarea>
          <mat-hint align="end">{{ form.controls.description.value.length }}/4000</mat-hint>
          @if (form.controls.description.hasError('required') || form.controls.description.hasError('whitespace')) {
            <mat-error>Description is required.</mat-error>
          }
        </mat-form-field>
      </form>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="null">Cancel</button>
      <button mat-flat-button type="button" [disabled]="saving()" (click)="submit()">
        @if (saving()) {
          <mat-spinner diameter="16" />
        } @else {
          <span>Submit ticket</span>
        }
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .form { display: grid; gap: 6px; padding-top: 8px; min-width: min(460px, 84vw); }
    .full { width: 100%; }
    .err { margin-bottom: 12px; }
  `,
})
export class NewTicketDialogComponent {
  private readonly service = inject(SupportService);
  private readonly tripService = inject(TravelRequestService);
  private readonly notify = inject(NotifyService);
  private readonly ref = inject(MatDialogRef<NewTicketDialogComponent, TicketDto | null>);
  private readonly fb = inject(FormBuilder);

  protected readonly trips = signal<TravelRequest[]>([]);
  protected readonly saving = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    subject: ['', [Validators.required, Validators.maxLength(200)]],
    travelRequestId: [null as number | null],
    description: ['', [Validators.required, Validators.maxLength(4000)]],
  });

  constructor() {
    this.tripService
      .mine({ status: null, page: 1, pageSize: 50 })
      .pipe(
        catchError(() => of({ items: [], totalCount: 0, page: 1, pageSize: 50 })),
        takeUntilDestroyed(),
      )
      .subscribe((res) => this.trips.set(res.items));
  }

  protected submit(): void {
    const subject = this.form.controls.subject.value.trim();
    const description = this.form.controls.description.value.trim();
    if (!subject) this.form.controls.subject.setErrors({ whitespace: true });
    if (!description) this.form.controls.description.setErrors({ whitespace: true });
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.saving()) return;

    this.saving.set(true);
    this.serverError.set(null);
    this.service
      .create({
        subject,
        description,
        travelRequestId: this.form.controls.travelRequestId.value,
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (ticket) => {
          this.notify.success(`Ticket ${ticket.ticketNumber} created.`);
          this.ref.close(ticket);
        },
        error: (err) => this.serverError.set(getErrorMessage(err)),
      });
  }
}
