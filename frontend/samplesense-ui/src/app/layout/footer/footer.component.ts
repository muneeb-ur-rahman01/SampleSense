import { Component } from '@angular/core';

@Component({
  selector: 'app-footer',
  template: `
    <footer>
      SampleSense · Hemolysis statuses are rule-derived (HI ≥ threshold) unless marked as verified.
      ML predictions support, and never replace, laboratory judgement.
    </footer>
  `,
  styles: `
    footer { padding: 16px 24px; font-size: 12px; color: var(--mat-sys-on-surface-variant);
      border-top: 1px solid var(--mat-sys-outline-variant); }
  `,
})
export class FooterComponent {}
