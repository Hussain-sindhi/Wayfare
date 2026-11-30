import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';

export interface ConfirmData {
  title: string;
  message: string;
  confirmText?: string;
  cancelText?: string;
  destructive?: boolean;
}

@Component({
  selector: 'wf-confirm-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="confirm">
      <div class="confirm__icon" [class.danger]="data.destructive">
        <mat-icon>{{ data.destructive ? 'warning_amber' : 'help_outline' }}</mat-icon>
      </div>
      <h2 mat-dialog-title>{{ data.title }}</h2>
      <mat-dialog-content>
        <p>{{ data.message }}</p>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" [mat-dialog-close]="false">{{ data.cancelText ?? 'Cancel' }}</button>
        <button
          mat-flat-button
          type="button"
          class="confirm__ok"
          [class.danger-btn]="data.destructive"
          [mat-dialog-close]="true"
          cdkFocusInitial
        >
          {{ data.confirmText ?? 'Confirm' }}
        </button>
      </mat-dialog-actions>
    </div>
  `,
  styles: `
    .confirm { padding: 12px 8px 4px; }
    .confirm__icon {
      width: 48px;
      height: 48px;
      display: grid;
      place-items: center;
      margin: 8px 0 0 24px;
      border-radius: 14px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
      animation: wf-fade-up 0.3s var(--wf-ease) both;
    }
    .confirm__icon.danger { background: color-mix(in srgb, var(--wf-danger) 12%, transparent); color: var(--wf-danger); }
    p { margin: 0; color: var(--wf-muted); line-height: 1.5; }
    .danger-btn {
      --mat-button-filled-container-color: #b3261e;
      --mat-button-filled-label-text-color: #fff;
      --mdc-filled-button-container-color: #b3261e;
      --mdc-filled-button-label-text-color: #fff;
    }
  `,
})
export class ConfirmDialogComponent {
  protected readonly data = inject<ConfirmData>(MAT_DIALOG_DATA);
}