import { DatePipe, Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  FormControl,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { filter, finalize, startWith, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { ConfirmService } from '../../shared/confirm.service';
import { dateOnly, fromIsoDate, startOfToday, toIsoDate } from '../../shared/format';
import { MoneyPipe } from '../../shared/money.pipe';
import { SegmentListComponent } from './segment-list.component';
import {
  FLIGHT_CLASSES,
  FlightClass,
  SegmentSave,
  TRAVEL_MODES,
  TravelMode,
  TravelRequest,
  TravelRequestSave,
} from './travel-request.models';
import { TravelRequestService } from './travel-request.service';

/** The destination city must differ from the origin city (case-insensitive). */
function differentFrom(otherControl: string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const other = (control.parent?.get(otherControl)?.value as string | undefined)?.trim().toLowerCase();
    const value = ((control.value as string | undefined) ?? '').trim().toLowerCase();
    return other && value && other === value ? { sameCity: true } : null;
  };
}

/** Requires a full 4-digit year (2000–2099) so datetime-local fields cannot store 5–6 digit years. */
const validDateTime: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value = (control.value as string | null) ?? '';
  if (!value) return null;
  const match = /^(\d{4})-\d{2}-\d{2}T\d{2}:\d{2}/.exec(value);
  if (!match) return { invalidDate: true };
  const year = Number(match[1]);
  return year >= 2000 && year <= 2099 && !Number.isNaN(Date.parse(value)) ? null : { invalidDate: true };
};

/** Arrival after departure; for hotels, check-out on a later day than check-in. */
const segmentTimes: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const departure = group.get('departureAt')?.value as string;
  const arrival = group.get('arrivalAt')?.value as string;
  if (!departure || !arrival) return null;
  if (group.get('departureAt')?.invalid || group.get('arrivalAt')?.invalid) return null;

  if (group.get('mode')?.value === 'Hotel') {
    return arrival.slice(0, 10) > departure.slice(0, 10) ? null : { hotelNights: true };
  }
  return Date.parse(arrival) > Date.parse(departure) ? null : { arrivalOrder: true };
};

