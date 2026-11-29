import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { MatTabsModule } from '@angular/material/tabs';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';

/** Effective-dated thresholds and redraw costs: a change adds a new version and closes the current one. */
@Component({
  selector: 'app-thresholds',
  imports: [PageHeaderComponent, ReactiveFormsModule, FormsModule, DatePipe, DecimalPipe, MatTabsModule, MatTableModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Thresholds and redraw costs"
      subtitle="History is never overwritten. A new version closes the current one on its start date; past results keep the threshold they were evaluated with." />
    <mat-tab-group>
      <mat-tab label="HI redraw thresholds">
        <div class="tab">
          <form class="panel filters" [formGroup]="thresholdForm" (ngSubmit)="addThreshold()">
            <mat-form-field class="wide"><mat-label>Orderable</mat-label>
              <mat-select formControlName="orderableId" (selectionChange)="orderableFilter.set($event.value)">
                @for (o of orderables(); track o.id) { <mat-option [value]="o.id">{{ o.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <mat-form-field><mat-label>New threshold (HI)</mat-label><input matInput type="number" min="0.01" formControlName="thresholdValue" /></mat-form-field>
            <mat-form-field><mat-label>Effective from</mat-label><input matInput type="date" formControlName="effectiveFrom" /></mat-form-field>
            <mat-form-field class="wide"><mat-label>Notes</mat-label><input matInput formControlName="notes" maxlength="250" /></mat-form-field>
            <button mat-flat-button type="submit" [disabled]="thresholdForm.invalid"><mat-icon>add</mat-icon> Add version</button>
            <button mat-button type="button" (click)="orderableFilter.set(null); thresholdForm.controls.orderableId.reset()">Show all</button>
          </form>
          @if (thresholds.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
          <div class="table-wrap">
            <table mat-table [dataSource]="thresholds.value() ?? []">
              <ng-container matColumnDef="orderable"><th mat-header-cell *matHeaderCellDef>Orderable</th><td mat-cell *matCellDef="let t"><b>{{ t.orderableName }}</b></td></ng-container>
              <ng-container matColumnDef="value"><th mat-header-cell *matHeaderCellDef>Threshold</th><td mat-cell *matCellDef="let t">{{ t.thresholdValue | number: '1.0-2' }}</td></ng-container>
              <ng-container matColumnDef="from"><th mat-header-cell *matHeaderCellDef>From</th><td mat-cell *matCellDef="let t">{{ t.isBaseline ? 'Baseline (no start date)' : (t.effectiveFrom | date: 'mediumDate') }}</td></ng-container>
              <ng-container matColumnDef="to"><th mat-header-cell *matHeaderCellDef>To (exclusive)</th><td mat-cell *matCellDef="let t">{{ t.effectiveTo ? (t.effectiveTo | date: 'mediumDate') : 'Current' }}</td></ng-container>
              <ng-container matColumnDef="notes"><th mat-header-cell *matHeaderCellDef>Notes</th><td mat-cell *matCellDef="let t" class="muted">{{ t.notes }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="thresholdColumns"></tr>
              <tr mat-row *matRowDef="let row; columns: thresholdColumns"></tr>
            </table>
          </div>
        </div>
      </mat-tab>
      <mat-tab label="Redraw costs">
        <div class="tab">
          <form class="panel filters" [formGroup]="costForm" (ngSubmit)="addCost()">
            <mat-form-field class="wide"><mat-label>Encounter type</mat-label>
              <mat-select formControlName="encounterTypeId">@for (e of encounterTypes(); track e.id) { <mat-option [value]="e.id">{{ e.name }}</mat-option> }</mat-select>
            </mat-form-field>
            <mat-form-field><mat-label>New cost per redraw</mat-label><input matInput type="number" min="0" formControlName="cost" /></mat-form-field>
            <mat-form-field><mat-label>Effective from</mat-label><input matInput type="date" formControlName="effectiveFrom" /></mat-form-field>
            <button mat-flat-button type="submit" [disabled]="costForm.invalid"><mat-icon>add</mat-icon> Add version</button>
          </form>
          <p class="muted">The source dataset does not state a currency.</p>
          <div class="table-wrap">
            <table mat-table [dataSource]="costs.value() ?? []">
              <ng-container matColumnDef="encounter"><th mat-header-cell *matHeaderCellDef>Encounter type</th><td mat-cell *matCellDef="let c"><b>{{ c.encounterTypeName }}</b></td></ng-container>
              <ng-container matColumnDef="cost"><th mat-header-cell *matHeaderCellDef>Cost</th><td mat-cell *matCellDef="let c">{{ c.cost | number: '1.2-2' }}</td></ng-container>
              <ng-container matColumnDef="from"><th mat-header-cell *matHeaderCellDef>From</th><td mat-cell *matCellDef="let c">{{ c.isBaseline ? 'Baseline (no start date)' : (c.effectiveFrom | date: 'mediumDate') }}</td></ng-container>
              <ng-container matColumnDef="to"><th mat-header-cell *matHeaderCellDef>To (exclusive)</th><td mat-cell *matCellDef="let c">{{ c.effectiveTo ? (c.effectiveTo | date: 'mediumDate') : 'Current' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="costColumns"></tr>
              <tr mat-row *matRowDef="let row; columns: costColumns"></tr>
            </table>
          </div>
        </div>
      </mat-tab>
    </mat-tab-group>
  `,
  styles: `.tab { padding-top: 16px; } .wide { width: 280px !important; }`,
})
export class ThresholdsComponent {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly today = new Date().toISOString().slice(0, 10);

  protected readonly thresholdColumns = ['orderable', 'value', 'from', 'to', 'notes'];
  protected readonly costColumns = ['encounter', 'cost', 'from', 'to'];
  protected readonly orderables = toSignal(this.api.lookups('orderables'), { initialValue: [] });
  protected readonly encounterTypes = toSignal(this.api.lookups('encounter-types'), { initialValue: [] });
  protected readonly orderableFilter = signal<number | null>(null);
  protected readonly thresholds = rxResource({
    params: () => this.orderableFilter(),
    stream: ({ params }) => this.api.thresholds(params ?? undefined),
  });
  protected readonly costs = rxResource({ stream: () => this.api.redrawCosts() });
  protected readonly selectedName = computed(() => this.orderables().find((o) => o.id === this.orderableFilter())?.name);

  protected readonly thresholdForm = this.fb.group({
    orderableId: this.fb.control<number | null>(null, Validators.required),
    thresholdValue: this.fb.control<number | null>(null, [Validators.required, Validators.min(0.01)]),
    effectiveFrom: [this.today, Validators.required],
    notes: [''],
  });

  protected readonly costForm = this.fb.group({
    encounterTypeId: this.fb.control<number | null>(null, Validators.required),
    cost: this.fb.control<number | null>(null, [Validators.required, Validators.min(0)]),
    effectiveFrom: [this.today, Validators.required],
  });

  protected addThreshold(): void {
    const v = this.thresholdForm.getRawValue();
    this.api.createThreshold({ orderableId: v.orderableId!, thresholdValue: v.thresholdValue!, effectiveFrom: v.effectiveFrom, notes: v.notes.trim() || null })
      .subscribe({
        next: () => {
          this.notifications.success('Threshold version added; the previous version was closed.');
          this.thresholdForm.patchValue({ thresholdValue: null, notes: '' });
          this.thresholds.reload();
        },
        error: (err) => this.notifications.apiError(err, 'The threshold could not be added.'),
      });
  }

  protected addCost(): void {
    const v = this.costForm.getRawValue();
    this.api.createRedrawCost({ encounterTypeId: v.encounterTypeId!, cost: v.cost!, effectiveFrom: v.effectiveFrom }).subscribe({
      next: () => { this.notifications.success('Cost version added.'); this.costForm.patchValue({ cost: null }); this.costs.reload(); },
      error: (err) => this.notifications.apiError(err, 'The cost could not be added.'),
    });
  }
}
