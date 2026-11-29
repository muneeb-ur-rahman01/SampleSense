import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { CODE_HINT, codeValidators } from '../../../shared/validators/code.validator';

@Component({
  selector: 'app-patient-form',
  imports: [PageHeaderComponent, ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatSelectModule,
    MatButtonModule, MatIconModule],
  template: `
    <app-page-header title="New patient"
      subtitle="Use the pseudonymous patient identifier only. Names, dates of birth and contact details are not stored.">
      <a mat-button routerLink="/patients">Cancel</a>
    </app-page-header>
    <form class="panel" [formGroup]="form" (ngSubmit)="submit()">
      <div class="form-grid">
        <mat-form-field><mat-label>Patient code</mat-label><input matInput formControlName="patientCode" maxlength="50" /><mat-hint>{{ codeHint }}</mat-hint></mat-form-field>
        <mat-form-field><mat-label>Sex</mat-label>
          <mat-select formControlName="sex">
            <mat-option value="Female">Female</mat-option><mat-option value="Male">Male</mat-option><mat-option value="Unknown">Unknown</mat-option>
          </mat-select>
        </mat-form-field>
      </div>
      @if (error()) { <p class="error-text">{{ error() }}</p> }
      <button mat-flat-button type="submit" [disabled]="form.invalid || busy()"><mat-icon>save</mat-icon> Save patient</button>
    </form>
  `,
})
export class PatientFormComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  protected readonly codeHint = CODE_HINT;
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(NonNullableFormBuilder).group({
    patientCode: ['', codeValidators],
    sex: ['Unknown', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    const value = this.form.getRawValue();
    this.api.createPatient({ patientCode: value.patientCode.trim(), sex: value.sex }).subscribe({
      next: (p) => {
        this.notifications.success(`Patient ${p.patientCode} created.`);
        void this.router.navigate(['/patients', p.id]);
      },
      error: (err) => {
        this.busy.set(false);
        this.error.set(NotificationService.describe(err, 'The patient could not be saved.'));
      },
    });
  }
}
