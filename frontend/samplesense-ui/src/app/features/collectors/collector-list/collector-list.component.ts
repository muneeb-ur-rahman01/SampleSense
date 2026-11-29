import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { ROLE_GROUPS } from '../../../core/models/common.model';
import { Collector } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PromptDialogComponent } from '../../../shared/components/dialogs.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';

@Component({
  selector: 'app-collector-list',
  imports: [PageHeaderComponent, HasRoleDirective, FormsModule, RouterLink, MatTableModule, MatPaginatorModule,
    MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatProgressBarModule, MatSlideToggleModule],
  template: `
    <app-page-header title="Collectors" subtitle="Staff who collect specimens. Imported collectors have a code only.">
      <a mat-stroked-button routerLink="/collectors/analytics" *appHasRole="groups.managers"><mat-icon>query_stats</mat-icon> Analytics</a>
    </app-page-header>
    <div class="panel filters">
      <mat-form-field><mat-label>Code or name</mat-label><input matInput [(ngModel)]="search" (keyup.enter)="apply()" /></mat-form-field>
      <button mat-stroked-button (click)="apply()"><mat-icon>search</mat-icon> Search</button>
    </div>
    @if (result.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="result.value()?.items ?? []">
        <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let c"><b>{{ c.code }}</b></td></ng-container>
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Display name</th>
          <td mat-cell *matCellDef="let c">{{ c.displayName ?? '—' }}
            @if (isAdmin) { <button mat-icon-button (click)="rename(c)" aria-label="Edit name"><mat-icon>edit</mat-icon></button> }
          </td></ng-container>
        <ng-container matColumnDef="specimens"><th mat-header-cell *matHeaderCellDef>Specimens</th><td mat-cell *matCellDef="let c">{{ c.specimenCount }}</td></ng-container>
        <ng-container matColumnDef="active"><th mat-header-cell *matHeaderCellDef>Active</th>
          <td mat-cell *matCellDef="let c"><mat-slide-toggle [checked]="c.isActive" [disabled]="!isAdmin" (change)="toggle(c, $event.checked)" /></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    </div>
    <mat-paginator [length]="result.value()?.totalCount ?? 0" [pageIndex]="query().page - 1" [pageSize]="query().pageSize"
      [pageSizeOptions]="[10, 25, 50, 100]" (page)="page($event)" />
  `,
})
export class CollectorListComponent {
  private readonly api = inject(ApiService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  protected readonly groups = ROLE_GROUPS;
  protected readonly isAdmin = inject(AuthService).hasAnyRole(ROLE_GROUPS.adminOnly);
  protected readonly columns = ['code', 'name', 'specimens', 'active'];
  protected search = '';
  protected readonly query = signal({ page: 1, pageSize: 25, search: undefined as string | undefined });
  protected readonly result = rxResource({ params: () => this.query(), stream: ({ params }) => this.api.collectors(params) });

  protected apply(): void {
    this.query.update((q) => ({ ...q, page: 1, search: this.search.trim() || undefined }));
  }

  protected page(e: PageEvent): void {
    this.query.update((q) => ({ ...q, page: e.pageIndex + 1, pageSize: e.pageSize }));
  }

  protected rename(c: Collector): void {
    this.dialog.open(PromptDialogComponent, {
      data: { title: `Display name for ${c.code}`, label: 'Display name', value: c.displayName ?? '', required: false },
    }).afterClosed().subscribe((name?: string) => {
      if (name === undefined) return;
      this.api.updateCollector(c.id, name.trim() || null).subscribe({
        next: () => { this.notifications.success('Collector updated.'); this.result.reload(); },
        error: (err) => this.notifications.apiError(err),
      });
    });
  }

  protected toggle(c: Collector, isActive: boolean): void {
    this.api.setCollectorActive(c.id, isActive).subscribe({
      next: () => this.notifications.success(`${c.code} ${isActive ? 'activated' : 'deactivated'}.`),
      error: (err) => { this.notifications.apiError(err); this.result.reload(); },
    });
  }
}
