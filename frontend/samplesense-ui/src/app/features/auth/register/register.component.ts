import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AuthShellComponent } from '../auth-shell/auth-shell.component';
import { PASSWORD_POLICY_HINT, passwordPolicyValidator } from '../change-password/change-password-dialog.component';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  return group.get('password')?.value === group.get('confirmPassword')?.value ? null : { mismatch: true };
}

/**
 * Account request. The account is created inactive and without a role; an administrator approves it and assigns
 * the role. The confirmation is the same whether or not the email was already registered.
 */
@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, RouterLink, AuthShellComponent],
  template: `
    <app-auth-shell tagline="Join your laboratory team on SampleSense."
                    subline="Request an account in a minute. Your administrator checks every request and gives you the access your role needs.">
      <div class="auth-card">
        @if (submitted()) {
          <div class="done" role="status">
            <span class="auth-icon green"><mat-icon>mark_email_read</mat-icon></span>
            <h1>Request submitted</h1>
            <p class="sub">{{ submitted() }}</p>
            <ol class="steps done-steps">
              <li class="complete"><span><mat-icon>check</mat-icon></span><div><b>Request sent</b><small>We have your details</small></div></li>
              <li class="current"><span>2</span><div><b>Administrator review</b><small>They approve it and assign your role</small></div></li>
              <li><span>3</span><div><b>Sign in</b><small>Use the email and password you chose</small></div></li>
            </ol>
            <a class="btn btn-primary submit" routerLink="/login">Back to sign in <mat-icon>arrow_forward</mat-icon></a>
          </div>
        } @else {
          <span class="auth-icon violet"><mat-icon>badge</mat-icon></span>
          <h1>Request an account</h1>
          <p class="sub">For laboratory staff. An administrator approves each request and assigns your role.</p>

          @if (error()) { <p class="alert error" role="alert"><mat-icon>error_outline</mat-icon> {{ error() }}</p> }

          <form [formGroup]="form" (ngSubmit)="submit()">
            <mat-form-field appearance="outline" class="field">
              <mat-label>Full name</mat-label>
              <mat-icon matPrefix class="prefix">person_outline</mat-icon>
              <input matInput formControlName="fullName" autocomplete="name" maxlength="150" />
              @if (form.controls.fullName.hasError('minlength')) { <mat-error>Enter at least 2 characters.</mat-error> }
            </mat-form-field>

            <mat-form-field appearance="outline" class="field">
              <mat-label>Work email</mat-label>
              <mat-icon matPrefix class="prefix">mail_outline</mat-icon>
              <input matInput formControlName="email" type="email" autocomplete="email" maxlength="256" />
              @if (form.controls.email.hasError('email')) { <mat-error>Enter a valid email address.</mat-error> }
            </mat-form-field>

            <mat-form-field appearance="outline" class="field">
              <mat-label>Password</mat-label>
              <mat-icon matPrefix class="prefix">lock_outline</mat-icon>
              <input matInput formControlName="password" [type]="showPassword() ? 'text' : 'password'"
                     autocomplete="new-password" maxlength="128" aria-describedby="password-rules" />
              <button mat-icon-button matSuffix type="button" (click)="showPassword.set(!showPassword())"
                      [attr.aria-label]="showPassword() ? 'Hide password' : 'Show password'">
                <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
              </button>
              @if (form.controls.password.hasError('passwordPolicy')) { <mat-error>{{ hint }}</mat-error> }
            </mat-form-field>

            <ul id="password-rules" class="rules" aria-label="Password requirements">
              @for (rule of rules(); track rule.label) {
                <li [class.ok]="rule.ok"><mat-icon>{{ rule.ok ? 'check_circle' : 'radio_button_unchecked' }}</mat-icon>{{ rule.label }}</li>
              }
            </ul>

            <mat-form-field appearance="outline" class="field">
              <mat-label>Confirm password</mat-label>
              <mat-icon matPrefix class="prefix">lock_reset</mat-icon>
              <input matInput formControlName="confirmPassword" [type]="showPassword() ? 'text' : 'password'"
                     autocomplete="new-password" maxlength="128" />
            </mat-form-field>
            @if (form.hasError('mismatch') && form.controls.confirmPassword.dirty) {
              <p class="field-error">The passwords do not match.</p>
            }

            <button class="btn btn-primary submit" type="submit" [disabled]="form.invalid || busy()">
              @if (busy()) { <span class="spinner" aria-hidden="true"></span> Sending request… } @else { Request account <mat-icon>arrow_forward</mat-icon> }
            </button>
          </form>

          <div class="divider">How access works</div>
          <ol class="steps">
            <li><span>1</span><div><b>Request</b><small>Send this form</small></div></li>
            <li><span>2</span><div><b>Approval</b><small>Admin assigns your role</small></div></li>
            <li><span>3</span><div><b>Sign in</b><small>Start working</small></div></li>
          </ol>
          <p class="switch">Already have an account? <a routerLink="/login">Sign in</a></p>
        }
      </div>
    </app-auth-shell>
  `,
  styleUrl: '../auth-shell/auth-form.scss',
  styles: `
    .prefix { color: var(--muted); margin: 0 4px 0 12px; }
    .rules { list-style: none; margin: -2px 0 14px; padding: 12px 14px; display: grid; grid-template-columns: 1fr 1fr; gap: 6px 12px;
      background: var(--soft); border-radius: 12px; }
    .rules li { display: flex; align-items: center; gap: 6px; font-size: 12.5px; color: var(--muted); transition: color 0.15s ease; }
    .rules .mat-icon { font-size: 16px; width: 16px; height: 16px; color: #b4c0d2; }
    .rules li.ok { color: var(--green); }
    .rules li.ok .mat-icon { color: var(--green); }

    .steps { list-style: none; margin: 0 0 22px; padding: 0; display: grid; grid-template-columns: repeat(3, 1fr); gap: 10px; }
    .steps li { display: flex; gap: 10px; align-items: flex-start; }
    .steps li > span { flex: none; display: grid; place-items: center; width: 26px; height: 26px; border-radius: 50%; font-size: 12.5px;
      font-weight: 700; background: var(--soft-2); color: var(--ink-2); }
    .steps b { display: block; font-size: 13.5px; }
    .steps small { color: var(--muted); font-size: 12px; line-height: 1.4; }

    .done-steps { grid-template-columns: 1fr; gap: 14px; margin: 4px 0 28px; padding: 18px; border: 1px solid var(--line); border-radius: 16px; }
    .done-steps li.complete > span { background: var(--green); color: #fff; }
    .done-steps li.complete > span .mat-icon { font-size: 16px; width: 16px; height: 16px; }
    .done-steps li.current > span { background: var(--sky); color: var(--blue); box-shadow: 0 0 0 4px rgba(61, 123, 240, 0.15); }

    @media (max-width: 420px) { .rules { grid-template-columns: 1fr; } .steps { grid-template-columns: 1fr; } }
  `,
})
export class RegisterComponent {
  private readonly auth = inject(AuthService);
  protected readonly hint = PASSWORD_POLICY_HINT;
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(150)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
      password: ['', [Validators.required, passwordPolicyValidator]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly submitted = signal<string | null>(null);
  protected readonly showPassword = signal(false);

  private readonly password = toSignal(this.form.controls.password.valueChanges, { initialValue: '' });

  /** Live checklist; the same rules as passwordPolicyValidator and the server's Identity policy. */
  protected readonly rules = computed(() => {
    const value = this.password() ?? '';
    return [
      { label: '12 or more characters', ok: value.length >= 12 },
      { label: 'Upper- and lower-case', ok: /[a-z]/.test(value) && /[A-Z]/.test(value) },
      { label: 'A number', ok: /\d/.test(value) },
      { label: 'A symbol', ok: /[^A-Za-z0-9]/.test(value) },
    ];
  });

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set(null);
    const { fullName, email, password } = this.form.getRawValue();
    // Only the fields the API accepts are sent; the confirmation stays in the browser.
    this.auth.register({ fullName: fullName.trim(), email: email.trim(), password }).subscribe({
      next: (response) => {
        this.busy.set(false);
        this.form.reset();
        this.submitted.set(response.message);
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(err?.status === 429
          ? 'Too many requests from this device. Please wait a minute and try again.'
          : err?.status === 404
            ? 'Self-registration is turned off. Please ask an administrator to create your account.'
            : NotificationService.describe(err, 'Your request could not be submitted.'));
      },
    });
  }
}
