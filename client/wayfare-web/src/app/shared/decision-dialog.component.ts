import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';

export type DecisionChoice = 'Approved' | 'Rejected';

export interface DecisionDialogData {
  title: string;
  subject: string;
  decision: DecisionChoice;
  hint?: string;
}

export interface DecisionDialogResult {
  decision: DecisionChoice;
  comments: string | null;
}

@Component({
  selector: 'wf-decision-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="decision">
      <div class="decision__icon" [class.danger]="isReject">
        <mat-icon>{{ isReject ? 'cancel' : 'check_circle' }}</mat-icon>
      </div>
      <h2 mat-dialog-title>{{ data.title }}</h2>
      <mat-dialog-content>
        <p class="subject">{{ data.subject }}</p>
        @if (data.hint) {
          <p class="muted hint">{{ data.hint }}</p>
        }

        <mat-form-field appearance="outline" class="field">
          <mat-label>{{ isReject ? 'Reason for rejection' : 'Comment (optional)' }}</mat-label>
          <textarea
            matInput
            rows="3"
            maxlength="1000"
            [formControl]="comments"
            [placeholder]="isReject ? 'Explain what needs to change...' : 'Add a note for the requester...'"
          ></textarea>
          <mat-hint align="end">{{ comments.value.length }}/1000</mat-hint>
          @if (comments.hasError('required') || comments.hasError('whitespace')) {
            <mat-error>A reason is required when rejecting.</mat-error>
          }
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" [mat-dialog-close]="null">Cancel</button>
        <button
          mat-flat-button
          type="button"
          class="decision__ok"
          [class.danger-btn]="isReject"
          (click)="confirm()"
        >
          {{ isReject ? 'Reject' : 'Approve' }}
        </button>
      </mat-dialog-actions>
    </div>
  `,
  styles: `
    .decision { padding: 8px 6px 4px; min-width: min(440px, 82vw); }
    .decision__icon {
      width: 44px;
      height: 44px;
      display: grid;
      place-items: center;
      margin: 12px 0 0 24px;
      border-radius: 12px;
      background: var(--wf-success-bg);
      color: var(--wf-success);
    }
    .decision__icon.danger { background: var(--wf-danger-bg); color: var(--wf-danger); }
    .subject { margin: 0 0 6px; font-weight: 500; color: var(--wf-text); }
    .hint { margin: 0 0 14px; font-size: 13px; }
    .field { width: 100%; margin-top: 8px; }
    .decision__ok { border-radius: 10px; }
    .danger-btn {
      --mat-button-filled-container-color: var(--wf-danger);
      --mat-button-filled-label-text-color: #fff;
      --mdc-filled-button-container-color: var(--wf-danger);
      --mdc-filled-button-label-text-color: #fff;
    }
  `,
})
export class DecisionDialogComponent {
  protected readonly data = inject<DecisionDialogData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<DecisionDialogComponent, DecisionDialogResult | null>);
  protected readonly isReject = this.data.decision === 'Rejected';

  protected readonly comments = new FormControl('', {
    nonNullable: true,
    validators: this.isReject
      ? [
          Validators.required,
          Validators.maxLength(1000),
          (c) => (String(c.value ?? '').trim().length === 0 ? { whitespace: true } : null),
        ]
      : [Validators.maxLength(1000)],
  });

  protected confirm(): void {
    if (this.comments.invalid) {
      this.comments.markAsTouched();
      return;
    }
    const text = this.comments.value.trim();
    this.ref.close({
      decision: this.data.decision,
      comments: text.length > 0 ? text : null,
    });
  }
}
