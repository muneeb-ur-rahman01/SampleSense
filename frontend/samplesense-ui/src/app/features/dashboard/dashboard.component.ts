import { DatePipe, DecimalPipe, PercentPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { ChartConfiguration } from 'chart.js';
import { ApiService } from '../../core/services/api.service';
import { NotificationService } from '../../core/services/notification.service';
import { CHART_COLORS, ChartComponent } from '../../shared/components/chart.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card.component';
import { EnumLabelPipe } from '../../shared/pipes/enum-label.pipe';

@Component({
  selector: 'app-dashboard',
  imports: [PageHeaderComponent, StatCardComponent, ChartComponent, MatCardModule, MatIconModule, MatButtonModule,
    MatProgressBarModule, DecimalPipe, PercentPipe, DatePipe, RouterLink, EnumLabelPipe],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);

  protected readonly summary = rxResource({ stream: () => this.api.dashboard() });
  protected readonly data = computed(() => this.summary.value());
  protected readonly loadError = computed(() =>
    this.summary.error() ? NotificationService.describe(this.summary.error(), 'The dashboard could not be loaded.') : null);

  protected readonly statusChart = computed<ChartConfiguration | null>(() => {
    const s = this.data()?.specimenHemolysisStatus;
    if (!s) return null;
    return {
      type: 'doughnut',
      data: {
        labels: ['Below threshold', 'Threshold exceeded', 'Unknown'],
        datasets: [{ data: [s.belowThreshold, s.thresholdExceeded, s.unknown],
          backgroundColor: [CHART_COLORS.below, CHART_COLORS.exceeded, CHART_COLORS.unknown] }],
      },
      options: { plugins: { legend: { position: 'bottom' } }, cutout: '62%' },
    };
  });

  protected readonly encounterChart = computed<ChartConfiguration | null>(() => {
    const rows = this.data()?.byEncounterType;
    if (!rows) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.group),
        datasets: [{ label: 'Threshold-exceeded rate (%)', data: rows.map((r) => +((r.counts.exceededRate ?? 0) * 100).toFixed(2)),
          backgroundColor: CHART_COLORS.exceeded }],
      },
      options: { plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true, title: { display: true, text: '%' } } } },
    };
  });

  protected readonly dayChart = computed<ChartConfiguration | null>(() => {
    const rows = this.data()?.byDayOfMonth;
    if (!rows) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.dayOfMonth),
        datasets: [
          { type: 'bar', label: 'Specimens', data: rows.map((r) => r.specimens), backgroundColor: '#c9d8ec', yAxisID: 'y' },
          { type: 'line', label: 'Threshold exceeded', data: rows.map((r) => r.thresholdExceeded),
            borderColor: CHART_COLORS.exceeded, backgroundColor: CHART_COLORS.exceeded, yAxisID: 'y1', tension: 0.3 },
        ],
      },
      options: {
        plugins: { legend: { position: 'bottom' } },
        scales: {
          x: { title: { display: true, text: 'Day of month (source data has no month/year)' } },
          y: { beginAtZero: true, position: 'left' },
          y1: { beginAtZero: true, position: 'right', grid: { drawOnChartArea: false } },
        },
      },
    } as ChartConfiguration;
  });

  protected readonly orderableChart = computed<ChartConfiguration | null>(() => {
    const rows = this.data()?.topOrderablesByExceeded;
    if (!rows) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.group),
        datasets: [{ label: 'Orders exceeding threshold', data: rows.map((r) => r.counts.thresholdExceeded),
          backgroundColor: CHART_COLORS.exceeded }],
      },
      options: { indexAxis: 'y', plugins: { legend: { display: false } } },
    };
  });

  protected readonly verifiedOutcomes = computed(() => {
    const o = this.data()?.actualOutcomes;
    return o ? o.accepted + o.rejected + o.pending + o.notApplicable : 0;
  });

  protected reload(): void {
    this.summary.reload();
  }
}
