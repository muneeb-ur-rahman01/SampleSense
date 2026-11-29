import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { AuditLog } from '../../../core/models/user.model';
import { ApiService } from '../../../core/services/api.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';

interface AuditQuery { page: number; pageSize: number; entityName?: string; entityId?: string; action?: string; from?: string; to?: string; }

@Component({
  selector: 'app-audit-log',
  imports: [PageHeaderComponent, FormsModule, DatePipe, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Audit log" subtitle="Append-only record of sign-ins and every change to application data (password hashes are never logged)." />
    <div class="panel filters">
      <mat-form-field><mat-label>Entity</mat-label><input matInput [(ngModel)]="entityName" placeholder="e.g. Specimen" /></mat-form-field>
      <mat-form-field><mat-label>Entity id</mat-label><input matInput [(ngModel)]="entityId" /></mat-form-field>
      <mat-form-field><mat-label>Action</mat-label>
        <mat-select [(ngModel)]="action"><mat-option [value]="undefined">All</mat-option>
          @for (a of actions; track a) { <mat-option [value]="a">{{ a }}</mat-option> }</mat-select>
      </mat-form-field>
      <mat-form-field><mat-label>From</mat-label><input matInput type="date" [(ngModel)]="from" /></mat-form-field>
      <mat-form-field><mat-label>To</mat-label><input matInput type="date" [(ngModel)]="to" /></mat-form-field>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Search</button>
    </div>
    @if (logs.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="logs.value()?.items ?? []">
        <ng-container matColumnDef="when"><th mat-header-cell *matHeaderCellDef>When</th><td mat-cell *matCellDef="let l">{{ l.occurredAt | date: 'medium' }}</td></ng-container>
        <ng-container matColumnDef="user"><th mat-header-cell *matHeaderCellDef>User</th><td mat-cell *matCellDef="let l">{{ l.userName ?? 'System' }}</td></ng-container>
        <ng-container matColumnDef="action"><th mat-header-cell *matHeaderCellDef>Action</th><td mat-cell *matCellDef="let l"><b>{{ l.action }}</b></td></ng-container>
        <ng-container matColumnDef="entity"><th mat-header-cell *matHeaderCellDef>Entity</th><td mat-cell *matCellDef="let l">{{ l.entityName }} {{ l.entityId ? '#' + l.entityId : '' }}</td></ng-container>
        <ng-container matColumnDef="changes"><th mat-header-cell *matHeaderCellDef>Changes</th>
          <td mat-cell *matCellDef="let l"><button mat-button (click)="selected.set(selected()?.id === l.id ? null : l)">{{ selected()?.id === l.id ? 'Hide' : 'View' }}</button></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    </div>
    <mat-paginator [length]="logs.value()?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize" [pageSizeOptions]="[25, 50, 100]" (page)="page($event)" />
    @if (selected(); as s) {
      <div class="panel changes">
        <div><h4>Before</h4><pre class="mono">{{ pretty(s.oldValuesJson) }}</pre></div>
        <div><h4>After</h4><pre class="mono">{{ pretty(s.newValuesJson) }}</pre></div>
        <div class="muted small">Correlation id: <span class="mono">{{ s.correlationId ?? '—' }}</span></div>
      </div>
    }
  `,
  styles: `.changes { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; } .changes pre { white-space: pre-wrap; word-break: break-word; margin: 0; }
    .small { font-size: 12px; grid-column: 1 / -1; } h4 { margin: 0 0 6px; }`,
})
export class AuditLogComponent {
  private readonly api = inject(ApiService);
  protected readonly columns = ['when', 'user', 'action', 'entity', 'changes'];
  protected readonly actions = ['Create', 'Update', 'Delete', 'Login', 'LoginFailed', 'LockedOut'];
  protected entityName = '';
  protected entityId = '';
  protected action?: string;
  protected from = '';
  protected to = '';
  protected readonly selected = signal<AuditLog | null>(null);
  protected readonly query = signal<AuditQuery>({ page: 1, pageSize: 25 });
  protected readonly logs = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.auditLogs(params) });

  protected apply(): void {
    // "To" is inclusive in the UI: send the start of the following day.
    const to = this.to ? new Date(new Date(this.to).getTime() + 86_400_000).toISOString().slice(0, 10) : undefined;
    this.query.set({ page: 1, pageSize: this.query().pageSize, entityName: this.entityName.trim() || undefined,
      entityId: this.entityId.trim() || undefined, action: this.action, from: this.from || undefined, to });
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }

  protected pretty(json: string | null): string {
    if (!json) return '—';
    try { return JSON.stringify(JSON.parse(json), null, 2); } catch { return json; }
  }
}
