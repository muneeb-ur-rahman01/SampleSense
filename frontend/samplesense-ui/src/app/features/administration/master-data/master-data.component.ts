import { Component, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { LookupItem } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PromptDialogComponent } from '../../../shared/components/dialogs.component';

@Component({
  selector: 'app-master-data',
  imports: [PageHeaderComponent, FormsModule, MatTableModule, MatSelectModule, MatFormFieldModule, MatInputModule,
    MatButtonModule, MatIconModule, MatSlideToggleModule, MatCheckboxModule, MatProgressBarModule],
  template: `
    <app-page-header title="Master data" subtitle="Lookup values used by specimens and reports. Items are deactivated, never deleted.">
      <button mat-flat-button (click)="add()"><mat-icon>add</mat-icon> Add item</button>
    </app-page-header>
    <div class="panel filters">
      <mat-form-field><mat-label>Table</mat-label>
        <mat-select [ngModel]="type()" (ngModelChange)="type.set($event)">
          @for (t of types(); track t.key) { <mat-option [value]="t.key">{{ t.displayName }}</mat-option> }
        </mat-select>
      </mat-form-field>
      <mat-checkbox [ngModel]="includeInactive()" (ngModelChange)="includeInactive.set($event)">Show inactive</mat-checkbox>
      <mat-form-field><mat-label>Filter</mat-label><input matInput [(ngModel)]="filter" /></mat-form-field>
    </div>
    @if (items.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="filtered()">
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Name / code</th><td mat-cell *matCellDef="let i"><b>{{ i.name }}</b></td></ng-container>
        <ng-container matColumnDef="active"><th mat-header-cell *matHeaderCellDef>Active</th>
          <td mat-cell *matCellDef="let i"><mat-slide-toggle [checked]="i.isActive" (change)="toggle(i, $event.checked)" /></td></ng-container>
        <ng-container matColumnDef="actions"><th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let i"><button mat-button (click)="rename(i)"><mat-icon>edit</mat-icon> Rename</button></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    </div>
  `,
})
export class MasterDataComponent {
  private readonly api = inject(ApiService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  protected readonly columns = ['name', 'active', 'actions'];
  protected readonly types = toSignal(this.api.lookupTypes(), { initialValue: [] });
  protected readonly type = signal('orderables');
  protected readonly includeInactive = signal(true);
  protected filter = '';
  protected readonly items = rxResource({
    params: () => ({ type: this.type(), includeInactive: this.includeInactive() }),
    stream: ({ params }) => this.api.lookups(params.type, params.includeInactive),
  });

  protected filtered(): LookupItem[] {
    const term = this.filter.trim().toLowerCase();
    return (this.items.value() ?? []).filter((i) => !term || i.name.toLowerCase().includes(term));
  }

  private maxLength(): number {
    return this.types().find((t) => t.key === this.type())?.maxLength ?? 100;
  }

  protected add(): void {
    this.dialog.open(PromptDialogComponent, { data: { title: 'Add item', label: 'Name / code', hint: `Max ${this.maxLength()} characters` } })
      .afterClosed().subscribe((name?: string) => {
        if (!name?.trim()) return;
        this.api.createLookup(this.type(), name.trim()).subscribe({
          next: () => { this.notifications.success('Item added.'); this.items.reload(); },
          error: (err) => this.notifications.apiError(err),
        });
      });
  }

  protected rename(item: LookupItem): void {
    this.dialog.open(PromptDialogComponent, { data: { title: 'Rename item', label: 'Name / code', value: item.name } })
      .afterClosed().subscribe((name?: string) => {
        if (!name?.trim() || name.trim() === item.name) return;
        this.api.renameLookup(this.type(), item.id, name.trim()).subscribe({
          next: () => { this.notifications.success('Item renamed.'); this.items.reload(); },
          error: (err) => this.notifications.apiError(err),
        });
      });
  }

  protected toggle(item: LookupItem, isActive: boolean): void {
    this.api.setLookupActive(this.type(), item.id, isActive).subscribe({
      next: () => this.notifications.success(`${item.name} ${isActive ? 'activated' : 'deactivated'}.`),
      error: (err) => { this.notifications.apiError(err); this.items.reload(); },
    });
  }
}
