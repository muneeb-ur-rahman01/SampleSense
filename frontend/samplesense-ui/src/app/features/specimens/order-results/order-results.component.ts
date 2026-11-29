import { DecimalPipe } from '@angular/common';
import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ROLE_GROUPS } from '../../../core/models/common.model';
import { SpecimenOrder } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';

/**
 * Orders of a specimen with their hemolysis results. Lab staff can enter an HI for orders without a result;
 * recorded results are never overwritten. Used by specimen details and the result-entry screen.
 */
@Component({
  selector: 'app-order-results',
  imports: [MatTableModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatTooltipModule,
    FormsModule, DecimalPipe, StatusChipComponent, EnumLabelPipe],
  template: `
    <div class="table-wrap">
      <table mat-table [dataSource]="orders()">
        <ng-container matColumnDef="order"><th mat-header-cell *matHeaderCellDef>Order</th>
          <td mat-cell *matCellDef="let o">{{ o.orderCode }}
            @if (o.hasSourceDataConflict) { <mat-icon class="flag" matTooltip="Source data conflict flagged during import">flag</mat-icon> }
          </td></ng-container>
        <ng-container matColumnDef="orderable"><th mat-header-cell *matHeaderCellDef>Orderable</th><td mat-cell *matCellDef="let o">{{ o.orderable }}</td></ng-container>
        <ng-container matColumnDef="hi"><th mat-header-cell *matHeaderCellDef>Hemolysis index</th>
          <td mat-cell *matCellDef="let o">
            @if (o.result) {
              {{ o.result.hemolysisIndex === null ? 'Not measured' : (o.result.hemolysisIndex | number: '1.0-2') }}
            } @else if (canEnter()) {
              <span class="entry">
                <mat-form-field class="hi-field"><mat-label>HI</mat-label>
                  <input matInput type="number" min="0" [(ngModel)]="draft[o.id]" (keyup.enter)="save(o)" />
                </mat-form-field>
                <button mat-stroked-button (click)="save(o)" [disabled]="saving() === o.id || draft[o.id] === null || draft[o.id] === undefined">Save</button>
              </span>
            } @else { <span class="muted">Awaiting result</span> }
          </td></ng-container>
        <ng-container matColumnDef="threshold"><th mat-header-cell *matHeaderCellDef>Applied threshold</th>
          <td mat-cell *matCellDef="let o">{{ o.result?.appliedThresholdValue === null || o.result?.appliedThresholdValue === undefined ? '—' : (o.result.appliedThresholdValue | number: '1.0-2') }}</td></ng-container>
        <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Rule-derived status</th>
          <td mat-cell *matCellDef="let o">@if (o.result) { <app-status-chip kind="hemolysis" [value]="o.result.hemolysisBasedStatus" /> } @else { — }</td></ng-container>
        <ng-container matColumnDef="source"><th mat-header-cell *matHeaderCellDef>Source</th>
          <td mat-cell *matCellDef="let o">{{ o.result?.resultSource | enumLabel }}</td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    </div>
    @if (canEnter()) {
      <p class="muted small">Status is derived automatically with the threshold in effect on the collection date. A recorded result cannot be changed.</p>
    }
  `,
  styles: `
    .entry { display: inline-flex; gap: 8px; align-items: center; }
    .hi-field { width: 110px; }
    .flag { font-size: 16px; width: 16px; height: 16px; vertical-align: middle; color: #b07b00; }
    .small { font-size: 12px; margin-top: 8px; }
  `,
})
export class OrderResultsComponent {
  readonly orders = input.required<SpecimenOrder[]>();
  readonly changed = output<void>();

  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly canEnter = signal(inject(AuthService).hasAnyRole(ROLE_GROUPS.labStaff));
  protected readonly saving = signal<number | null>(null);
  protected readonly draft: Record<number, number | null> = {};
  protected readonly columns = ['order', 'orderable', 'hi', 'threshold', 'status', 'source'];

  protected save(order: SpecimenOrder): void {
    const value = this.draft[order.id];
    if (value === null || value === undefined || value < 0) return;
    this.saving.set(order.id);
    this.api.recordHemolysisResult(order.id, value).subscribe({
      next: (result) => {
        this.saving.set(null);
        this.notifications.success(`Result saved for ${order.orderCode}: ${result.hemolysisBasedStatus.replace(/([A-Z])/g, ' $1').trim().toLowerCase()} (rule-derived).`);
        this.changed.emit();
      },
      error: (err) => {
        this.saving.set(null);
        this.notifications.apiError(err, 'The result could not be saved.');
      },
    });
  }
}
