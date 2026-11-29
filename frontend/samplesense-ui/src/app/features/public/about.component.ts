import { Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { PubCtaComponent } from './pub-cta.component';

@Component({
  selector: 'app-about',
  imports: [MatIconModule, PubCtaComponent],
  template: `
    <section class="hero-backdrop">
      <div class="container page-hero">
        <p class="eyebrow"><mat-icon>favorite</mat-icon> About SampleSense</p>
        <h1 class="display">Why SampleSense exists</h1>
        <p class="lead">
          Fewer hemolysed samples means faster results, lower costs and fewer repeat needles for patients. We built
          SampleSense to help laboratory teams get there with clear data and honest tools.
        </p>
      </div>
    </section>

    <!-- ============================================================ the problem -->
    <section class="section">
      <div class="container story">
        <div>
          <p class="eyebrow">The problem</p>
          <h2 class="h2">A common, costly and often avoidable problem</h2>
          <p class="body big">
            Hemolysis, the breakdown of red blood cells in a sample, is one of the most common reasons a laboratory
            result cannot be trusted. Many of the causes, such as difficult draws, transport and handling, are linked to
            how and where a sample is collected.
          </p>
          <p class="body big">
            SampleSense brings specimen data, hemolysis results and reporting together so teams can see where problems
            cluster, and offers an early risk estimate so extra care can be taken when it matters most.
          </p>
        </div>
        <div class="impact">
          @for (item of impact; track item.title) {
            <div class="card impact-card">
              <span class="icon-tile" [class]="'icon-tile ' + item.tone"><mat-icon>{{ item.icon }}</mat-icon></span>
              <div><h3 class="h3">{{ item.title }}</h3><p class="body">{{ item.text }}</p></div>
            </div>
          }
        </div>
      </div>
    </section>

    <!-- ============================================================ principles -->
    <section class="section section-soft">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow">Our principles</p>
          <h2 class="h2">What we will not compromise on</h2>
        </div>
        <div class="principles">
          @for (p of principles; track p.title; let i = $index) {
            <article class="card card-hover principle">
              <span class="p-num">0{{ i + 1 }}</span>
              <mat-icon class="p-icon">{{ p.icon }}</mat-icon>
              <h3 class="h3">{{ p.title }}</h3>
              <p class="body">{{ p.text }}</p>
            </article>
          }
        </div>
      </div>
    </section>

    <!-- ============================================================ data -->
    <section class="section">
      <div class="container story">
        <div>
          <p class="eyebrow"><mat-icon>dataset</mat-icon> The data</p>
          <h2 class="h2">Built on a public, de-identified dataset</h2>
          <p class="body big">
            The bundled data comes from a public hemolysis dataset published on Kaggle: one month of laboratory specimens
            (mostly blood) with their test orders, collection details and measured hemolysis index. Patients and
            collectors appear only as codes.
          </p>
          <p class="body big">
            The original files are kept unchanged. A documented cleaning step removes duplicates, flags conflicting
            records and produces the version SampleSense imports, so every number can be traced back to its source.
          </p>
        </div>
        <dl class="facts">
          @for (fact of dataFacts; track fact.label) {
            <div class="card fact"><dt>{{ fact.label }}</dt><dd>{{ fact.value }}</dd></div>
          }
        </dl>
      </div>
    </section>

    <!-- ============================================================ model -->
    <section id="model" class="section section-dark model">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow"><mat-icon>model_training</mat-icon> The model</p>
          <h2 class="h2">Modest, measured and openly reported</h2>
          <p class="lead">
            Several models were compared on held-out days. A calibrated random forest was chosen on validation data, then
            tested once on the final five days, which it had never seen.
          </p>
        </div>
        <div class="metrics">
          @for (m of metrics; track m.label) {
            <div class="metric">
              <span class="mv">{{ m.value }}</span>
              <span class="ml">{{ m.label }}</span>
              <span class="mr">{{ m.ref }}</span>
            </div>
          }
        </div>
        <div class="limits">
          <div class="limits-head">
            <mat-icon>warning_amber</mat-icon>
            <h3 class="h3">Limitations you should know about</h3>
          </div>
          <ul>
            @for (limit of limitations; track limit) { <li>{{ limit }}</li> }
          </ul>
        </div>
      </div>
    </section>

    <!-- ============================================================ technology -->
    <section class="section">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow">Technology</p>
          <h2 class="h2">Built with dependable, open tools</h2>
        </div>
        <div class="grid grid-4">
          @for (t of stack; track t.name) {
            <div class="card tech">
              <span class="icon-tile" [class]="'icon-tile ' + t.tone"><mat-icon>{{ t.icon }}</mat-icon></span>
              <h3 class="h3">{{ t.name }}</h3>
              <p class="body">{{ t.role }}</p>
            </div>
          }
        </div>
      </div>
    </section>

    <app-pub-cta title="Help your team reduce avoidable redraws" />
  `,
  styles: `
    .story { display: grid; grid-template-columns: 1.1fr 1fr; gap: 64px; align-items: center; }
    .big { font-size: 17px; line-height: 1.75; margin-bottom: 16px; }
    .impact { display: grid; gap: 16px; }
    .impact-card { display: flex; gap: 18px; align-items: flex-start; padding: 22px 24px; }
    .impact-card .icon-tile { margin: 0; flex: none; }
    .impact-card .h3 { font-size: 17px; margin-bottom: 4px; }
    .impact-card .body { font-size: 14.5px; }

    .principles { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 16px; }
    .principle { padding: 26px 22px; }
    .p-num { position: absolute; top: 18px; right: 20px; font-weight: 800; color: var(--soft-2); font-size: 22px; }
    .p-icon { color: var(--blue); margin-bottom: 14px; }
    .principle .h3 { font-size: 16.5px; }
    .principle .body { font-size: 14px; }

    .facts { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; margin: 0; }
    .fact { padding: 24px; }
    .fact dt { font-size: 13.5px; color: var(--muted); }
    .fact dd { margin: 6px 0 0; font-size: 34px; font-weight: 800; letter-spacing: -0.03em; font-variant-numeric: tabular-nums; }

    .model { background: radial-gradient(700px 300px at 50% 0%, rgba(109, 69, 209, 0.28), transparent 70%), var(--navy); }
    .metrics { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 16px; }
    .metric { display: flex; flex-direction: column; gap: 4px; padding: 24px; border-radius: 18px;
      background: rgba(255, 255, 255, 0.05); border: 1px solid rgba(255, 255, 255, 0.1); }
    .mv { font-size: 38px; font-weight: 800; letter-spacing: -0.03em; font-variant-numeric: tabular-nums;
      background: linear-gradient(100deg, #9cc0ff, #c6b2ff); -webkit-background-clip: text; background-clip: text; color: transparent; }
    .ml { font-weight: 650; color: #fff; }
    .mr { font-size: 13.5px; line-height: 1.5; color: #9fb0c8; }
    .limits { margin-top: 24px; padding: 28px 32px; border-radius: 18px; background: rgba(255, 200, 87, 0.08);
      border: 1px solid rgba(255, 200, 87, 0.28); }
    .limits-head { display: flex; align-items: center; gap: 10px; color: #ffd27a; }
    .limits-head .h3 { margin: 0; color: #fff; }
    .limits ul { margin: 14px 0 0; padding-left: 22px; display: grid; gap: 8px; color: #d4deec; line-height: 1.6; }

    .tech .h3 { font-size: 17px; margin-bottom: 4px; }

    @media (max-width: 1060px) {
      .principles { grid-template-columns: repeat(3, minmax(0, 1fr)); }
      .metrics { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (max-width: 900px) {
      .story { grid-template-columns: 1fr; gap: 40px; }
      .principles { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (max-width: 560px) {
      .principles, .metrics { grid-template-columns: 1fr; }
      .limits { padding: 22px; }
    }
  `,
})
export class AboutComponent {
  protected readonly impact = [
    { icon: 'schedule', tone: 'navy', title: 'Delayed results', text: 'A rejected sample has to be recollected and rerun, delaying care decisions.' },
    { icon: 'payments', tone: 'crimson', title: 'Avoidable cost', text: 'Every redraw uses staff time, supplies and analyser capacity.' },
    { icon: 'personal_injury', tone: 'violet', title: 'Another needle', text: 'Patients face another draw, which is especially hard for the very ill and the very young.' },
  ];

  protected readonly principles = [
    { icon: 'call_split', title: 'Keep statuses separate', text: 'Measured results, verified decisions and model estimates are never mixed.' },
    { icon: 'block', title: 'Never invent a result', text: 'If a prediction cannot be made, SampleSense says so instead of guessing.' },
    { icon: 'privacy_tip', title: 'Minimum necessary data', text: 'Patients are pseudonymous codes. Only what analysis needs is stored.' },
    { icon: 'fact_check', title: 'Report honestly', text: 'Performance and limitations are published as measured, including what did not work.' },
    { icon: 'history_edu', title: 'Everything traceable', text: 'Model versions, imports, predictions and every change are recorded.' },
  ];

  protected readonly dataFacts = [
    { label: 'Specimens', value: '42,951' },
    { label: 'Test orders', value: '94,011' },
    { label: 'Collection period', value: '1 month' },
    { label: 'Specimens above a threshold', value: '2.0%' },
  ];

  protected readonly metrics = [
    { value: '0.070', label: 'Precision–recall AUC', ref: 'vs 0.023 by chance and 0.047 using thresholds alone' },
    { value: '0.735', label: 'ROC AUC', ref: '0.5 would be no better than chance' },
    { value: '9×', label: 'High vs Low risk', ref: '11.6% vs 1.3% of specimens exceeded a threshold' },
    { value: '0.007', label: 'Calibration error', ref: 'Predicted probabilities closely match observed rates' },
  ];

  protected readonly limitations = [
    'The model finds a real but modest signal. Most specimens rated High risk are still fine.',
    'A yes/no "redraw needed" flag was tested and switched off because it was not accurate enough.',
    'The label is rule-based (HI at or above the threshold), not a verified laboratory rejection.',
    'The data covers one month from a single source, with no external validation yet.',
    'Predictions support, and never replace, the judgement of laboratory staff. SampleSense is not a medical device.',
  ];

  protected readonly stack = [
    { icon: 'web', tone: 'crimson', name: 'Angular', role: 'The web application you use in the browser.' },
    { icon: 'dns', tone: '', name: 'ASP.NET Core', role: 'The API, sign-in and the secure gateway.' },
    { icon: 'storage', tone: 'navy', name: 'SQL Server', role: 'Specimens, results and complete history.' },
    { icon: 'psychology', tone: 'violet', name: 'Python · scikit-learn', role: 'The risk model and prediction service.' },
  ];
}
