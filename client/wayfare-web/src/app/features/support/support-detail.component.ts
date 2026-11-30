import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, filter, finalize, map, of, switchMap, tap } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';
import { NotifyService } from '../../core/notify.service';
import { Access } from '../../core/roles';
import { ConfirmService } from '../../shared/confirm.service';
import { humanize } from '../../shared/format';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { allowedAdminTransitions, TicketAssignee, TicketDto, TicketStatus } from './support.models';
import { SupportService } from './support.service';

@Component({
  selector: 'wf-support-detail',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    StatusBadgeComponent,
    UtcPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './support-detail.component.html',
  styleUrl: './support-detail.component.scss',
})
export class SupportDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(SupportService);
  private readonly auth = inject(AuthService);
  private readonly confirm = inject(ConfirmService);
  private readonly notify = inject(NotifyService);

  protected readonly ticket = signal<TicketDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly unavailable = signal(false);
  protected readonly failed = signal(false);

  protected readonly assignees = signal<TicketAssignee[]>([]);
  protected readonly posting = signal(false);
  protected readonly mutating = signal(false);
  protected readonly actionError = signal<string | null>(null);

  protected readonly commentControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(4000)],
  });

  protected readonly currentUserId = computed(() => this.auth.user()?.id ?? -1);
  protected readonly isAdmin = computed(() => this.auth.hasAnyRole(...Access.admin));
  protected readonly isRaiser = computed(() => {
    const t = this.ticket();
    return !!t && t.raisedById === this.currentUserId();
  });
  protected readonly isClosed = computed(() => this.ticket()?.status === 'Closed');
  protected readonly transitions = computed(() => {
    const t = this.ticket();
    return t ? allowedAdminTransitions(t.status) : [];
  });

  protected readonly humanize = humanize;
  protected readonly reload$ = new Subject<void>();

  constructor() {
    this.route.paramMap
      .pipe(
        map((p) => Number(p.get('id'))),
        tap(() => {
          this.loading.set(true);
          this.unavailable.set(false);
          this.failed.set(false);
        }),
        switchMap((id) => {
          if (!Number.isFinite(id) || id <= 0) {
            this.unavailable.set(true);
            return of(null);
          }
          return this.service.get(id).pipe(
            catchError((err: unknown) => {
              if (err instanceof HttpErrorResponse && (err.status === 403 || err.status === 404)) {
                this.unavailable.set(true);
              } else {
                this.failed.set(true);
              }
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((t) => {
        this.loading.set(false);
        if (t) this.ticket.set(t);
      });

    this.reload$
      .pipe(
        switchMap(() => {
          const id = this.ticket()?.id ?? Number(this.route.snapshot.paramMap.get('id'));
          return this.service.get(id).pipe(catchError(() => of(null)));
        }),
        takeUntilDestroyed(),
      )
      .subscribe((t) => {
        if (t) this.ticket.set(t);
      });

    if (this.isAdmin()) {
      this.service
        .assignees()
        .pipe(catchError(() => of([] as TicketAssignee[])), takeUntilDestroyed())
        .subscribe((list) => this.assignees.set(list));
    }
  }

  protected postComment(): void {
    const t = this.ticket();
    if (!t || this.isClosed() || this.posting()) return;

    const body = this.commentControl.value.trim();
    if (!body) {
      this.commentControl.setErrors({ required: true });
      this.commentControl.markAsTouched();
      return;
    }

    this.posting.set(true);
    this.actionError.set(null);
    this.service
      .addComment(t.id, body)
      .pipe(finalize(() => this.posting.set(false)))
      .subscribe({
        next: (updated) => {
          this.ticket.set(updated);
          this.commentControl.reset('');
          this.notify.success('Comment posted.');
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  protected onAssign(assigneeId: number): void {
    const t = this.ticket();
    if (!t || this.mutating()) return;

    this.mutating.set(true);
    this.actionError.set(null);
    this.service
      .assign(t.id, assigneeId)
      .pipe(finalize(() => this.mutating.set(false)))
      .subscribe({
        next: (updated) => {
          this.ticket.set(updated);
          this.notify.success('Ticket assigned.');
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  protected onStatusChange(status: TicketStatus): void {
    const t = this.ticket();
    if (!t || this.mutating()) return;

    this.mutating.set(true);
    this.actionError.set(null);
    this.service
      .setStatus(t.id, status)
      .pipe(finalize(() => this.mutating.set(false)))
      .subscribe({
        next: (updated) => {
          this.ticket.set(updated);
          this.notify.success(`Status updated to ${humanize(updated.status)}.`);
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }

  protected closeTicket(): void {
    const t = this.ticket();
    if (!t || this.isClosed() || this.mutating()) return;

    this.confirm
      .confirm({
        title: `Close ${t.ticketNumber}?`,
        message: 'Closed tickets cannot be reopened or commented on.',
        confirmText: 'Close ticket',
        destructive: true,
      })
      .pipe(
        filter(Boolean),
        tap(() => {
          this.mutating.set(true);
          this.actionError.set(null);
        }),
        switchMap(() =>
          this.service.setStatus(t.id, 'Closed').pipe(finalize(() => this.mutating.set(false))),
        ),
      )
      .subscribe({
        next: (updated) => {
          this.ticket.set(updated);
          this.notify.success(`${updated.ticketNumber} closed.`);
        },
        error: (err) => {
          const msg = getErrorMessage(err);
          this.actionError.set(msg);
          this.notify.error(msg);
        },
      });
  }
}
