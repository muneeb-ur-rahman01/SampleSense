import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { Router } from '@angular/router';
import { HemolysisBasedStatus, ResultSource } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';

interface ResultQuery {
  page: number;
  pageSize: number;
  search?: string;
  status?: HemolysisBasedStatus;
  orderableId?: number;
  encounterTypeId?: number;
  source?: ResultSource;
}

@Component({
  selector: 'app-result-list',
  imports: [PageHeaderComponent, StatusChipComponent, EnumLabelPipe, FormsModule, DecimalPipe, MatTableModule,
    MatPaginatorModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Hemolysis results"
      subtitle="Order-level measurements with the threshold applied at the time. Status is rule-derived (HI ≥ threshold)." />
    <div class="panel filters">
      <mat-form-field><mat-label>Order / specimen code</mat-label><input matInput [(ngModel)]="search" (keyup.enter)="apply()" /></mat-form-field>
      <mat-form-field><mat-label>Status</mat-label>
        <mat-select [(ngModel)]="status" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option><mat-option value="ThresholdExceeded">Threshold exceeded</mat-option>
          <mat-option value="BelowThreshold">Below threshold</mat-option><mat-option value="Unknown">Unknown</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Orderable</mat-label>
        <mat-select [(ngModel)]="orderableId" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option>
          @for (o of orderables(); track o.id) { <mat-option [value]="o.id">{{ o.name }}</mat-option> }
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Source</mat-label>
        <mat-select [(ngModel)]="source" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option><mat-option value="Imported">Imported</mat-option>
          <mat-option value="Manual">Manual</mat-option><mat-option value="Instrument">Instrument</mat-option>
        </mat-select>
      </mat-form-field>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Search</button>
    </div>
    @if (result.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="result.value()?.items ?? []">
        <ng-container matColumnDef="order"><th mat-header-cell *matHeaderCellDef>Order</th><td mat-cell *matCellDef="let r">{{ r.orderCode }}</td></ng-container>
        <ng-container matColumnDef="specimen"><th mat-header-cell *matHeaderCellDef>Specimen</th><td mat-cell *matCellDef="let r"><b>{{ r.specimenCode }}</b></td></ng-container>
        <ng-container matColumnDef="orderable"><th mat-header-cell *matHeaderCellDef>Orderable</th><td mat-cell *matCellDef="let r">{{ r.orderable }}</td></ng-container>
        <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter</th><td mat-cell *matCellDef="let r">{{ r.encounterType }}</td></ng-container>
        <ng-container matColumnDef="hi"><th mat-header-cell *matHeaderCellDef>HI</th><td mat-cell *matCellDef="let r">{{ r.hemolysisIndex === null ? '—' : (r.hemolysisIndex | number: '1.0-2') }}</td></ng-container>
        <ng-container matColumnDef="threshold"><th mat-header-cell *matHeaderCellDef>Threshold</th><td mat-cell *matCellDef="let r">{{ r.appliedThresholdValue === null ? '—' : (r.appliedThresholdValue | number: '1.0-2') }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Rule-derived status</th><td mat-cell *matCellDef="let r"><app-status-chip kind="hemolysis" [value]="r.hemolysisBasedStatus" /></td></ng-container>
        <ng-container matColumnDef="source"><th mat-header-cell *matHeaderCellDef>Source</th><td mat-cell *matCellDef="let r">{{ r.resultSource | enumLabel }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let r; columns: columns" class="clickable" (click)="router.navigate(['/specimens', r.specimenId])"></tr>
      </table>
      @if (!result.isLoading() && result.value()?.items?.length === 0) { <div class="empty">No results match the filters.</div> }
    </div>
    <mat-paginator [length]="result.value()?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50, 100]" (page)="page($event)" />
  `,
})
export class ResultListComponent {
  private readonly api = inject(ApiService);
  protected readonly router = inject(Router);
  protected readonly columns = ['order', 'specimen', 'orderable', 'encounter', 'hi', 'threshold', 'status', 'source'];
  protected readonly orderables = toSignal(this.api.lookups('orderables'), { initialValue: [] });
  protected search = '';
  protected status?: HemolysisBasedStatus;
  protected orderableId?: number;
  protected source?: ResultSource;
  protected readonly query = signal<ResultQuery>({ page: 1, pageSize: 25 });
  protected readonly result = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.hemolysisResults(params) });

  protected apply(): void {
    this.query.set({ page: 1, pageSize: this.query().pageSize, search: this.search.trim() || undefined,
      status: this.status, orderableId: this.orderableId, source: this.source });
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }
}
