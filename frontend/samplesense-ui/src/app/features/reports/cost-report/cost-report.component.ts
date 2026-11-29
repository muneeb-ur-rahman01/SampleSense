import { DecimalPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { ChartConfiguration } from 'chart.js';
import { ApiService } from '../../../core/services/api.service';
import { CHART_COLORS, ChartComponent } from '../../../shared/components/chart.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatCardComponent } from '../../../shared/components/stat-card.component';
import { downloadCsv } from '../report-utils';

@Component({
  selector: 'app-cost-report',
  imports: [PageHeaderComponent, ChartComponent, StatCardComponent, DecimalPipe, MatTableModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Cost report" subtitle="Estimated redraw cost by encounter type, using the redraw cost currently in effect.">
      <button mat-stroked-button (click)="export()" [disabled]="!report.value()"><mat-icon>download</mat-icon> Export CSV</button>
    </app-page-header>
    @if (report.value(); as r) { <div class="note">{{ r.note }}</div> }
    @if (report.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    @if (report.value(); as r) {
      <section class="cards">
        <app-stat-card label="Estimated cost (rule-derived)" [value]="(totals().estimated | number: '1.0-0') ?? ''" icon="calculate" [accent]="true"
          hint="Exceedances × current redraw cost · not confirmed" />
        <app-stat-card label="Cost of verified rejections" [value]="(totals().verified | number: '1.0-0') ?? ''" icon="verified"
          hint="Verified laboratory rejections × current redraw cost" />
      </section>
      <div class="panel">@if (chart(); as c) { <app-chart [config]="c" [height]="300" /> }</div>
      <div class="table-wrap">
        <table mat-table [dataSource]="r.rows">
          <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter type</th><td mat-cell *matCellDef="let x"><b>{{ x.encounterType }}</b></td></ng-container>
          <ng-container matColumnDef="cost"><th mat-header-cell *matHeaderCellDef>Redraw cost (unit)</th><td mat-cell *matCellDef="let x">{{ x.currentRedrawCost === null ? 'Not set' : (x.currentRedrawCost | number: '1.2-2') }}</td></ng-container>
          <ng-container matColumnDef="exceeded"><th mat-header-cell *matHeaderCellDef>Exceedances</th><td mat-cell *matCellDef="let x">{{ x.ruleDerivedExceeded | number }}</td></ng-container>
          <ng-container matColumnDef="estimated"><th mat-header-cell *matHeaderCellDef>Estimated cost</th><td mat-cell *matCellDef="let x">{{ x.estimatedRuleDerivedCost === null ? '—' : (x.estimatedRuleDerivedCost | number: '1.2-2') }}</td></ng-container>
          <ng-container matColumnDef="verified"><th mat-header-cell *matHeaderCellDef>Verified rejection cost</th><td mat-cell *matCellDef="let x">{{ x.verifiedRejectedCost === null ? '—' : (x.verifiedRejectedCost | number: '1.2-2') }}</td></ng-container>
          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </div>
    }
  `,
  styles: `.cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 16px; margin-bottom: 16px; }`,
})
export class CostReportComponent {
  private readonly api = inject(ApiService);
  protected readonly columns = ['encounter', 'cost', 'exceeded', 'estimated', 'verified'];
  protected readonly report = rxResource({ stream: () => this.api.redrawCostReport() });
  protected readonly totals = computed(() => {
    const rows = this.report.value()?.rows ?? [];
    return {
      estimated: rows.reduce((sum, r) => sum + (r.estimatedRuleDerivedCost ?? 0), 0),
      verified: rows.reduce((sum, r) => sum + (r.verifiedRejectedCost ?? 0), 0),
    };
  });

  protected readonly chart = computed<ChartConfiguration | null>(() => {
    const rows = this.report.value()?.rows;
    if (!rows?.length) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.encounterType),
        datasets: [
          { label: 'Estimated (rule-derived)', data: rows.map((r) => r.estimatedRuleDerivedCost ?? 0), backgroundColor: CHART_COLORS.warn },
          { label: 'Verified rejections', data: rows.map((r) => r.verifiedRejectedCost ?? 0), backgroundColor: CHART_COLORS.secondary },
        ],
      },
      options: { plugins: { legend: { position: 'bottom' } }, scales: { y: { beginAtZero: true } } },
    };
  });

  protected export(): void {
    const r = this.report.value();
    if (!r) return;
    downloadCsv('cost-report.csv',
      ['EncounterType', 'CurrentRedrawCost', 'RuleDerivedExceedances', 'EstimatedCost', 'VerifiedRejections', 'VerifiedRejectionCost', 'Note'],
      r.rows.map((x) => [x.encounterType, x.currentRedrawCost, x.ruleDerivedExceeded, x.estimatedRuleDerivedCost, x.verifiedRejected,
        x.verifiedRejectedCost, r.note]));
  }
}
