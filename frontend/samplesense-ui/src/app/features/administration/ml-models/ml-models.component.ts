import { DatePipe, JsonPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MLModelVersion } from '../../../core/models/prediction.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { ConfirmDialogComponent } from '../../../shared/components/dialogs.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';

@Component({
  selector: 'app-ml-models',
  imports: [PageHeaderComponent, DatePipe, JsonPipe, MatExpansionModule, MatButtonModule, MatIconModule, MatProgressBarModule],
  template: `
    <app-page-header title="ML model versions"
      subtitle="Register the model served by the Python ML service, review its evaluation, then activate it. Only the active version's predictions are accepted.">
      <button mat-flat-button (click)="sync()" [disabled]="busy()"><mat-icon>sync</mat-icon> Register served model</button>
    </app-page-header>
    @if (models.isLoading() || busy()) { <mat-progress-bar mode="indeterminate" /> }
    @if (models.value()?.length === 0) { <div class="panel empty">No model registered yet. Start the ML service and click "Register served model".</div> }
    <mat-accordion>
      @for (m of models.value() ?? []; track m.id) {
        <mat-expansion-panel>
          <mat-expansion-panel-header>
            <mat-panel-title><b>{{ m.versionLabel }}</b>&nbsp;@if (m.isActive) { <span class="active">ACTIVE</span> }</mat-panel-title>
            <mat-panel-description>{{ m.algorithm }} · trained {{ m.trainedAt | date: 'mediumDate' }} · {{ m.predictionCount }} predictions
              · {{ m.isCalibrated ? 'calibrated' : 'not calibrated (no probabilities shown)' }}</mat-panel-description>
          </mat-expansion-panel-header>
          <div class="kv-grid">
            <div><div class="k">Target</div><div class="v">{{ m.targetDefinition }}</div></div>
            <div><div class="k">Feature set</div><div class="v">{{ m.featureSetVersion }}</div></div>
            <div><div class="k">Artifact SHA-256</div><div class="v mono">{{ m.artifactSha256 }}</div></div>
          </div>
          @if (m.notes) { <p class="warn-note">{{ m.notes }}</p> }
          <h4>Evaluation metrics</h4>
          <pre class="mono metrics">{{ parse(m.metricsJson) | json }}</pre>
          <div class="actions">
            @if (m.isActive) { <button mat-stroked-button (click)="deactivate(m)">Deactivate</button> }
            @else { <button mat-flat-button (click)="activate(m)">Activate this version</button> }
          </div>
        </mat-expansion-panel>
      }
    </mat-accordion>
  `,
  styles: `
    .active { background: #e6f4ea; color: #1e6b34; padding: 0 8px; border-radius: 10px; font-size: 11px; }
    .metrics { background: var(--mat-sys-surface-container); padding: 12px; border-radius: 8px; max-height: 360px; overflow: auto; }
    .actions { display: flex; gap: 8px; margin-top: 8px; }
  `,
})
export class MlModelsComponent {
  private readonly api = inject(ApiService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  protected readonly models = rxResource({ stream: () => this.api.models() });
  protected readonly busy = signal(false);

  protected parse(json: string): unknown {
    try { return JSON.parse(json); } catch { return json; }
  }

  protected sync(): void {
    this.busy.set(true);
    this.api.syncModel().subscribe({
      next: (m) => { this.busy.set(false); this.notifications.success(`Registered ${m.versionLabel} (inactive until you activate it).`); this.models.reload(); },
      error: (err) => { this.busy.set(false); this.notifications.apiError(err, 'The model could not be registered.'); },
    });
  }

  protected activate(m: MLModelVersion): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: `Activate ${m.versionLabel}?`, confirmText: 'Activate',
        message: 'The currently active version will be deactivated. Only predictions from this version will be accepted. Review its evaluation metrics first.' },
    }).afterClosed().subscribe((ok?: boolean) => {
      if (!ok) return;
      this.api.activateModel(m.id).subscribe({
        next: () => { this.notifications.success(`${m.versionLabel} is now active.`); this.models.reload(); },
        error: (err) => this.notifications.apiError(err),
      });
    });
  }

  protected deactivate(m: MLModelVersion): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: `Deactivate ${m.versionLabel}?`, danger: true, confirmText: 'Deactivate',
        message: 'With no active version, prediction requests will be recorded as failed until another version is activated.' },
    }).afterClosed().subscribe((ok?: boolean) => {
      if (!ok) return;
      this.api.deactivateModel(m.id).subscribe({
        next: () => { this.notifications.success(`${m.versionLabel} deactivated.`); this.models.reload(); },
        error: (err) => this.notifications.apiError(err),
      });
    });
  }
}
