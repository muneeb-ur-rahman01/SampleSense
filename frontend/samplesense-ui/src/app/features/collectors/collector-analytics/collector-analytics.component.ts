import { DecimalPipe, PercentPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { of } from 'rxjs';
import { ChartConfiguration } from 'chart.js';
import { ApiService } from '../../../core/services/api.service';
import { CHART_COLORS, ChartComponent } from '../../../shared/components/chart.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';

@Component({
  selector: 'app-collector-analytics',
  imports: [PageHeaderComponent, ChartComponent, FormsModule, PercentPipe, DecimalPipe, MatTableModule, MatPaginatorModule,
    MatFormFieldModule, MatInputModule, MatButtonModule, MatButtonToggleModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Collector analytics" subtitle="Rule-derived threshold-exceedance rates per collector, with uncertainty." />
    @if (analytics.value(); as a) { <div class="note">{{ a.note }} Overall rate: <b>{{ a.overallExceededRate | percent: '1.2-2' }}</b>.</div> }

    <div class="panel filters">
      <mat-form-field><mat-label>Minimum specimens</mat-label><input matInput type="number" min="1" [(ngModel)]="minSpecimens" (keyup.enter)="apply()" /></mat-form-field>
      <mat-form-field><mat-label>Collector code</mat-label><input matInput [(ngModel)]="search" (keyup.enter)="apply()" /></mat-form-field>
      <mat-button-toggle-group [(ngModel)]="sortBy" (change)="apply()">
        <mat-button-toggle value="rate">Rank by rate (lower 95% bound)</mat-button-toggle>
        <mat-button-toggle value="specimens">Rank by volume</mat-button-toggle>
      </mat-button-toggle-group>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Apply</button>
    </div>

    @if (analytics.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="analytics.value()?.collectors?.items ?? []">
        <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Collector</th><td mat-cell *matCellDef="let c"><b>{{ c.code }}</b> {{ c.displayName ?? '' }}</td></ng-container>
        <ng-container matColumnDef="specimens"><th mat-header-cell *matHeaderCellDef>Specimens</th><td mat-cell *matCellDef="let c">{{ c.specimens | number }}</td></ng-container>
        <ng-container matColumnDef="exceeded"><th mat-header-cell *matHeaderCellDef>Exceeded</th><td mat-cell *matCellDef="let c">{{ c.thresholdExceeded }}</td></ng-container>
        <ng-container matColumnDef="rate"><th mat-header-cell *matHeaderCellDef>Rate</th><td mat-cell *matCellDef="let c">{{ c.exceededRate | percent: '1.1-1' }}</td></ng-container>
        <ng-container matColumnDef="ci"><th mat-header-cell *matHeaderCellDef>95% interval</th>
          <td mat-cell *matCellDef="let c">{{ c.rateLower95 | percent: '1.1-1' }} – {{ c.rateUpper95 | percent: '1.1-1' }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let c; columns: columns" class="clickable" [class.selected]="selectedId() === c.collectorId" (click)="selectedId.set(c.collectorId)"></tr>
      </table>
      @if (!analytics.isLoading() && analytics.value()?.collectors?.items?.length === 0) { <div class="empty">No collectors meet the minimum specimen count.</div> }
    </div>
    <mat-paginator [length]="analytics.value()?.collectors?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50]" (page)="page($event)" />

    @if (detail.value(); as d) {
      <div class="panel">
        <h3>{{ d.stats.code }} · {{ d.stats.specimens }} specimens · {{ d.stats.exceededRate | percent: '1.1-1' }} exceeded
          (overall {{ d.overallExceededRate | percent: '1.1-1' }})</h3>
        @if (orderableChart(); as c) { <app-chart [config]="c" [height]="320" /> }
      </div>
    }
  `,
  styles: `tr.selected { background: var(--mat-sys-secondary-container); } h3 { font-size: 15px; }`,
})
export class CollectorAnalyticsComponent {
  private readonly api = inject(ApiService);
  protected readonly columns = ['code', 'specimens', 'exceeded', 'rate', 'ci'];
  protected minSpecimens = 30;
  protected search = '';
  protected sortBy = 'rate';
  protected readonly query = signal({ page: 1, pageSize: 25, minSpecimens: 30, sortBy: 'rate', search: undefined as string | undefined });
  protected readonly analytics = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.collectorAnalytics(params) });
  protected readonly selectedId = signal<number | null>(null);
  protected readonly detail = rxResource({
    params: () => this.selectedId(),
    stream: ({ params }) => (params ? this.api.collectorDetail(params) : of(undefined)),
  });

  protected readonly orderableChart = computed<ChartConfiguration | null>(() => {
    const rows = this.detail.value()?.byOrderable.slice(0, 12);
    if (!rows?.length) return null;
    return {
      type: 'bar',
      data: {
        labels: rows.map((r) => r.group),
        datasets: [
          { label: 'Below threshold', data: rows.map((r) => r.counts.belowThreshold), backgroundColor: CHART_COLORS.below },
          { label: 'Threshold exceeded', data: rows.map((r) => r.counts.thresholdExceeded), backgroundColor: CHART_COLORS.exceeded },
          { label: 'Unknown', data: rows.map((r) => r.counts.unknown), backgroundColor: CHART_COLORS.unknown },
        ],
      },
      options: { indexAxis: 'y', scales: { x: { stacked: true }, y: { stacked: true } }, plugins: { legend: { position: 'bottom' } } },
    };
  });

  protected apply(): void {
    this.query.set({ page: 1, pageSize: this.query().pageSize, minSpecimens: Math.max(1, Number(this.minSpecimens) || 1),
      sortBy: this.sortBy, search: this.search.trim() || undefined });
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }
}
