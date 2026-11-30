import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { DecisionDialogComponent, DecisionDialogData, DecisionDialogResult } from './decision-dialog.component';

describe('DecisionDialogComponent', () => {
  function setup(data: DecisionDialogData) {
    let closedWith: DecisionDialogResult | null | undefined;
    TestBed.configureTestingModule({
      imports: [DecisionDialogComponent],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        {
          provide: MatDialogRef,
          useValue: { close: (res: DecisionDialogResult | null) => (closedWith = res) },
        },
      ],
    });
    const fixture = TestBed.createComponent(DecisionDialogComponent);
    fixture.detectChanges();
    return {
      fixture,
      getClosed: () => closedWith,
    };
  }

  it('requires a non-whitespace reason when rejecting', () => {
    const { fixture, getClosed } = setup({
      title: 'Reject TR-2026-000001?',
      subject: 'Alex · Mumbai → Delhi',
      decision: 'Rejected',
    });

    const btn = fixture.nativeElement.querySelector('.decision__ok') as HTMLButtonElement;
    btn.click();
    fixture.detectChanges();

    expect(getClosed()).toBeUndefined();
    expect(fixture.nativeElement.querySelector('mat-error')?.textContent).toContain('reason is required');

    const textarea = fixture.nativeElement.querySelector('textarea') as HTMLTextAreaElement;
    textarea.value = '  Please pick an economy flight  ';
    textarea.dispatchEvent(new Event('input'));
    btn.click();

    expect(getClosed()).toEqual({
      decision: 'Rejected',
      comments: 'Please pick an economy flight',
    });
  });

  it('allows approving with no comment', () => {
    const { fixture, getClosed } = setup({
      title: 'Approve EC-2026-000001?',
      subject: 'Alex · Net payable ₹5,000',
      decision: 'Approved',
    });

    const btn = fixture.nativeElement.querySelector('.decision__ok') as HTMLButtonElement;
    btn.click();

    expect(getClosed()).toEqual({ decision: 'Approved', comments: null });
  });
});
