import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { LabIllustrationComponent } from './lab-illustration.component';

/**
 * Split-screen layout for the sign-in, account request and password help pages: a branded panel with a medical
 * illustration on the left, and the page's form (projected content) on the right.
 */
@Component({
  selector: 'app-auth-shell',
  imports: [RouterLink, MatIconModule, LabIllustrationComponent],
  host: { class: 'pub' },
  template: `
    <div class="shell">
      <aside class="brand-panel" aria-label="About SampleSense">
        <a routerLink="/" class="brand" aria-label="SampleSense home">
          <span class="mark"><mat-icon>water_drop</mat-icon></span><span class="word">SampleSense</span>
        </a>

        <div class="brand-main">
          <h2>{{ tagline() }}</h2>
          <p>{{ subline() }}</p>
          <app-lab-illustration class="illustration" />
        </div>

        <ul class="points">
          <li><span class="pt-icon"><mat-icon>bloodtype</mat-icon></span><div><b>Collection-time risk</b><small>Low, Medium or High before measurement</small></div></li>
          <li><span class="pt-icon"><mat-icon>biotech</mat-icon></span><div><b>Hemolysis tracking</b><small>Every result checked against its threshold</small></div></li>
          <li><span class="pt-icon"><mat-icon>health_and_safety</mat-icon></span><div><b>Secure and audited</b><small>Approved staff only, every change recorded</small></div></li>
        </ul>

        <p class="fine">Decision support for laboratory staff. Not a medical device.</p>
      </aside>

      <main class="form-panel">
        <div class="form-top">
          <a routerLink="/" class="back"><mat-icon>arrow_back</mat-icon> Back to home</a>
          <a routerLink="/" class="brand compact" aria-label="SampleSense home">
            <span class="mark"><mat-icon>water_drop</mat-icon></span><span class="word">SampleSense</span>
          </a>
        </div>
        <div class="form-wrap">
          <ng-content />
        </div>
        <p class="form-foot">
          <mat-icon>lock</mat-icon> Protected connection · Access limited to approved laboratory staff
        </p>
      </main>
    </div>
  `,
  styles: `
    :host { display: block; min-height: 100vh; background: #fff; }
    .shell { display: grid; grid-template-columns: minmax(420px, 1fr) minmax(0, 1.05fr); min-height: 100vh; }

    /* ---------------------------------------------------------------- brand panel */
    .brand-panel { position: relative; overflow: hidden; isolation: isolate; color: #fff; padding: 40px 48px;
      display: flex; flex-direction: column; gap: 28px;
      background:
        radial-gradient(520px 320px at 90% 8%, rgba(109, 69, 209, 0.45), transparent 65%),
        radial-gradient(520px 360px at 0% 100%, rgba(61, 123, 240, 0.40), transparent 65%),
        linear-gradient(160deg, #0a2240 0%, #0c2a4f 55%, #0a1f3a 100%); }
    .brand-panel::before { content: ''; position: absolute; inset: 0; z-index: -1;
      background-image: linear-gradient(to right, rgba(255,255,255,0.05) 1px, transparent 1px),
                        linear-gradient(to bottom, rgba(255,255,255,0.05) 1px, transparent 1px);
      background-size: 44px 44px;
      -webkit-mask-image: radial-gradient(ellipse 80% 60% at 60% 40%, #000 20%, transparent 75%);
      mask-image: radial-gradient(ellipse 80% 60% at 60% 40%, #000 20%, transparent 75%); }

    .brand { display: inline-flex; align-items: center; gap: 10px; text-decoration: none; color: #fff; width: fit-content; }
    .mark { display: grid; place-items: center; width: 36px; height: 36px; border-radius: 11px; color: #fff;
      background: linear-gradient(145deg, #e0636c, #b3333d); box-shadow: 0 6px 16px -6px rgba(200, 65, 75, 0.9); }
    .mark .mat-icon { font-size: 21px; width: 21px; height: 21px; }
    .word { font-weight: 750; font-size: 19px; letter-spacing: -0.02em; }

    .brand-main { flex: 1; display: flex; flex-direction: column; justify-content: center; }
    .brand-main h2 { font-size: clamp(28px, 2.6vw, 38px); line-height: 1.12; letter-spacing: -0.03em; font-weight: 800; margin: 0 0 12px; max-width: 460px; }
    .brand-main p { color: #b6c3d8; font-size: 16px; line-height: 1.6; margin: 0; max-width: 440px; }
    .illustration { margin: 28px 0 0; max-width: 520px; }

    .points { list-style: none; margin: 0; padding: 0; display: grid; gap: 14px; }
    .points li { display: flex; gap: 14px; align-items: center; }
    .pt-icon { flex: none; display: grid; place-items: center; width: 40px; height: 40px; border-radius: 12px;
      background: rgba(255, 255, 255, 0.08); border: 1px solid rgba(255, 255, 255, 0.12); color: #ff9aa2; }
    .points b { display: block; font-size: 14.5px; font-weight: 650; }
    .points small { color: #9fb0c8; font-size: 13px; }
    .fine { margin: 0; color: #7f92ad; font-size: 12.5px; }

    /* ---------------------------------------------------------------- form panel */
    .form-panel { display: flex; flex-direction: column; padding: 32px 48px;
      background: radial-gradient(600px 300px at 100% 0%, rgba(61, 123, 240, 0.07), transparent 70%), #fff; }
    .form-top { display: flex; align-items: center; justify-content: space-between; }
    .back { display: inline-flex; align-items: center; gap: 6px; text-decoration: none; color: var(--muted); font-weight: 550; font-size: 14px;
      padding: 8px 12px 8px 8px; border-radius: 10px; transition: background 0.15s ease, color 0.15s ease; }
    .back:hover { background: var(--soft-2); color: var(--ink); }
    .back .mat-icon { font-size: 18px; width: 18px; height: 18px; }
    .brand.compact { display: none; color: var(--ink); }
    .form-wrap { flex: 1; display: flex; align-items: center; justify-content: center; padding: 32px 0; }
    .form-foot { display: flex; align-items: center; justify-content: center; gap: 6px; margin: 0; color: var(--muted); font-size: 12.5px; text-align: center; }
    .form-foot .mat-icon { font-size: 15px; width: 15px; height: 15px; color: var(--green); }

    @media (max-width: 980px) {
      .shell { grid-template-columns: 1fr; }
      .brand-panel { display: none; }
      .brand.compact { display: inline-flex; }
      .form-panel { padding: 20px; min-height: 100vh; box-sizing: border-box; }
    }
  `,
})
export class AuthShellComponent {
  readonly tagline = input('Better samples. Fewer redraws.');
  readonly subline = input('Track every specimen, see hemolysis results against each test’s threshold, and spot risk at the moment of collection.');
}
