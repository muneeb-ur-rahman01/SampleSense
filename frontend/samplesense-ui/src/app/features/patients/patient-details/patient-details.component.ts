import { DatePipe } from '@angular/common';
import { Component, inject, input, numberAttribute } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { ROLE_GROUPS } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';

@Component({
  selector: 'app-patient-details',
  imports: [PageHeaderComponent, StatusChipComponent, HasRoleDirective, RouterLink, DatePipe, MatTableModule,
    MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    @if (patient.value(); as p) {
      <app-page-header [title]="'Patient ' + p.patientCode" [subtitle]="p.sex + ' · ' + p.specimenCount + ' specimen(s)'">
        <a mat-button routerLink="/patients"><mat-icon>arrow_back</mat-icon> Patients</a>
        <a mat-flat-button routerLink="/specimens/new" *appHasRole="groups.labStaff"><mat-icon>add</mat-icon> New specimen</a>
      </app-page-header>
    }
    @if (patient.isLoading() || specimens.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <h3>Specimens</h3>
    <div class="table-wrap">
      <table mat-table [dataSource]="specimens.value()?.items ?? []">
        <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Specimen</th><td mat-cell *matCellDef="let s"><b>{{ s.specimenCode }}</b></td></ng-container>
        <ng-container matColumnDef="collected"><th mat-header-cell *matHeaderCellDef>Collected</th>
          <td mat-cell *matCellDef="let s">@if (s.collectionDate) { {{ s.collectionDate | date: 'mediumDate' }} } @else { Day {{ s.collectionDayOfMonth }} } {{ s.collectionTime.slice(0, 5) }}</td></ng-container>
        <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter</th><td mat-cell *matCellDef="let s">{{ s.encounterType }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Rule-derived status</th><td mat-cell *matCellDef="let s"><app-status-chip kind="hemolysis" [value]="s.hemolysisBasedStatus" /></td></ng-container>
        <ng-container matColumnDef="outcome"><th mat-header-cell *matHeaderCellDef>Verified outcome</th><td mat-cell *matCellDef="let s"><app-status-chip kind="outcome" [value]="s.actualSampleStatus" /></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let s; columns: columns" class="clickable" (click)="router.navigate(['/specimens', s.id])"></tr>
      </table>
      @if (specimens.value()?.items?.length === 0) { <div class="empty">No specimens for this patient.</div> }
    </div>
  `,
})
export class PatientDetailsComponent {
  readonly id = input.required({ transform: numberAttribute });
  private readonly api = inject(ApiService);
  protected readonly router = inject(Router);
  protected readonly groups = ROLE_GROUPS;
  protected readonly columns = ['code', 'collected', 'encounter', 'status', 'outcome'];
  protected readonly patient = rxResource({ params: () => this.id(), stream: ({ params }) => this.api.patient(params) });
  protected readonly specimens = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.specimens({ patientId: params, pageSize: 100 }),
  });
}
