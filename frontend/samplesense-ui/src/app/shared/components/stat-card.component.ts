import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-stat-card',
  imports: [MatIconModule],
  template: `
    <div class="card" [class.accent]="accent()">
      <div class="top">
        <span class="label">{{ label() }}</span>
        @if (icon()) { <mat-icon>{{ icon() }}</mat-icon> }
      </div>
      <div class="value">{{ value() }}</div>
      @if (hint()) { <div class="hint">{{ hint() }}</div> }
    </div>
  `,
  styles: `
    .card { background: var(--mat-sys-surface-container-lowest); border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px; padding: 16px; height: 100%; box-sizing: border-box; }
    .card.accent { border-left: 4px solid var(--mat-sys-primary); }
    .top { display: flex; justify-content: space-between; align-items: center; color: var(--mat-sys-on-surface-variant); }
    .label { font-size: 13px; }
    .value { font-size: 28px; font-weight: 500; margin-top: 8px; }
    .hint { font-size: 12px; color: var(--mat-sys-on-surface-variant); margin-top: 4px; }
  `,
})
export class StatCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly hint = input<string>();
  readonly icon = input<string>();
  readonly accent = input(false);
}
