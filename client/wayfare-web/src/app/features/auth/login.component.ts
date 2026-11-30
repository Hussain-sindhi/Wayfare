import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, isDevMode, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';

import { getErrorMessage } from '../../core/api-error';
import { AuthService } from '../../core/auth.service';

// Development helper only: emails of the seeded accounts. Passwords are never shown.
const DEMO_ACCOUNTS = [
  { email: 'employee@wayfare.local', label: 'Employee' },
  { email: 'manager@wayfare.local', label: 'Manager' },
  { email: 'depthead@wayfare.local', label: 'Dept head' },
  { email: 'finance@wayfare.local', label: 'Finance' },
  { email: 'traveldesk@wayfare.local', label: 'Travel desk' },
  { email: 'exec@wayfare.local', label: 'Executive' },
  { email: 'admin@wayfare.local', label: 'Admin' },
];

@Component({
  selector: 'wf-login',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly shake = signal(false);
  protected readonly hidePassword = signal(true);

  protected readonly devMode = isDevMode();
  protected readonly demoAccounts = DEMO_ACCOUNTS;

  constructor() {
    inject(Title).setTitle('Sign in · Wayfare');
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();

    this.auth
      .login(email.trim(), password)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(this.safeReturnUrl()),
        error: (err: HttpErrorResponse) => {
          this.error.set(
            err.status === 401
              ? 'Incorrect email or password. After 5 failed attempts the account is locked for 5 minutes.'
              : getErrorMessage(err),
          );
          this.shake.set(true);
          setTimeout(() => this.shake.set(false), 500);
        },
      });
  }

  protected fillDemo(email: string): void {
    this.form.patchValue({ email });
    this.error.set(null);
  }

  // Only same-site paths are allowed, so a crafted link can't redirect people elsewhere.
  private safeReturnUrl(): string {
    const url = this.route.snapshot.queryParamMap.get('returnUrl');
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/dashboard';
  }
}