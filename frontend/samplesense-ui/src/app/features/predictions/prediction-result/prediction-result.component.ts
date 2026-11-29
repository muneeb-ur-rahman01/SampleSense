import { DatePipe, JsonPipe, PercentPipe } from '@angular/common';
import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { ROLE_GROUPS } from '../../../core/models/common.model';
import { ApiService } from '../../../core/services/api.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { StatusChipComponent } from '../../../shared/components/status-chip.component';
import { HasRoleDirective } from '../../../shared/directives/has-role.directive';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';

@Component({
  selector: 'app-prediction-result',
  imports: [PageHeaderComponent, StatusChipComponent, HasRoleDirective, EnumLabelPipe, RouterLink, FormsModule, DatePipe,
    PercentPipe, JsonPipe, MatButtonModule, MatButtonToggleModule, MatFormFieldModule, MatInputModule, MatIconModule, MatProgressBarModule],
  template: `
    @if (detail.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    @if (detail.value(); as d) {
      <app-page-header [title]="'Prediction #' + d.prediction.id" [subtitle]="'Specimen ' + d.prediction.specimenCode">
        <a mat-button [routerLink]="['/specimens', d.prediction.specimenId]"><mat-icon>science</mat-icon> Open specimen</a>
        <a mat-button routerLink="/predictions"><mat-icon>history</mat-icon> History</a>
      </app-page-header>

      @if (d.prediction.predictionStatus !== 'Completed') {
        <div class="warn-note"><b>No prediction is available.</b> Status: {{ d.prediction.predictionStatus | enumLabel }}.
          {{ d.prediction.errorMessage }} Nothing was estimated or substituted.</div>
      }

      <section class="result">
        <div class="box main">
          <div class="label">Predicted risk (ML)</div>
          @if (d.prediction.predictedRiskLevel) { <app-status-chip kind="risk" [value]="d.prediction.predictedRiskLevel" /> } @else { <span>—</span> }
          <div class="hint">
            @if (d.prediction.riskProbability !== null) { Calibrated probability: <b>{{ d.prediction.riskProbability | percent: '1.1-1' }}</b> }
            @else if (d.prediction.predictionStatus === 'Completed') { No probability shown: this model version is not calibrated. }
          </div>
          <div class="hint">Predicted redraw risk: {{ d.prediction.predictedRedrawRisk }}</div>
        </div>
        <div class="box">
          <div class="label">Rule-derived status (from measured HI)</div>
          <app-status-chip kind="hemolysis" [value]="d.prediction.specimenHemolysisBasedStatus" />
          <div class="hint">Shown for comparison only.</div>
        </div>
        <div class="box">
          <div class="label">Verified laboratory outcome</div>
          <app-status-chip kind="outcome" [value]="d.prediction.specimenActualSampleStatus" />
        </div>
      </section>

      <div class="panel">
        <div class="kv-grid">
          <div><div class="k">Model version</div><div class="v">{{ d.prediction.modelVersion ?? '—' }}</div></div>
          <div><div class="k">Requested</div><div class="v">{{ d.prediction.requestedAt | date: 'medium' }}</div></div>
          <div><div class="k">Completed</div><div class="v">{{ d.prediction.completedAt ? (d.prediction.completedAt | date: 'medium') : '—' }}</div></div>
          <div><div class="k">Requested by</div><div class="v">{{ d.prediction.requestedByName }}</div></div>
        </div>
        <h3>Input sent to the model</h3>
        <pre class="mono features">{{ features() | json }}</pre>
      </div>

      <div class="panel">
        <h3>Feedback</h3>
        @for (f of d.feedback; track f.id) {
          <div class="feedback"><b>{{ f.submittedByName }}</b> · {{ f.createdAt | date: 'short' }}
            @if (f.wasUseful !== null) { · {{ f.wasUseful ? 'Useful' : 'Not useful' }} }
            @if (f.comment) { <div>{{ f.comment }}</div> }</div>
        } @empty { <p class="muted">No feedback yet.</p> }
        <div *appHasRole="groups.labStaff" class="feedback-form">
          <mat-button-toggle-group [(ngModel)]="useful">
            <mat-button-toggle [value]="true"><mat-icon>thumb_up</mat-icon> Useful</mat-button-toggle>
            <mat-button-toggle [value]="false"><mat-icon>thumb_down</mat-icon> Not useful</mat-button-toggle>
          </mat-button-toggle-group>
          <mat-form-field class="comment"><mat-label>Comment</mat-label><input matInput [(ngModel)]="comment" maxlength="1000" /></mat-form-field>
          <button mat-stroked-button (click)="sendFeedback()" [disabled]="(useful === null && !comment.trim()) || sending()">Submit</button>
        </div>
      </div>
    }
  `,
  styles: `
    .result { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 16px; margin-bottom: 16px; }
    .box { background: var(--mat-sys-surface-container-lowest); border: 1px solid var(--mat-sys-outline-variant); border-radius: 12px; padding: 14px 16px; }
    .box.main { border-left: 4px solid var(--mat-sys-primary); }
    .label { font-size: 12px; color: var(--mat-sys-on-surface-variant); margin-bottom: 8px; }
    .hint { font-size: 12px; color: var(--mat-sys-on-surface-variant); margin-top: 8px; }
    .features { background: var(--mat-sys-surface-container); padding: 12px; border-radius: 8px; overflow: auto; }
    .feedback { padding: 8px 0; border-bottom: 1px dashed var(--mat-sys-outline-variant); }
    .feedback-form { display: flex; gap: 12px; align-items: center; flex-wrap: wrap; margin-top: 12px; }
    .comment { flex: 1; min-width: 260px; }
    h3 { font-size: 15px; }
  `,
})
export class PredictionResultComponent {
  readonly id = input.required({ transform: numberAttribute });
  private readonly api = inject(ApiService);
  private readonly notifications = inject(NotificationService);
  protected readonly groups = ROLE_GROUPS;
  protected readonly detail = rxResource({ params: () => this.id(), stream: ({ params }) => this.api.prediction(params) });
  protected readonly features = computed(() => {
    const raw = this.detail.value()?.inputFeaturesJson;
    try { return raw ? JSON.parse(raw) : null; } catch { return raw; }
  });
  protected useful: boolean | null = null;
  protected comment = '';
  protected readonly sending = signal(false);

  protected sendFeedback(): void {
    this.sending.set(true);
    this.api.addPredictionFeedback(this.id(), this.useful, this.comment.trim() || null).subscribe({
      next: () => {
        this.sending.set(false);
        this.useful = null;
        this.comment = '';
        this.notifications.success('Thank you - feedback recorded.');
        this.detail.reload();
      },
      error: (err) => { this.sending.set(false); this.notifications.apiError(err); },
    });
  }
}
