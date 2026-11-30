import { ChangeDetectionStrategy, Component, ElementRef, ViewChild, computed, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

export const MAX_RECEIPT_BYTES = 5 * 1024 * 1024;
export const ALLOWED_RECEIPT_EXTENSIONS = ['.pdf', '.jpg', '.jpeg', '.png'] as const;
const ALLOWED_MIMES = new Set(['application/pdf', 'image/jpeg', 'image/png']);

/** Mirrors Wayfare.Business receipt checks on the client for fast feedback. */
export function validateReceiptFile(file: File): string | null {
  if (file.size === 0) return 'The receipt file is empty.';
  if (file.size > MAX_RECEIPT_BYTES) return 'Receipts must be 5 MB or smaller.';

  const name = file.name.toLowerCase();
  const ext = name.includes('.') ? name.slice(name.lastIndexOf('.')) : '';
  if (!ALLOWED_RECEIPT_EXTENSIONS.includes(ext as (typeof ALLOWED_RECEIPT_EXTENSIONS)[number])) {
    return 'Receipts must be PDF, JPG, or PNG files.';
  }
  if (file.type && !ALLOWED_MIMES.has(file.type)) {
    return 'Receipts must be PDF, JPG, or PNG files.';
  }
  return null;
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

@Component({
  selector: 'wf-receipt-drop',
  imports: [MatIconModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      class="drop"
      [class.is-dragover]="dragOver()"
      [class.is-disabled]="disabled()"
      [class.has-error]="!!validationError()"
      [class.has-file]="!!file()"
      tabindex="0"
      role="button"
      [attr.aria-disabled]="disabled()"
      aria-label="Upload receipt file"
      (click)="openPicker()"
      (keydown.enter)="openPicker()"
      (keydown.space)="$event.preventDefault(); openPicker()"
      (dragover)="onDragOver($event)"
      (dragleave)="onDragLeave($event)"
      (drop)="onDrop($event)"
    >
      <input
        #picker
        type="file"
        class="drop__input"
        accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png"
        [disabled]="disabled()"
        (change)="onFileSelected($event)"
      />

      @if (file(); as f) {
        <div
          class="drop__picked"
          (click)="$event.stopPropagation()"
          (keydown.enter)="$event.stopPropagation()"
          (keydown.space)="$event.stopPropagation()"
        >
          <span class="drop__icon"><mat-icon>{{ isPdf() ? 'picture_as_pdf' : 'image' }}</mat-icon></span>
          <div class="drop__meta">
            <strong>{{ f.name }}</strong>
            <span class="muted small">{{ formatSize(f.size) }} · Click area or drop a new file to replace</span>
          </div>
          <button
            mat-icon-button
            type="button"
            aria-label="Remove receipt"
            [disabled]="disabled()"
            (click)="clear($event)"
          >
            <mat-icon>close</mat-icon>
          </button>
        </div>
      } @else {
        <div class="drop__empty">
          <span class="drop__icon"><mat-icon>upload_file</mat-icon></span>
          <div>
            <p class="drop__title">
              Drop receipt here or <span class="drop__browse">browse files</span>
              @if (required()) {
                <span class="drop__req">(required above ₹500)</span>
              }
            </p>
            <p class="muted small">PDF, JPG or PNG · max 5 MB</p>
          </div>
        </div>
      }
    </div>

    @if (validationError()) {
      <p class="form-error" role="alert">{{ validationError() }}</p>
    }
  `,
  styles: `
    .drop {
      position: relative;
      padding: 16px 18px;
      border: 1.5px dashed var(--wf-outline-strong);
      border-radius: var(--wf-radius);
      background: var(--wf-surface-alt);
      cursor: pointer;
      transition: border-color 0.16s ease, background 0.16s ease;
    }
    .drop:hover:not(.is-disabled),
    .drop.is-dragover:not(.is-disabled) {
      border-color: var(--wf-primary);
      background: color-mix(in srgb, var(--wf-primary) 5%, var(--wf-surface));
    }
    .drop.has-file {
      border-style: solid;
      border-color: var(--wf-outline-strong);
      background: var(--wf-surface);
    }
    .drop.has-error {
      border-color: var(--wf-danger);
      background: #fef2f2;
    }
    .drop.is-disabled {
      opacity: 0.6;
      cursor: default;
    }
    .drop__input {
      display: none;
    }
    .drop__empty,
    .drop__picked {
      display: flex;
      align-items: center;
      gap: 14px;
    }
    .drop__icon {
      flex: none;
      width: 40px;
      height: 40px;
      display: grid;
      place-items: center;
      border-radius: 10px;
      background: var(--wf-primary-container);
      color: var(--wf-on-primary-container);
    }
    .drop__title {
      margin: 0;
      font-size: 13.5px;
      font-weight: 500;
    }
    .drop__browse {
      color: var(--wf-primary);
      font-weight: 600;
    }
    .drop__req {
      margin-left: 4px;
      font-size: 12px;
      font-weight: 600;
      color: var(--wf-warn);
    }
    .drop__meta {
      display: grid;
      gap: 2px;
      min-width: 0;
      flex: 1;
      font-size: 13.5px;
    }
    .drop__meta strong {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    p.small { margin: 2px 0 0; }
  `,
})
export class ReceiptDropComponent {
  @ViewChild('picker') private picker?: ElementRef<HTMLInputElement>;

  readonly file = input<File | null>(null);
  readonly required = input(false);
  readonly disabled = input(false);
  readonly fileChange = output<File | null>();
  readonly invalid = output<void>();

  protected readonly dragOver = signal(false);
  protected readonly validationError = signal<string | null>(null);
  protected readonly isPdf = computed(() => this.file()?.name.toLowerCase().endsWith('.pdf') ?? false);
  protected readonly formatSize = formatFileSize;

  protected openPicker(): void {
    if (this.disabled()) return;
    this.picker?.nativeElement.click();
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    if (!this.disabled()) this.dragOver.set(true);
  }

  protected onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.dragOver.set(false);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.dragOver.set(false);
    if (this.disabled()) return;

    const dropped = event.dataTransfer?.files?.[0] ?? null;
    if (dropped) this.acceptFile(dropped);
  }

  protected onFileSelected(event: Event): void {
    const inputEl = event.target as HTMLInputElement;
    const picked = inputEl.files?.[0] ?? null;
    inputEl.value = '';
    if (picked) this.acceptFile(picked);
  }

  protected clear(event: Event): void {
    event.stopPropagation();
    this.validationError.set(null);
    this.fileChange.emit(null);
  }

  private acceptFile(file: File): void {
    const err = validateReceiptFile(file);
    if (err) {
      this.validationError.set(err);
      this.fileChange.emit(null);
      this.invalid.emit();
      return;
    }
    this.validationError.set(null);
    this.fileChange.emit(file);
  }
}
