import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AuthShellComponent } from '../auth-shell/auth-shell.component';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, RouterLink, AuthShellComponent],
  template: `
    <app-auth-shell>
      <div class="auth-card">
        <span class="auth-icon"><mat-icon>vaccines</mat-icon></span>
        <h1>Welcome back</h1>
        <p class="sub">Sign in to manage specimens, hemolysis results and risk predictions.</p>

        @if (reason() === 'expired') {
          <p class="alert info" role="status"><mat-icon>schedule</mat-icon> Your session expired. Please sign in again.</p>
        }
        @if (reason() === 'unauthorized') {
          <p class="alert info" role="status"><mat-icon>info</mat-icon> Your session is no longer valid. Please sign in again.</p>
        }
        @if (error()) { <p class="alert error" role="alert"><mat-icon>error_outline</mat-icon> {{ error() }}</p> }

        <form [formGroup]="form" (ngSubmit)="submit()">
          <mat-form-field appearance="outline" class="field">
            <mat-label>Work email</mat-label>
            <mat-icon matPrefix class="prefix">mail_outline</mat-icon>
            <input matInput formControlName="email" type="email" autocomplete="username" />
            @if (form.controls.email.hasError('email')) { <mat-error>Enter a valid email address.</mat-error> }
          </mat-form-field>

          <mat-form-field appearance="outline" class="field">
            <mat-label>Password</mat-label>
            <mat-icon matPrefix class="prefix">lock_outline</mat-icon>
            <input matInput formControlName="password" [type]="showPassword() ? 'text' : 'password'" autocomplete="current-password" />
            <button mat-icon-button matSuffix type="button" (click)="showPassword.set(!showPassword())"
                    [attr.aria-label]="showPassword() ? 'Hide password' : 'Show password'">
              <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
            </button>
          </mat-form-field>

          <div class="field-row">
            <span></span>
            <a routerLink="/forgot-password">Forgot password?</a>
          </div>

          <button class="btn btn-primary submit" type="submit" [disabled]="form.invalid || busy()">
            @if (busy()) { <span class="spinner" aria-hidden="true"></span> Signing in… } @else { Sign in <mat-icon>arrow_forward</mat-icon> }
          </button>
        </form>

        <div class="divider">New to SampleSense?</div>
        <p class="switch"><a routerLink="/register">Request an account</a> · approved by your administrator</p>
      </div>
    </app-auth-shell>
  `,
  styleUrl: '../auth-shell/auth-form.scss',
  styles: `.prefix { color: var(--muted); margin: 0 4px 0 12px; }`,
})
export class LoginComponent {
  /** Bound from the query string (withComponentInputBinding). */
  readonly returnUrl = input<string>();
  readonly reason = input<string>();

  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set(null);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        const target = this.returnUrl();
        // Only same-app relative paths are allowed as return targets.
        void this.router.navigateByUrl(target && target.startsWith('/') && !target.startsWith('//') ? target : '/dashboard');
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(err?.status === 429
          ? 'Too many sign-in attempts. Please wait a minute and try again.'
          : err?.status === 401
            ? 'Invalid email or password, or your account is awaiting approval. Accounts are locked for 15 minutes after 5 failed attempts.'
            : NotificationService.describe(err, 'Sign-in failed.'));
      },
    });
  }
}
