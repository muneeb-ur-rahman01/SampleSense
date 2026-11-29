import { Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { AuthShellComponent } from '../auth-shell/auth-shell.component';

/**
 * No email service is configured, so self-service reset links are not offered.
 * Administrators reset passwords from Administration > Users (which also clears a lockout).
 */
@Component({
  selector: 'app-forgot-password',
  imports: [MatIconModule, RouterLink, AuthShellComponent],
  template: `
    <app-auth-shell tagline="Locked out? We'll get you back in safely."
                    subline="For the security of laboratory data, passwords are reset by your SampleSense administrator, never by email link.">
      <div class="auth-card">
        <span class="auth-icon"><mat-icon>lock_reset</mat-icon></span>
        <h1>Forgot your password?</h1>
        <p class="sub">For security, SampleSense passwords are reset by a system administrator.</p>

        <ol class="reset-steps">
          <li><span>1</span><div><b>Contact your administrator</b><small>Ask your SampleSense administrator to reset your password.</small></div></li>
          <li><span>2</span><div><b>Receive a temporary password</b><small>They verify your identity and set one. This also unlocks a locked account.</small></div></li>
          <li><span>3</span><div><b>Sign in and change it</b><small>Open the user menu (top right) and choose <strong>Change password</strong>.</small></div></li>
        </ol>

        <a class="btn btn-primary submit" routerLink="/login"><mat-icon>arrow_back</mat-icon> Back to sign in</a>
      </div>
    </app-auth-shell>
  `,
  styleUrl: '../auth-shell/auth-form.scss',
  styles: `
    .reset-steps { list-style: none; margin: 0 0 24px; padding: 0; display: grid; gap: 0; }
    .reset-steps li { position: relative; display: flex; gap: 14px; padding: 0 0 20px; }
    .reset-steps li:not(:last-child)::before { content: ''; position: absolute; left: 15px; top: 34px; bottom: 4px; width: 2px; background: var(--line); }
    .reset-steps li > span { flex: none; display: grid; place-items: center; width: 32px; height: 32px; border-radius: 50%;
      font-weight: 700; font-size: 14px; color: var(--blue); background: var(--sky); }
    .reset-steps b { display: block; font-size: 15px; margin: 4px 0 2px; }
    .reset-steps small { color: var(--muted); font-size: 14px; line-height: 1.5; }
  `,
})
export class ForgotPasswordComponent {}