@Component({
  selector: 'wf-travel-request-form',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    DatePipe,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatIconModule,
    MatProgressSpinnerModule,
    SegmentListComponent,
    MoneyPipe,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './travel-request-form.component.html',
  styleUrl: './travel-request-form.component.scss',
})
export class TravelRequestFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(TravelRequestService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);
  private readonly notify = inject(NotifyService);
  private readonly confirm = inject(ConfirmService);

  protected readonly stepNames = ['Trip details', 'Itinerary', 'Review & submit'];
  protected readonly modes = TRAVEL_MODES;
  protected readonly flightClasses = FLIGHT_CLASSES;
  protected readonly today = startOfToday();

  protected readonly step = signal(0);
  protected readonly request = signal<TravelRequest | null>(null);
  protected readonly loading = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  // ---------------- step 1: trip details ----------------
  protected readonly tripForm = this.fb.nonNullable.group({
    purpose: ['', [Validators.required, Validators.maxLength(500)]],
    fromCity: ['', [Validators.required, Validators.maxLength(100)]],
    toCity: ['', [Validators.required, Validators.maxLength(100), differentFrom('fromCity')]],
    startDate: this.fb.control<Date | null>(null, Validators.required),
    endDate: this.fb.control<Date | null>(null, Validators.required),
    currency: new FormControl({ value: 'INR', disabled: true }, { nonNullable: true }),
    advanceRequested: [0, [Validators.required, Validators.min(0)]],
  });
  protected readonly startDateValue = toSignal(this.tripForm.controls.startDate.valueChanges, { initialValue: null });

  // ---------------- step 2: segments ----------------
  protected readonly segmentForm = this.fb.nonNullable.group(
    {
      mode: ['Flight' as TravelMode, Validators.required],
      origin: ['', [Validators.required, Validators.maxLength(100)]],
      destination: ['', [Validators.required, Validators.maxLength(100)]],
      departureAt: ['', [Validators.required, validDateTime]],
      arrivalAt: ['', [Validators.required, validDateTime]],
      travelClass: ['Economy' as FlightClass],
      estimatedCost: new FormControl<number | null>(null, [Validators.required, Validators.min(0)]),
    },
    { validators: segmentTimes },
  );
  protected readonly mode = toSignal(this.segmentForm.controls.mode.valueChanges, {
    initialValue: 'Flight' as TravelMode,
  });
  protected readonly departureValue = toSignal(this.segmentForm.controls.departureAt.valueChanges, {
    initialValue: '',
  });
  protected readonly isHotel = computed(() => this.mode() === 'Hotel');

  protected readonly tripStart = computed(() => {
    const r = this.request();
    return r ? dateOnly(r.startDate) : null;
  });
  protected readonly tripEnd = computed(() => {
    const r = this.request();
    return r ? dateOnly(r.endDate) : null;
  });
  protected readonly segments = computed(() => this.request()?.segments ?? []);

  constructor() {
    // Re-check "different city" when the origin changes.
    this.tripForm.controls.fromCity.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.tripForm.controls.toCity.updateValueAndValidity());

    // Hotels use one city field; only flights have a travel class.
    // Switching modes also updates untouched city/date defaults so Hotel check-in starts on the trip start date.
    this.segmentForm.controls.mode.valueChanges
      .pipe(startWith(this.segmentForm.controls.mode.value), takeUntilDestroyed())
      .subscribe((mode) => {
        const c = this.segmentForm.controls;
        if (mode === 'Hotel') c.destination.disable({ emitEvent: false });
        else c.destination.enable({ emitEvent: false });
        if (mode === 'Flight') c.travelClass.enable({ emitEvent: false });
        else c.travelClass.disable({ emitEvent: false });

        this.applyDefaultsForMode(mode);
        this.segmentForm.updateValueAndValidity({ emitEvent: false });
      });

    // Editing an existing draft?
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (id) {
      this.loading.set(true);
      this.service
        .get(id)
        .pipe(
          finalize(() => this.loading.set(false)),
          takeUntilDestroyed(),
        )
        .subscribe({
          next: (request) => this.startEditing(request),
          error: () => void this.router.navigate(['/travel-requests']),
        });
    }
  }

  // ---------------- navigation ----------------

  protected canVisit(index: number): boolean {
    if (index === 0) return true;
    if (!this.request()) return false;
    return index === 1 || this.segments().length > 0;
  }

  protected goTo(index: number): void {
    if (!this.canVisit(index)) return;
    this.error.set(null);
    this.step.set(index);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  // ---------------- step 1 actions ----------------

  protected saveDetails(): void {
    if (this.tripForm.invalid) {
      this.tripForm.markAllAsTouched();
      return;
    }

    const existing = this.request();
    if (existing && !this.tripForm.dirty) {
      this.goTo(1);
      return;
    }

    const raw = this.tripForm.getRawValue();
    const dto: TravelRequestSave = {
      purpose: raw.purpose.trim(),
      fromCity: raw.fromCity.trim(),
      toCity: raw.toCity.trim(),
      startDate: toIsoDate(raw.startDate!),
      endDate: toIsoDate(raw.endDate!),
      currency: raw.currency,
      advanceRequested: Number(raw.advanceRequested),
    };

    this.busy.set(true);
    this.error.set(null);

    const call$ = existing
      ? this.service.update(existing.id, { ...dto, rowVersion: existing.rowVersion })
      : this.service.create(dto);

    call$.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: (saved) => {
        const isNew = !existing;
        this.request.set(saved);
        this.tripForm.markAsPristine();
        if (isNew) {
          // Keep the address bar in step with the draft without reloading this screen.
          this.location.replaceState(`/travel-requests/${saved.id}/edit`);
        }
        this.resetSegmentForm();
        this.goTo(1);
      },
      error: (err) => this.error.set(getErrorMessage(err)),
    });
  }

  // ---------------- step 2 actions ----------------

  protected addSegment(): void {
    const request = this.request();
    if (!request) return;
    if (this.segmentForm.invalid) {
      this.segmentForm.markAllAsTouched();
      return;
    }

    const v = this.segmentForm.getRawValue();
    const hotel = v.mode === 'Hotel';
    const dto: SegmentSave = {
      mode: v.mode,
      origin: v.origin.trim(),
      destination: (hotel ? v.origin : v.destination).trim(),
      departureAt: v.departureAt,
      arrivalAt: v.arrivalAt,
      travelClass: v.mode === 'Flight' ? v.travelClass : null,
      estimatedCost: Number(v.estimatedCost),
    };

    this.busy.set(true);
    this.error.set(null);

    this.service
      .addSegment(request.id, dto)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (saved) => {
          this.request.set(saved);
          this.resetSegmentForm();
          this.notify.success('Segment added');
        },
        error: (err) => this.error.set(getErrorMessage(err)),
      });
  }

  protected removeSegment(segmentId: number): void {
    const request = this.request();
    if (!request) return;

    this.busy.set(true);
    this.error.set(null);

    this.service
      .removeSegment(request.id, segmentId)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (saved) => {
          this.request.set(saved);
          this.applyDefaultsForMode(this.segmentForm.controls.mode.value);
          this.notify.info('Segment removed');
        },
        error: (err) => this.error.set(getErrorMessage(err)),
      });
  }

  // ---------------- step 3 actions ----------------

  protected submit(): void {
    const request = this.request();
    if (!request) return;

    this.confirm
      .confirm({
        title: 'Submit for approval?',
        message:
          'Policy checks run now and the approval chain is created. You will not be able to edit the request afterwards.',
        confirmText: 'Submit',
      })
      .pipe(
        filter((ok) => ok),
        tap(() => {
          this.busy.set(true);
          this.error.set(null);
        }),
        switchMap(() => this.service.submit(request.id).pipe(finalize(() => this.busy.set(false)))),
      )
      .subscribe({
        next: (saved) => {
          this.notify.success(`${saved.requestNumber} was submitted for approval`);
          void this.router.navigate(['/travel-requests', saved.id]);
        },
        error: (err) => this.error.set(getErrorMessage(err)),
      });
  }

  protected saveAndExit(): void {
    const request = this.request();
    this.notify.info('Draft saved');
    void this.router.navigate(request ? ['/travel-requests', request.id] : ['/travel-requests']);
  }

  // ---------------- helpers ----------------

  private startEditing(request: TravelRequest): void {
    const mine = request.employeeId === this.auth.user()?.id;
    if (!mine || request.status !== 'Draft') {
      this.notify.info('Only your own draft requests can be edited.');
      void this.router.navigate(['/travel-requests', request.id]);
      return;
    }

    this.request.set(request);
    this.tripForm.patchValue({
      purpose: request.purpose,
      fromCity: request.fromCity,
      toCity: request.toCity,
      startDate: fromIsoDate(request.startDate),
      endDate: fromIsoDate(request.endDate),
      advanceRequested: request.advanceRequested,
    });
    this.tripForm.markAsPristine();
    this.resetSegmentForm();
  }

  // Resets the segment form after saving/loading a draft or adding a segment.
  private resetSegmentForm(): void {
    const defaults = this.segmentDefaults('Flight');

    this.segmentForm.reset({
      mode: 'Flight',
      origin: defaults.origin,
      destination: defaults.destination,
      departureAt: defaults.departureAt,
      arrivalAt: '',
      travelClass: 'Economy',
      estimatedCost: null,
    });
  }

  // Updates untouched fields when switching segment types (e.g. Hotel always defaults to destination city + trip start).
  private applyDefaultsForMode(mode: TravelMode): void {
    if (!this.request()) return;

    this.error.set(null);
    const c = this.segmentForm.controls;
    const defaults = this.segmentDefaults(mode);

    if (!c.origin.dirty) {
      c.origin.setValue(defaults.origin, { emitEvent: false });
      c.origin.markAsUntouched();
    }
    if (!c.destination.dirty) {
      c.destination.setValue(defaults.destination, { emitEvent: false });
      c.destination.markAsUntouched();
    }
    if (!c.departureAt.dirty) {
      c.departureAt.setValue(defaults.departureAt);
      c.departureAt.markAsUntouched();
    }
    if (!c.arrivalAt.dirty) {
      c.arrivalAt.setValue('', { emitEvent: false });
      c.arrivalAt.markAsUntouched();
    }
    if (!c.estimatedCost.dirty) {
      c.estimatedCost.markAsUntouched();
    }
  }

  private segmentDefaults(mode: TravelMode): { origin: string; destination: string; departureAt: string } {
    const r = this.request();
    if (!r) return { origin: '', destination: '', departureAt: '' };

    const startDay = dateOnly(r.startDate);
    const endDay = dateOnly(r.endDate);

    if (mode === 'Hotel') {
      return {
        origin: r.toCity,
        destination: r.toCity,
        departureAt: `${startDay}T14:00`,
      };
    }

    const transitLeg = mode === 'Flight' || mode === 'Train' || mode === 'Bus';
    const hasOutbound = r.segments.some(
      (s) => s.mode !== 'Hotel' && s.destination.trim().toLowerCase() === r.toCity.trim().toLowerCase(),
    );
    const hasReturn = r.segments.some(
      (s) => s.mode !== 'Hotel' && s.destination.trim().toLowerCase() === r.fromCity.trim().toLowerCase(),
    );
    const returning = transitLeg && hasOutbound && !hasReturn;

    return {
      origin: returning ? r.toCity : r.fromCity,
      destination: returning ? r.fromCity : r.toCity,
      departureAt: `${returning ? endDay : startDay}T08:00`,
    };
  }
}