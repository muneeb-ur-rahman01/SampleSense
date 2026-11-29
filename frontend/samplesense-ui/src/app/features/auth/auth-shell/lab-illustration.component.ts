import { Component } from '@angular/core';

/**
 * Inline SVG illustration (no external images, so the Content-Security-Policy stays strict): a rack of centrifuged
 * blood-collection tubes. Three show normal straw-coloured plasma; one shows the pink-red plasma typical of a
 * hemolysed sample, with a hemolysis index reading above its threshold.
 */
@Component({
  selector: 'app-lab-illustration',
  template: `
    <svg viewBox="0 0 440 340" role="img" aria-labelledby="lab-ill-title">
      <title id="lab-ill-title">Blood sample tubes in a rack; one sample is hemolysed and its hemolysis index is above the threshold.</title>
      <defs>
        <linearGradient id="ill-cells" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stop-color="#b3202f" /><stop offset="1" stop-color="#6e0f1a" />
        </linearGradient>
        <linearGradient id="ill-plasma" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stop-color="#f7dd96" /><stop offset="1" stop-color="#eec46a" />
        </linearGradient>
        <linearGradient id="ill-hemolysed" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stop-color="#f08a93" /><stop offset="1" stop-color="#d64555" />
        </linearGradient>
        <linearGradient id="ill-glass" x1="0" y1="0" x2="1" y2="0">
          <stop offset="0" stop-color="#ffffff" stop-opacity="0.55" />
          <stop offset="0.35" stop-color="#ffffff" stop-opacity="0.12" />
          <stop offset="1" stop-color="#ffffff" stop-opacity="0.3" />
        </linearGradient>
        <linearGradient id="ill-rack" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stop-color="#f4f7fc" /><stop offset="1" stop-color="#c6d2e6" />
        </linearGradient>
        <radialGradient id="ill-glow" cx="0.5" cy="0.5" r="0.5">
          <stop offset="0" stop-color="#ff6b78" stop-opacity="0.55" /><stop offset="1" stop-color="#ff6b78" stop-opacity="0" />
        </radialGradient>
      </defs>

      <!-- ECG trace -->
      <polyline class="ecg" points="8,52 70,52 84,52 94,30 106,78 118,18 130,62 140,52 220,52 232,52 240,40 248,58 256,52 330,52"
                fill="none" stroke="#8fb3ff" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" opacity="0.55" />

      <!-- Floor shadow -->
      <ellipse cx="200" cy="300" rx="172" ry="15" fill="#000" opacity="0.22" />

      <!-- Glow behind the hemolysed tube -->
      <circle cx="275" cy="175" r="78" fill="url(#ill-glow)" />

      <!-- Tubes: cap colour, plasma gradient -->
      @for (tube of tubes; track tube.x) {
        <g [attr.transform]="'translate(' + tube.x + ',0)'">
          <!-- glass body -->
          <path d="M0,96 v150 a19,19 0 0 0 38,0 v-150 z" fill="#ffffff" opacity="0.14" />
          <!-- plasma / serum layer -->
          <path d="M3,140 h32 v52 h-32 z" [attr.fill]="tube.hemolysed ? 'url(#ill-hemolysed)' : 'url(#ill-plasma)'" />
          <!-- gel separator -->
          <rect x="3" y="192" width="32" height="7" fill="#e9edf3" opacity="0.9" />
          <!-- red cells -->
          <path d="M3,199 h32 v47 a16,16 0 0 1 -32,0 z" fill="url(#ill-cells)" />
          <!-- label with barcode -->
          <rect x="5" y="104" width="28" height="30" rx="3" fill="#ffffff" opacity="0.92" />
          <g fill="#1d2a3f" opacity="0.75">
            <rect x="9" y="109" width="1.6" height="16" /><rect x="12" y="109" width="0.8" height="16" />
            <rect x="14.5" y="109" width="2" height="16" /><rect x="18" y="109" width="0.8" height="16" />
            <rect x="20.5" y="109" width="1.4" height="16" /><rect x="23.5" y="109" width="2.2" height="16" />
            <rect x="27" y="109" width="0.8" height="16" />
          </g>
          <rect x="9" y="128" width="16" height="2" rx="1" fill="#1d2a3f" opacity="0.4" />
          <!-- glass highlight -->
          <path d="M0,96 v150 a19,19 0 0 0 38,0 v-150 z" fill="url(#ill-glass)" />
          <rect x="6" y="140" width="3" height="100" rx="1.5" fill="#ffffff" opacity="0.35" />
          <!-- cap -->
          <rect x="-4" y="66" width="46" height="34" rx="7" [attr.fill]="tube.cap" />
          <rect x="-4" y="66" width="46" height="10" rx="5" fill="#ffffff" opacity="0.22" />
          <rect x="-1" y="94" width="40" height="6" rx="2" fill="#000000" opacity="0.15" />
        </g>
      }

      <!-- Rack (drawn in front of the tubes) -->
      <rect x="48" y="214" width="286" height="20" rx="6" fill="url(#ill-rack)" />
      <rect x="48" y="214" width="286" height="4" rx="2" fill="#ffffff" opacity="0.8" />
      <rect x="40" y="276" width="302" height="16" rx="6" fill="url(#ill-rack)" />
      <rect x="58" y="230" width="10" height="50" fill="#b7c4da" />
      <rect x="314" y="230" width="10" height="50" fill="#b7c4da" />

      <!-- Callout: hemolysis index reading -->
      <path d="M298,158 C320,150 330,132 344,126" fill="none" stroke="#ffffff" stroke-opacity="0.6" stroke-width="1.6" stroke-dasharray="4 4" />
      <circle cx="296" cy="160" r="4" fill="#ffffff" />
      <g transform="translate(330,82)">
        <rect width="104" height="74" rx="14" fill="#ffffff" />
        <text x="14" y="24" font-size="11" font-weight="600" fill="#5b6b82">Hemolysis index</text>
        <text x="14" y="50" font-size="22" font-weight="800" fill="#0b1b33">312</text>
        <rect x="58" y="36" width="36" height="18" rx="9" fill="#fdebec" />
        <text x="76" y="49" font-size="10" font-weight="700" fill="#c8414b" text-anchor="middle">High</text>
        <rect x="14" y="60" width="76" height="5" rx="2.5" fill="#eef2f8" />
        <rect x="14" y="60" width="62" height="5" rx="2.5" fill="#c8414b" />
      </g>

      <!-- Blood drop badge -->
      <g transform="translate(26,150)">
        <circle cx="22" cy="22" r="22" fill="#ffffff" opacity="0.1" />
        <path d="M22,8 C22,8 11,21 11,28 a11,11 0 0 0 22,0 C33,21 22,8 22,8 z" fill="#e0636c" />
        <path d="M17,28 a5,5 0 0 0 5,5" fill="none" stroke="#ffffff" stroke-width="2" stroke-linecap="round" opacity="0.8" />
      </g>
    </svg>
  `,
  styles: `
    :host { display: block; }
    svg { width: 100%; height: auto; display: block; font-family: Inter, Roboto, sans-serif; overflow: visible; }
    @media (prefers-reduced-motion: no-preference) {
      .ecg { stroke-dasharray: 520; stroke-dashoffset: 520; animation: trace 3.2s ease-out 0.3s forwards; }
    }
    @keyframes trace { to { stroke-dashoffset: 0; } }
  `,
})
export class LabIllustrationComponent {
  // Cap colours follow common collection-tube conventions (lavender, gold, light green, red).
  protected readonly tubes = [
    { x: 80, cap: '#9f86f5', hemolysed: false },
    { x: 140, cap: '#f2b84b', hemolysed: false },
    { x: 200, cap: '#45c98e', hemolysed: false },
    { x: 256, cap: '#e65561', hemolysed: true },
  ];
}
