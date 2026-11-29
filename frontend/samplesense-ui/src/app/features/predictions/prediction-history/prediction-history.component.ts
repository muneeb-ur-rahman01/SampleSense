import { DatePipe, PercentPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { PredictionStatus, RiskLevel } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';

@Component({
  selector: 'app-prediction-history',
  imports: [PageHeaderComponent, StatusChipComponent, FormsModule, DatePipe, PercentPipe, MatTableModule, MatPaginatorModule,
    MatFormFieldModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Prediction history"
      subtitle="Every prediction request is stored with its model version - including failed and unavailable ones. Predictions are never laboratory results." />
    <div class="panel filters">
      <mat-form-field><mat-label>Status</mat-label>
        <mat-select [(ngModel)]="status" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option><mat-option value="Completed">Completed</mat-option>
          <mat-option value="ServiceUnavailable">Service unavailable</mat-option><mat-option value="Failed">Failed</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Predicted risk</mat-label>
        <mat-select [(ngModel)]="risk" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option><mat-option value="High">High</mat-option>
          <mat-option value="Medium">Medium</mat-option><mat-option value="Low">Low</mat-option>
        </mat-select>
      </mat-form-field>
    </div>
    @if (result.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="result.value()?.items ?? []">
        <ng-container matColumnDef="requested"><th mat-header-cell *matHeaderCellDef>Requested</th><td mat-cell *matCellDef="let p">{{ p.requestedAt | date: 'short' }}</td></ng-container>
        <ng-container matColumnDef="specimen"><th mat-header-cell *matHeaderCellDef>Specimen</th><td mat-cell *matCellDef="let p"><b>{{ p.specimenCode }}</b></td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let p"><app-status-chip kind="prediction" [value]="p.predictionStatus" /></td></ng-container>
        <ng-container matColumnDef="risk"><th mat-header-cell *matHeaderCellDef>Predicted risk</th>
          <td mat-cell *matCellDef="let p">@if (p.predictedRiskLevel) { <app-status-chip kind="risk" [value]="p.predictedRiskLevel" /> } @else { — }</td></ng-container>
        <ng-container matColumnDef="probability"><th mat-header-cell *matHeaderCellDef>Probability</th>
          <td mat-cell *matCellDef="let p">{{ p.riskProbability === null ? '—' : (p.riskProbability | percent: '1.1-1') }}</td></ng-container>
        <ng-container matColumnDef="ruleStatus"><th mat-header-cell *matHeaderCellDef>Rule-derived (actual HI)</th>
          <td mat-cell *matCellDef="let p"><app-status-chip kind="hemolysis" [value]="p.specimenHemolysisBasedStatus" /></td></ng-container>
        <ng-container matColumnDef="outcome"><th mat-header-cell *matHeaderCellDef>Verified outcome</th>
          <td mat-cell *matCellDef="let p"><app-status-chip kind="outcome" [value]="p.specimenActualSampleStatus" /></td></ng-container>
        <ng-container matColumnDef="model"><th mat-header-cell *matHeaderCellDef>Model</th><td mat-cell *matCellDef="let p">{{ p.modelVersion ?? '—' }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let p; columns: columns" class="clickable" (click)="router.navigate(['/predictions', p.id])"></tr>
      </table>
      @if (!result.isLoading() && result.value()?.items?.length === 0) { <div class="empty">No predictions yet.</div> }
    </div>
    <mat-paginator [length]="result.value()?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50, 100]" (page)="page($event)" />
  `,
})
export class PredictionHistoryComponent {
  private readonly api = inject(ApiService);
  protected readonly router = inject(Router);
  protected readonly columns = ['requested', 'specimen', 'status', 'risk', 'probability', 'ruleStatus', 'outcome', 'model'];
  protected status?: PredictionStatus;
  protected risk?: RiskLevel;
  protected readonly query = signal<{ page: number; pageSize: number; status?: PredictionStatus; riskLevel?: RiskLevel }>({ page: 1, pageSize: 25 });
  protected readonly result = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.predictions(params) });

  protected apply(): void {
    this.query.set({ page: 1, pageSize: this.query().pageSize, status: this.status, riskLevel: this.risk });
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }
}
