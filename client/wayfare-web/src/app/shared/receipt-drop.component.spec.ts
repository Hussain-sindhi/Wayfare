import { TestBed } from '@angular/core/testing';
import { ReceiptDropComponent, MAX_RECEIPT_BYTES, validateReceiptFile } from './receipt-drop.component';

function makeFile(name: string, size: number, type: string): File {
  const bytes = new Uint8Array(Math.min(size, 16));
  const file = new File([bytes], name, { type });
  if (size !== bytes.byteLength) {
    Object.defineProperty(file, 'size', { value: size });
  }
  return file;
}

describe('ReceiptDropComponent and receipt rules', () => {
  it('validates file extension, MIME type, empty files, and 5 MB limit', () => {
    expect(validateReceiptFile(makeFile('empty.pdf', 0, 'application/pdf'))).toBe('The receipt file is empty.');
    expect(validateReceiptFile(makeFile('huge.pdf', MAX_RECEIPT_BYTES + 1, 'application/pdf'))).toBe(
      'Receipts must be 5 MB or smaller.',
    );
    expect(validateReceiptFile(makeFile('notes.txt', 100, 'text/plain'))).toBe(
      'Receipts must be PDF, JPG, or PNG files.',
    );
    expect(validateReceiptFile(makeFile('fake.png', 100, 'text/plain'))).toBe(
      'Receipts must be PDF, JPG, or PNG files.',
    );

    expect(validateReceiptFile(makeFile('bill.pdf', 1024, 'application/pdf'))).toBeNull();
    expect(validateReceiptFile(makeFile('photo.jpg', 2048, 'image/jpeg'))).toBeNull();
    expect(validateReceiptFile(makeFile('shot.png', 2048, 'image/png'))).toBeNull();
  });

  it('handles drag-and-drop for valid and invalid files', async () => {
    await TestBed.configureTestingModule({ imports: [ReceiptDropComponent] }).compileComponents();

    const fixture = TestBed.createComponent(ReceiptDropComponent);
    const emitted: (File | null)[] = [];
    let invalidCount = 0;

    fixture.componentInstance.fileChange.subscribe((f) => emitted.push(f));
    fixture.componentInstance.invalid.subscribe(() => invalidCount++);
    fixture.detectChanges();

    const dropEl = fixture.nativeElement.querySelector('.drop') as HTMLElement;

    const validFile = makeFile('hotel.pdf', 1200, 'application/pdf');
    dropEl.dispatchEvent(
      Object.assign(new Event('drop', { bubbles: true, cancelable: true }), {
        dataTransfer: { files: [validFile] },
      }),
    );
    fixture.detectChanges();

    expect(emitted).toEqual([validFile]);
    expect(invalidCount).toBe(0);

    const badFile = makeFile('notes.txt', 100, 'text/plain');
    dropEl.dispatchEvent(
      Object.assign(new Event('drop', { bubbles: true, cancelable: true }), {
        dataTransfer: { files: [badFile] },
      }),
    );
    fixture.detectChanges();

    expect(emitted).toEqual([validFile, null]);
    expect(invalidCount).toBe(1);
    expect(fixture.nativeElement.querySelector('.form-error')?.textContent).toContain('PDF, JPG, or PNG');
  });
});
