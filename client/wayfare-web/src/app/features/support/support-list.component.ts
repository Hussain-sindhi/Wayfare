import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTabsModule } from '@angular/material/tabs';
import { Router, RouterLink } from '@angular/router';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';

import { AuthService } from '../../core/auth.service';
import { PagedResult } from '../../core/models';
import { Access } from '../../core/roles';
import { humanize } from '../../shared/format';
import { StatusBadgeComponent } from '../../shared/status-badge.component';
import { UtcPipe } from '../../shared/utc.pipe';
import { NewTicketDialogComponent } from './new-ticket-dialog.component';
import { TICKET_STATUSES, TicketDto, TicketStatus, TicketSummary } from './support.models';
import { SupportService } from './support.service';

@Component({
  selector: 'wf-support-list',
  imports: [
    DatePipe,
    NgTemplateOutlet,
    RouterLink,
    MatButtonModule,
    MatCheckboxModule,
    MatIconModule,
    MatPaginatorModule,
    MatTabsModule,
    StatusBadgeComponent,
    UtcPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './support-list.component.html',
  styleUrl: './support-list.component.scss',
})
export class SupportListComponent {
  private readonly service = inject(SupportService);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly router = inject(Router);

  protected readonly isAdmin = computed(() => this.auth.hasAnyRole(...Access.admin));
  protected readonly statuses: (TicketStatus | null)[] = [null, ...TICKET_STATUSES];
  protected readonly humanize = humanize;
  protected readonly skeletons = [1, 2, 3];

  // ── My tickets ──
  protected readonly myStatus = signal<TicketStatus | null>(null);
  protected readonly myPage = signal(0);
  protected readonly myPageSize = signal(10);
  protected readonly myResult = signal<PagedResult<TicketSummary> | null>(null);
  protected readonly myLoading = signal(true);
  protected readonly myFailed = signal(false);
  protected readonly reloadMine$ = new Subject<void>();

  // ── Desk queue (Admin only) ──
  protected readonly deskStatus = signal<TicketStatus | null>(null);
  protected readonly unassignedOnly = signal(false);
  protected readonly assignedToMe = signal(false);
  protected readonly deskPage = signal(0);
  protected readonly deskPageSize = signal(10);
  protected readonly deskResult = signal<PagedResult<TicketSummary> | null>(null);
  protected readonly deskLoading = signal(true);
  protected readonly deskFailed = signal(false);
  protected readonly reloadDesk$ = new Subject<void>();

  constructor() {
    this.reloadMine$
      .pipe(
        tap(() => {
          this.myLoading.set(true);
          this.myFailed.set(false);
        }),
        switchMap(() =>
          this.service
            .mine({ status: this.myStatus(), page: this.myPage() + 1, pageSize: this.myPageSize() })
            .pipe(
              catchError(() => {
                this.myFailed.set(true);
                return of(null);
              }),
            ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.myLoading.set(false);
        if (res) this.myResult.set(res);
      });

    this.reloadMine$.next();

    if (this.isAdmin()) {
      this.reloadDesk$
        .pipe(
          tap(() => {
            this.deskLoading.set(true);
            this.deskFailed.set(false);
          }),
          switchMap(() =>
            this.service
              .queue({
                status: this.deskStatus(),
                unassignedOnly: this.unassignedOnly(),
                assignedToMe: this.assignedToMe(),
                page: this.deskPage() + 1,
                pageSize: this.deskPageSize(),
              })
              .pipe(
                catchError(() => {
                  this.deskFailed.set(true);
                  return of(null);
                }),
              ),
          ),
          takeUntilDestroyed(),
        )
        .subscribe((res) => {
          this.deskLoading.set(false);
          if (res) this.deskResult.set(res);
        });

      this.reloadDesk$.next();
    }
  }

  protected setMyStatus(status: TicketStatus | null): void {
    if (this.myStatus() === status) return;
    this.myStatus.set(status);
    this.myPage.set(0);
    this.reloadMine$.next();
  }

  protected onMyPage(event: PageEvent): void {
    this.myPage.set(event.pageIndex);
    this.myPageSize.set(event.pageSize);
    this.reloadMine$.next();
  }

  protected setDeskStatus(status: TicketStatus | null): void {
    if (this.deskStatus() === status) return;
    this.deskStatus.set(status);
    this.deskPage.set(0);
    this.reloadDesk$.next();
  }

  protected toggleUnassigned(checked: boolean): void {
    this.unassignedOnly.set(checked);
    if (checked) this.assignedToMe.set(false);
    this.deskPage.set(0);
    this.reloadDesk$.next();
  }

  protected toggleAssignedToMe(checked: boolean): void {
    this.assignedToMe.set(checked);
    if (checked) this.unassignedOnly.set(false);
    this.deskPage.set(0);
    this.reloadDesk$.next();
  }

  protected onDeskPage(event: PageEvent): void {
    this.deskPage.set(event.pageIndex);
    this.deskPageSize.set(event.pageSize);
    this.reloadDesk$.next();
  }

  protected openNewTicket(): void {
    this.dialog
      .open<NewTicketDialogComponent, unknown, TicketDto | null>(NewTicketDialogComponent, {
        autoFocus: 'first-tabbable',
      })
      .afterClosed()
      .subscribe((created) => {
        if (created) {
          void this.router.navigate(['/support', created.id]);
        }
      });
  }
}
