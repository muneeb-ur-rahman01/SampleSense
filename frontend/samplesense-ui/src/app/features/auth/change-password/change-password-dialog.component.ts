import { Component, inject, signal } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';

/** Mirrors the API password policy so users get immediate feedback (the API still validates). */
export const PASSWORD_POLICY_HINT = 'At least 12 characters, with upper- and lower-case letters, a digit and a symbol.';

export function passwordPolicyValidator(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '');
  const ok = value.length >= 12 && /[a-z]/.test(value) && /[A-Z]/.test(value) && /\d/.test(value) && /[^A-Za-z0-9]/.test(value);
  return ok ? null : { passwordPolicy: true };
}

@Component({
  selector: 'app-change-password-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <h2 mat-dialog-title>Change password</h2>
    <form [formGroup]="form" (ngSubmit)="submit()">
      <mat-dialog-content>
        <mat-form-field appearance="outline" class="full">
          <mat-label>Current password</mat-label>
          <input matInput type="password" formControlName="currentPassword" autocomplete="current-password" />
        </mat-form-field>
        <mat-form-field appearance="outline" class="full">
          <mat-label>New password</mat-label>
          <input matInput type="password" formControlName="newPassword" autocomplete="new-password" />
          <mat-hint>{{ hint }}</mat-hint>
        </mat-form-field>
        <mat-form-field appearance="outline" class="full">
          <mat-label>Confirm new password</mat-label>
          <input matInput type="password" formControlName="confirm" autocomplete="new-password" />
          @if (form.hasError('mismatch')) { <mat-hint class="err">Passwords do not match.</mat-hint> }
        </mat-form-field>
        @if (error()) { <p class="err">{{ error() }}</p> }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>Cancel</button>
        <button mat-flat-button type="submit" [disabled]="form.invalid || busy()">Change password</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `.full { width: 100%; margin-bottom: 8px; } .err { color: #a4262c; }`,
})
export class ChangePasswordDialogComponent {
  protected readonly hint = PASSWORD_POLICY_HINT;
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly dialogRef = inject(MatDialogRef<ChangePasswordDialogComponent>);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      currentPassword: ['', Validators.required],
      newPassword: ['', [Validators.required, passwordPolicyValidator]],
      confirm: ['', Validators.required],
    },
    { validators: (g) => (g.get('newPassword')?.value === g.get('confirm')?.value ? null : { mismatch: true }) },
  );

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    const { currentPassword, newPassword } = this.form.getRawValue();
    this.auth.changePassword({ currentPassword, newPassword }).subscribe({
      next: () => {
        this.notifications.success('Password changed.');
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(NotificationService.describe(err, 'The password could not be changed.'));
      },
    });
  }
}
