import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { SpecimenDetail } from '../../../core/models/specimen.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { OrderResultsComponent } from '../../specimens/order-results/order-results.component';

/** Quick entry: scan or type a specimen code, then enter the HI for each order. */
@Component({
  selector: 'app-result-entry',
  imports: [PageHeaderComponent, OrderResultsComponent, StatusChipComponent, FormsModule, RouterLink, MatFormFieldModule,
    MatInputModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="Hemolysis result entry"
      subtitle="Find the specimen by its exact code, then record the measured hemolysis index for each order." />
    <div class="panel filters">
      <mat-form-field class="code"><mat-label>Specimen code</mat-label>
        <input matInput [(ngModel)]="code" (keyup.enter)="find()" autofocus />
      </mat-form-field>
      <button mat-flat-button (click)="find()" [disabled]="!code.trim() || busy()"><mat-icon>search</mat-icon> Find</button>
    </div>
    @if (busy()) { <mat-progress-bar mode="indeterminate" /> }
    @if (specimen(); as s) {
      <div class="panel">
        <div class="head">
          <div><b>{{ s.specimenCode }}</b> · patient {{ s.patientCode }} · {{ s.encounterType }} · {{ s.nursingUnit }}</div>
          <div><app-status-chip kind="hemolysis" [value]="s.hemolysisBasedStatus" />
            <a mat-button [routerLink]="['/specimens', s.id]">Open specimen</a></div>
        </div>
        <app-order-results [orders]="s.orders" (changed)="reload(s.id)" />
      </div>
    }
  `,
  styles: `.code { width: 280px; } .head { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; margin-bottom: 12px; }`,
})
export class ResultEntryComponent {
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected code = '';
  protected readonly busy = signal(false);
  protected readonly specimen = signal<SpecimenDetail | null>(null);

  protected find(): void {
    const code = this.code.trim();
    if (!code) return;
    this.busy.set(true);
    this.api.specimens({ search: code, pageSize: 5 }).subscribe({
      next: (page) => {
        const match = page.items.find((s) => s.specimenCode.toLowerCase() === code.toLowerCase());
        if (!match) {
          this.busy.set(false);
          this.specimen.set(null);
          this.notifications.error(`No specimen with code "${code}".`);
          return;
        }
        this.reload(match.id);
      },
      error: (err) => { this.busy.set(false); this.notifications.apiError(err); },
    });
  }

  protected reload(id: number): void {
    this.busy.set(true);
    this.api.specimen(id).subscribe({
      next: (s) => { this.specimen.set(s); this.busy.set(false); },
      error: (err) => { this.busy.set(false); this.notifications.apiError(err); },
    });
  }
}
