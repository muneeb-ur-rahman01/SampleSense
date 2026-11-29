import { Component, computed, input } from '@angular/core';
import { MatTooltipModule } from '@angular/material/tooltip';
import { EnumLabelPipe } from '../pipes/enum-label.pipe';

export type StatusKind = 'hemolysis' | 'outcome' | 'prediction' | 'risk';

const TONES: Record<string, 'ok' | 'warn' | 'bad' | 'neutral' | 'info'> = {
  BelowThreshold: 'ok',
  ThresholdExceeded: 'bad',
  Accepted: 'ok',
  Rejected: 'bad',
  Pending: 'info',
  NotApplicable: 'neutral',
  Completed: 'ok',
  Failed: 'bad',
  ServiceUnavailable: 'warn',
  Low: 'ok',
  Medium: 'warn',
  High: 'bad',
};

const BASIS: Record<StatusKind, string> = {
  hemolysis: 'Rule-derived: hemolysis index ≥ the orderable threshold. This is NOT a laboratory rejection decision.',
  outcome: 'Verified laboratory outcome recorded by authorised staff.',
  prediction: 'Status of the ML prediction request.',
  risk: 'ML-predicted risk. A prediction is never a laboratory result.',
};

/**
 * Coloured status label. Each kind carries its own explanation so rule-derived statuses, verified outcomes
 * and ML predictions are never visually confused.
 */
@Component({
  selector: 'app-status-chip',
  imports: [MatTooltipModule, EnumLabelPipe],
  template: `
    <span class="chip" [class]="'chip tone-' + tone()" [matTooltip]="tooltip()">
      @if (kind() === 'hemolysis') { <span class="basis">Rule</span> }
      @if (kind() === 'risk') { <span class="basis">ML</span> }
      {{ value() | enumLabel: emptyLabel() }}
    </span>
  `,
  styles: `
    .chip { display: inline-flex; align-items: center; gap: 6px; padding: 2px 10px; border-radius: 12px;
      font-size: 12px; font-weight: 500; white-space: nowrap; line-height: 20px; }
    .basis { font-size: 10px; opacity: .75; text-transform: uppercase; letter-spacing: .04em; }
    .tone-ok { background: #e6f4ea; color: #1e6b34; }
    .tone-bad { background: #fde7e9; color: #a4262c; }
    .tone-warn { background: #fff4ce; color: #7a5a00; }
    .tone-info { background: #e5f1fb; color: #0b5394; }
    .tone-neutral { background: #eef0f2; color: #4a4f55; }
  `,
})
export class StatusChipComponent {
  readonly kind = input.required<StatusKind>();
  readonly value = input<string | null | undefined>(null);

  protected readonly tone = computed(() => TONES[this.value() ?? ''] ?? 'neutral');
  protected readonly emptyLabel = computed(() => (this.kind() === 'outcome' ? 'Not verified' : '—'));
  protected readonly tooltip = computed(() =>
    this.kind() === 'outcome' && !this.value() ? 'No verified laboratory outcome has been recorded.' : BASIS[this.kind()],
  );
}
