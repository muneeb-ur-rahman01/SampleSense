import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogComponent } from '../../../shared/components/dialogs.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';

@Component({
  selector: 'app-imports',
  imports: [PageHeaderComponent, StatusChipComponent, DatePipe, DecimalPipe, MatTableModule, MatButtonModule, MatIconModule,
    MatProgressBarModule, MatTooltipModule],
  template: `
    <app-page-header title="Dataset imports" subtitle="Lineage of every import run. Imports are all-or-nothing and cannot be repeated for the same file.">
      <button mat-flat-button (click)="run()" [disabled]="running()"><mat-icon>upload_file</mat-icon> Import cleaned Kaggle dataset</button>
    </app-page-header>
    <div class="note">Run <span class="mono">ml-service/src/preprocessing/clean_data.py</span> first. The import verifies each processed file against the
      hashes in <span class="mono">cleaning_report.json</span>. It can take a few minutes.</div>
    @if (imports.isLoading() || running()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="imports.value() ?? []">
        <ng-container matColumnDef="id"><th mat-header-cell *matHeaderCellDef>#</th><td mat-cell *matCellDef="let i">{{ i.id }}</td></ng-container>
        <ng-container matColumnDef="file"><th mat-header-cell *matHeaderCellDef>File</th>
          <td mat-cell *matCellDef="let i"><b>{{ i.fileName }}</b><div class="mono muted" [matTooltip]="i.fileSha256">{{ i.fileSha256.slice(0, 16) }}…</div></td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th>
          <td mat-cell *matCellDef="let i"><app-status-chip kind="prediction" [value]="i.status === 'Running' ? 'Pending' : i.status" /></td></ng-container>
        <ng-container matColumnDef="rows"><th mat-header-cell *matHeaderCellDef>Rows read → imported</th>
          <td mat-cell *matCellDef="let i">{{ i.rowsRead | number }} → {{ i.rowsImported | number }}
            <div class="muted small">{{ i.exactDuplicatesRemoved | number }} exact dup. · {{ i.orderDuplicatesResolved | number }} order dup. · {{ i.conflictsFlagged }} conflicts</div></td></ng-container>
        <ng-container matColumnDef="when"><th mat-header-cell *matHeaderCellDef>Started → completed</th>
          <td mat-cell *matCellDef="let i">{{ i.startedAt | date: 'short' }} → {{ i.completedAt ? (i.completedAt | date: 'shortTime') : '…' }}</td></ng-container>
        <ng-container matColumnDef="notes"><th mat-header-cell *matHeaderCellDef>Notes</th><td mat-cell *matCellDef="let i" class="small">{{ i.notes }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
      @if (imports.value()?.length === 0) { <div class="empty">No imports yet.</div> }
    </div>
  `,
  styles: `.small { font-size: 12px; }`,
})
export class ImportsComponent {
  private readonly api = inject(ApiService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  protected readonly columns = ['id', 'file', 'status', 'rows', 'when', 'notes'];
  protected readonly imports = rxResource({ stream: () => this.api.datasetImports() });
  protected readonly running = signal(false);

  protected run(): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Import the cleaned dataset?', confirmText: 'Start import',
        message: 'All rows are written in one transaction. The same file cannot be imported twice.' },
    }).afterClosed().subscribe((ok?: boolean) => {
      if (!ok) return;
      this.running.set(true);
      this.api.runKaggleImport().subscribe({
        next: (r) => { this.running.set(false); this.notifications.success(`Import #${r.id} completed: ${r.rowsImported} orders.`); this.imports.reload(); },
        error: (err) => { this.running.set(false); this.notifications.apiError(err, 'The import failed.'); this.imports.reload(); },
      });
    });
  }
}
