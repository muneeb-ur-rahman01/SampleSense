import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router } from '@angular/router';
import { SpecimenSummary } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';

@Component({
  selector: 'app-prediction-form',
  imports: [PageHeaderComponent, StatusChipComponent, FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule,
    MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Request a risk prediction"
      subtitle="Estimates hemolysis risk from collection-time information only. It never uses the measured hemolysis index." />
    <div class="note">
      What is sent to the ML service: specimen type, encounter type, nursing unit, medical service, collector, orderables,
      collection day/time, age (or age category) and sex. No patient or specimen identifiers, draw site or race.
    </div>
    <div class="panel filters">
      <mat-form-field class="code"><mat-label>Specimen code</mat-label><input matInput [(ngModel)]="code" (keyup.enter)="find()" /></mat-form-field>
      <button mat-stroked-button (click)="find()" [disabled]="!code.trim() || busy()"><mat-icon>search</mat-icon> Find</button>
    </div>
    @if (busy()) { <mat-progress-bar mode="indeterminate" /> }
    @if (specimen(); as s) {
      <div class="panel">
        <p><b>{{ s.specimenCode }}</b> · patient {{ s.patientCode }} · {{ s.encounterType }} · {{ s.nursingUnit }} · {{ s.orderCount }} order(s)</p>
        <p>Current rule-derived status: <app-status-chip kind="hemolysis" [value]="s.hemolysisBasedStatus" /></p>
        <button mat-flat-button (click)="predict(s.id)" [disabled]="busy()"><mat-icon>insights</mat-icon> Request prediction</button>
      </div>
    }
  `,
  styles: `.code { width: 280px; }`,
})
export class PredictionFormComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly notifications = inject(NotificationService);
  protected code = '';
  protected readonly busy = signal(false);
  protected readonly specimen = signal<SpecimenSummary | null>(null);

  protected find(): void {
    const code = this.code.trim();
    this.busy.set(true);
    this.api.specimens({ search: code, pageSize: 5 }).subscribe({
      next: (page) => {
        this.busy.set(false);
        const match = page.items.find((s) => s.specimenCode.toLowerCase() === code.toLowerCase()) ?? null;
        this.specimen.set(match);
        if (!match) this.notifications.error(`No specimen with code "${code}".`);
      },
      error: (err) => { this.busy.set(false); this.notifications.apiError(err); },
    });
  }

  protected predict(specimenId: number): void {
    this.busy.set(true);
    this.api.requestPrediction(specimenId).subscribe({
      next: (p) => void this.router.navigate(['/predictions', p.id]),
      error: (err) => { this.busy.set(false); this.notifications.apiError(err, 'The prediction could not be requested.'); },
    });
  }
}
