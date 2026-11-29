import { DecimalPipe, PercentPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ChartConfiguration } from 'chart.js';
import { HemolysisReportGrouping } from '../../../core/models/report.model';
import { ApiService } from '../../../core/services/api.service';
import { CHART_COLORS, ChartComponent } from '../../../shared/components/chart.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { downloadCsv } from '../report-utils';

@Component({
  selector: 'app-hemolysis-report',
  imports: [PageHeaderComponent, ChartComponent, FormsModule, DecimalPipe, PercentPipe, MatTableModule, MatFormFieldModule,
    MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Hemolysis report" subtitle="Rule-derived threshold exceedance, grouped as you choose.">
      <button mat-stroked-button (click)="export()" [disabled]="!report.value()"><mat-icon>download</mat-icon> Export CSV</button>
    </app-page-header>
    <div class="panel filters">
      <mat-form-field><mat-label>Group by</mat-label>
        <mat-select [(ngModel)]="groupBy" (selectionChange)="apply()">
          <mat-option value="EncounterType">Encounter type</mat-option><mat-option value="NursingUnit">Nursing unit</mat-option>
          <mat-option value="MedicalService">Medical service</mat-option><mat-option value="SpecimenType">Specimen type</mat-option>
          <mat-option value="Orderable">Orderable (order level)</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Encounter type</mat-label>
        <mat-select [(ngModel)]="encounterTypeId" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option>
          @for (e of encounterTypes(); track e.id) { <mat-option [value]="e.id">{{ e.name }}</mat-option> }
        </mat-select>
      </mat-form-field>
    </div>
    @if (report.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    @if (report.value(); as r) {
      <div class="note">{{ r.basis }} Level: <b>{{ r.level }}</b>{{ r.level === 'Specimen' ? ' (a specimen is exceeded when any of its orders is)' : '' }}.</div>
      <div class="panel">@if (chart(); as c) { <app-chart [config]="c" [height]="chartHeight()" /> }</div>
      <div class="table-wrap">
        <table mat-table [dataSource]="r.rows">
          <ng-container matColumnDef="group"><th mat-header-cell *matHeaderCellDef>Group</th><td mat-cell *matCellDef="let x"><b>{{ x.group }}</b></td></ng-container>
          <ng-container matColumnDef="total"><th mat-header-cell *matHeaderCellDef>Total</th><td mat-cell *matCellDef="let x">{{ x.counts.total | number }}</td></ng-container>
          <ng-container matColumnDef="exceeded"><th mat-header-cell *matHeaderCellDef>Exceeded</th><td mat-cell *matCellDef="let x">{{ x.counts.thresholdExceeded | number }}</td></ng-container>
          <ng-container matColumnDef="below"><th mat-header-cell *matHeaderCellDef>Below</th><td mat-cell *matCellDef="let x">{{ x.counts.belowThreshold | number }}</td></ng-container>
          <ng-container matColumnDef="unknown"><th mat-header-cell *matHeaderCellDef>Unknown</th><td mat-cell *matCellDef="let x">{{ x.counts.unknown | number }}</td></ng-container>
          <ng-container matColumnDef="rate"><th mat-header-cell *matHeaderCellDef>Exceeded rate</th><td mat-cell *matCellDef="let x">{{ x.counts.exceededRate === null ? '—' : (x.counts.exceededRate | percent: '1.2-2') }}</td></ng-container>
          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </div>
    }
  `,
})
export class HemolysisReportComponent {
  private readonly api = inject(ApiService);
  protected readonly columns = ['group', 'total', 'exceeded', 'below', 'unknown', 'rate'];
  protected readonly encounterTypes = toSignal(this.api.lookups('encounter-types'), { initialValue: [] });
  protected groupBy: HemolysisReportGrouping = 'EncounterType';
  protected encounterTypeId?: number;
  private readonly query = signal<{ groupBy: HemolysisReportGrouping; encounterTypeId?: number }>({ groupBy: 'EncounterType' });
  protected readonly report = rxResource({
    params: () => this.query(),
    stream: ({ params }) => this.api.hemolysisReport(params.groupBy, params.encounterTypeId),
  });

  protected readonly chartHeight = computed(() => Math.max(260, Math.min(1400, (this.report.value()?.rows.length ?? 0) * 22 + 80)));
  protected readonly chart = computed<ChartConfiguration | null>(() => {
    const rows = [...(this.report.value()?.rows ?? [])].sort((a, b) => (b.counts.exceededRate ?? 0) - (a.counts.exceededRate ?? 0));
    if (!rows.length) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.group),
        datasets: [{ label: 'Exceeded rate (%)', data: rows.map((r) => +((r.counts.exceededRate ?? 0) * 100).toFixed(2)), backgroundColor: CHART_COLORS.exceeded }],
      },
      options: { indexAxis: 'y', plugins: { legend: { display: false } }, scales: { x: { beginAtZero: true, title: { display: true, text: '%' } } } },
    };
  });

  protected apply(): void {
    this.query.set({ groupBy: this.groupBy, encounterTypeId: this.encounterTypeId });
  }

  protected export(): void {
    const r = this.report.value();
    if (!r) return;
    downloadCsv(`hemolysis-report-${r.groupBy}.csv`,
      ['Group', 'Level', 'Total', 'ThresholdExceeded', 'BelowThreshold', 'Unknown', 'ExceededRate', 'Basis'],
      r.rows.map((x) => [x.group, r.level, x.counts.total, x.counts.thresholdExceeded, x.counts.belowThreshold, x.counts.unknown,
        x.counts.exceededRate ?? '', r.basis]));
  }
}
