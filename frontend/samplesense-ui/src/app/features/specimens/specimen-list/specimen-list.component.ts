import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { ActualSampleStatus, HemolysisBasedStatus, ROLE_GROUPS } from '../../../core/models/common.model';
import { SpecimenQuery } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';

@Component({
  selector: 'app-specimen-list',
  imports: [PageHeaderComponent, StatusChipComponent, HasRoleDirective, FormsModule, RouterLink, DatePipe,
    MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatCheckboxModule,
    MatButtonModule, MatIconModule, MatProgressBarModule, MatTooltipModule],
  template: `
    <app-page-header title="Specimens"
      subtitle="Hemolysis status is rule-derived (HI ≥ threshold). Verified outcome is recorded separately by authorised staff.">
      <a mat-flat-button routerLink="/specimens/new" *appHasRole="groups.labStaff"><mat-icon>add</mat-icon> New specimen</a>
    </app-page-header>

    <div class="panel filters">
      <mat-form-field><mat-label>Specimen / patient code</mat-label>
        <input matInput [(ngModel)]="search" (keyup.enter)="apply()" placeholder="Starts with…" />
      </mat-form-field>
      <mat-form-field><mat-label>Encounter type</mat-label>
        <mat-select [(ngModel)]="encounterTypeId" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option>
          @for (e of encounterTypes(); track e.id) { <mat-option [value]="e.id">{{ e.name }}</mat-option> }
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Rule-derived status</mat-label>
        <mat-select [(ngModel)]="hemolysisStatus" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option>
          <mat-option value="ThresholdExceeded">Threshold exceeded</mat-option>
          <mat-option value="BelowThreshold">Below threshold</mat-option>
          <mat-option value="Unknown">Unknown</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>Verified outcome</mat-label>
        <mat-select [(ngModel)]="outcome" (selectionChange)="apply()">
          <mat-option [value]="undefined">All</mat-option>
          <mat-option value="awaiting">Awaiting verification</mat-option>
          <mat-option value="Accepted">Accepted</mat-option>
          <mat-option value="Rejected">Rejected</mat-option>
          <mat-option value="NotApplicable">Not applicable</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-checkbox [(ngModel)]="conflictsOnly" (change)="apply()">Source conflicts only</mat-checkbox>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Search</button>
    </div>

    @if (result.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="result.value()?.items ?? []">
        <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Specimen</th>
          <td mat-cell *matCellDef="let s"><b>{{ s.specimenCode }}</b>
            @if (s.hasSourceDataConflict) { <mat-icon class="flag" matTooltip="Source data conflict flagged during import">flag</mat-icon> }
          </td></ng-container>
        <ng-container matColumnDef="patient"><th mat-header-cell *matHeaderCellDef>Patient</th><td mat-cell *matCellDef="let s">{{ s.patientCode }}</td></ng-container>
        <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter</th><td mat-cell *matCellDef="let s">{{ s.encounterType }}</td></ng-container>
        <ng-container matColumnDef="unit"><th mat-header-cell *matHeaderCellDef>Unit</th><td mat-cell *matCellDef="let s">{{ s.nursingUnit }}</td></ng-container>
        <ng-container matColumnDef="collected"><th mat-header-cell *matHeaderCellDef>Collected</th>
          <td mat-cell *matCellDef="let s">
            @if (s.collectionDate) { {{ s.collectionDate | date: 'mediumDate' }} } @else { Day {{ s.collectionDayOfMonth }} }
            {{ s.collectionTime.slice(0, 5) }}
          </td></ng-container>
        <ng-container matColumnDef="orders"><th mat-header-cell *matHeaderCellDef>Orders</th><td mat-cell *matCellDef="let s">{{ s.orderCount }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Rule-derived status</th>
          <td mat-cell *matCellDef="let s"><app-status-chip kind="hemolysis" [value]="s.hemolysisBasedStatus" /></td></ng-container>
        <ng-container matColumnDef="outcome"><th mat-header-cell *matHeaderCellDef>Verified outcome</th>
          <td mat-cell *matCellDef="let s"><app-status-chip kind="outcome" [value]="s.actualSampleStatus" /></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let s; columns: columns" class="clickable" (click)="open(s.id)"></tr>
      </table>
      @if (!result.isLoading() && result.value()?.items?.length === 0) { <div class="empty">No specimens match the filters.</div> }
    </div>
    <mat-paginator [length]="result.value()?.totalCount ?? 0" [pageIndex]="query().page! - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50, 100]" (page)="page($event)" />
  `,
  styles: `.flag { font-size: 16px; width: 16px; height: 16px; vertical-align: middle; color: #b07b00; margin-left: 4px; }`,
})
export class SpecimenListComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly groups = ROLE_GROUPS;
  protected readonly columns = ['code', 'patient', 'encounter', 'unit', 'collected', 'orders', 'status', 'outcome'];

  protected search = '';
  protected encounterTypeId?: number;
  protected hemolysisStatus?: HemolysisBasedStatus;
  protected outcome?: ActualSampleStatus | 'awaiting';
  protected conflictsOnly = false;

  protected readonly encounterTypes = toSignal(this.api.lookups('encounter-types'), { initialValue: [] });
  protected readonly query = signal<SpecimenQuery>({ page: 1, pageSize: 25 });
  protected readonly result = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.specimens(params) });

  protected apply(): void {
    this.query.set({
      page: 1,
      pageSize: this.query().pageSize,
      search: this.search.trim() || undefined,
      encounterTypeId: this.encounterTypeId,
      hemolysisStatus: this.hemolysisStatus,
      actualStatus: this.outcome && this.outcome !== 'awaiting' ? this.outcome : undefined,
      awaitingOutcome: this.outcome === 'awaiting' ? true : undefined,
      hasSourceDataConflict: this.conflictsOnly || undefined,
    });
  }

  protected page(event: PageEvent): void {
    this.query.update((q) => ({ ...q, page: event.pageIndex + 1, pageSize: event.pageSize }));
  }

  protected open(id: number): void {
    void this.router.navigate(['/specimens', id]);
  }
}
