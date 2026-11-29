import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { Router, RouterLink } from '@angular/router';
import { ROLE_GROUPS } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';

@Component({
  selector: 'app-patient-list',
  imports: [PageHeaderComponent, HasRoleDirective, FormsModule, RouterLink, MatTableModule, MatPaginatorModule,
    MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Patients" subtitle="Minimum necessary data only: pseudonymous patient code and sex.">
      <a mat-flat-button routerLink="/patients/new" *appHasRole="groups.labStaff"><mat-icon>person_add</mat-icon> New patient</a>
    </app-page-header>
    <div class="panel filters">
      <mat-form-field><mat-label>Patient code</mat-label><input matInput [(ngModel)]="search" (keyup.enter)="apply()" placeholder="Starts with…" /></mat-form-field>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Search</button>
    </div>
    @if (result.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="result.value()?.items ?? []">
        <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Patient code</th><td mat-cell *matCellDef="let p"><b>{{ p.patientCode }}</b></td></ng-container>
        <ng-container matColumnDef="sex"><th mat-header-cell *matHeaderCellDef>Sex</th><td mat-cell *matCellDef="let p">{{ p.sex }}</td></ng-container>
        <ng-container matColumnDef="specimens"><th mat-header-cell *matHeaderCellDef>Specimens</th><td mat-cell *matCellDef="let p">{{ p.specimenCount }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let p; columns: columns" class="clickable" (click)="open(p.id)"></tr>
      </table>
      @if (!result.isLoading() && result.value()?.items?.length === 0) { <div class="empty">No patients found.</div> }
    </div>
    <mat-paginator [length]="result.value()?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50, 100]" (page)="page($event)" />
  `,
})
export class PatientListComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly groups = ROLE_GROUPS;
  protected readonly columns = ['code', 'sex', 'specimens'];
  protected search = '';
  protected readonly query = signal({ page: 1, pageSize: 25, search: undefined as string | undefined });
  protected readonly result = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.patients(params) });

  protected apply(): void {
    this.query.update((q) => ({ ...q, page: 1, search: this.search.trim() || undefined }));
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }

  protected open(id: number): void {
    void this.router.navigate(['/patients', id]);
  }
}
