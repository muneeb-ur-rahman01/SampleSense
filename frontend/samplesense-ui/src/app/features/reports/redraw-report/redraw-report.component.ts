import { DecimalPipe, PercentPipe } from '@angular/common';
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
import { downloadCsv } from '../report-utils';

/** Rule-derived exceedances (potential redraws) versus laboratory-verified rejections, per encounter type. */
@Component({
  selector: 'app-redraw-report',
  imports: [PageHeaderComponent, ChartComponent, DecimalPipe, PercentPipe, MatTableModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Redraw report" subtitle="Potential redraws (rule-derived) compared with verified laboratory rejections.">
      <button mat-stroked-button (click)="export()" [disabled]="!report.value()"><mat-icon>download</mat-icon> Export CSV</button>
    </app-page-header>
    <div class="warn-note">A threshold exceedance indicates a <b>potential</b> redraw under the hemolysis rule. It is not a confirmed redraw.
      Only verified rejections reflect actual laboratory decisions.</div>
    @if (report.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    @if (report.value(); as r) {
      <div class="panel">@if (chart(); as c) { <app-chart [config]="c" [height]="300" /> }</div>
      <div class="table-wrap">
        <table mat-table [dataSource]="r.rows">
          <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter type</th><td mat-cell *matCellDef="let x"><b>{{ x.encounterType }}</b></td></ng-container>
          <ng-container matColumnDef="specimens"><th mat-header-cell *matHeaderCellDef>Specimens</th><td mat-cell *matCellDef="let x">{{ x.specimens | number }}</td></ng-container>
          <ng-container matColumnDef="exceeded"><th mat-header-cell *matHeaderCellDef>Potential redraws (rule)</th><td mat-cell *matCellDef="let x">{{ x.ruleDerivedExceeded | number }}</td></ng-container>
          <ng-container matColumnDef="share"><th mat-header-cell *matHeaderCellDef>% of specimens</th><td mat-cell *matCellDef="let x">{{ (x.specimens ? x.ruleDerivedExceeded / x.specimens : 0) | percent: '1.2-2' }}</td></ng-container>
          <ng-container matColumnDef="rejected"><th mat-header-cell *matHeaderCellDef>Verified rejections</th><td mat-cell *matCellDef="let x">{{ x.verifiedRejected | number }}</td></ng-container>
          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </div>
    }
  `,
})
export class RedrawReportComponent {
  private readonly api = inject(ApiService);
  protected readonly columns = ['encounter', 'specimens', 'exceeded', 'share', 'rejected'];
  protected readonly report = rxResource({ stream: () => this.api.redrawCostReport() });

  protected readonly chart = computed<ChartConfiguration | null>(() => {
    const rows = this.report.value()?.rows;
    if (!rows?.length) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.encounterType),
        datasets: [
          { label: 'Potential redraws (rule-derived)', data: rows.map((r) => r.ruleDerivedExceeded), backgroundColor: CHART_COLORS.exceeded },
          { label: 'Verified rejections', data: rows.map((r) => r.verifiedRejected), backgroundColor: CHART_COLORS.secondary },
        ],
      },
      options: { plugins: { legend: { position: 'bottom' } }, scales: { y: { beginAtZero: true } } },
    };
  });

  protected export(): void {
    const r = this.report.value();
    if (!r) return;
    downloadCsv('redraw-report.csv', ['EncounterType', 'Specimens', 'PotentialRedrawsRuleDerived', 'VerifiedRejections'],
      r.rows.map((x) => [x.encounterType, x.specimens, x.ruleDerivedExceeded, x.verifiedRejected]));
  }
}
