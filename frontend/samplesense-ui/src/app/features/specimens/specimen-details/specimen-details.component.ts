import { DatePipe, PercentPipe } from '@angular/common';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { ActualSampleStatus, ROLE_GROUPS } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { OrderResultsComponent } from '../order-results/order-results.component';

@Component({
  selector: 'app-specimen-details',
  imports: [PageHeaderComponent, StatusChipComponent, OrderResultsComponent, HasRoleDirective, EnumLabelPipe, RouterLink,
    DatePipe, PercentPipe, FormsModule, MatButtonModule, MatIconModule, MatProgressBarModule, MatFormFieldModule,
    MatSelectModule, MatInputModule, MatTableModule],
  templateUrl: './specimen-details.component.html',
  styleUrl: './specimen-details.component.scss',
})
export class SpecimenDetailsComponent {
  readonly id = input.required({ transform: numberAttribute });

  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly groups = ROLE_GROUPS;

  protected readonly specimen = rxResource({ params: () => this.id(), stream: ({ params }) => this.api.specimen(params) });
  protected readonly predictions = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.predictions({ specimenId: params, pageSize: 20 }),
  });
  protected readonly loadError = computed(() =>
    this.specimen.error() ? NotificationService.describe(this.specimen.error(), 'Specimen could not be loaded.') : null);

  protected outcomeStatus: ActualSampleStatus | null = null;
  protected outcomeReason = '';
  protected readonly savingOutcome = signal(false);
  protected readonly predicting = signal(false);
  protected readonly predictionColumns = ['requested', 'status', 'risk', 'probability', 'model', 'by'];

  protected refresh(): void {
    this.specimen.reload();
    this.predictions.reload();
  }

  protected saveOutcome(): void {
    if (!this.outcomeStatus) return;
    if (this.outcomeStatus === 'Rejected' && !this.outcomeReason.trim()) {
      this.notifications.error('A reason is required when a specimen is rejected.');
      return;
    }
    this.savingOutcome.set(true);
    this.api.setActualOutcome(this.id(), this.outcomeStatus, this.outcomeReason.trim() || null).subscribe({
      next: () => {
        this.savingOutcome.set(false);
        this.outcomeStatus = null;
        this.outcomeReason = '';
        this.notifications.success('Verified outcome recorded.');
        this.specimen.reload();
      },
      error: (err) => {
        this.savingOutcome.set(false);
        this.notifications.apiError(err, 'The outcome could not be recorded.');
      },
    });
  }

  protected requestPrediction(): void {
    this.predicting.set(true);
    this.api.requestPrediction(this.id()).subscribe({
      next: (p) => {
        this.predicting.set(false);
        if (p.predictionStatus === 'Completed') this.notifications.success(`Prediction completed: ${p.predictedRiskLevel} risk.`);
        else this.notifications.error(`Prediction not available (${p.predictionStatus}): ${p.errorMessage ?? ''}`);
        this.predictions.reload();
      },
      error: (err) => {
        this.predicting.set(false);
        this.notifications.apiError(err, 'The prediction could not be requested.');
      },
    });
  }
}
