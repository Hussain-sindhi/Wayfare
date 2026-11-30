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
    .confirm { padding: 8px 6px 4px; }
    .confirm__icon {
      width: 44px;
      height: 44px;
      display: grid;
      place-items: center;
      margin: 12px 0 0 24px;
      border-radius: 12px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
    }
    .confirm__icon.danger { background: var(--wf-danger-bg); color: var(--wf-danger); }
    p { margin: 0; color: var(--wf-muted); line-height: 1.55; }
    .confirm__ok { border-radius: 10px; }
    .danger-btn {
      --mat-button-filled-container-color: var(--wf-danger);
      --mat-button-filled-label-text-color: #fff;
      --mdc-filled-button-container-color: var(--wf-danger);
      --mdc-filled-button-label-text-color: #fff;
    }
  `,
})
export class ConfirmDialogComponent {
  protected readonly data = inject<ConfirmData>(MAT_DIALOG_DATA);
}
