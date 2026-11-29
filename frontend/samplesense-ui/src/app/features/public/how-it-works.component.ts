import { Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { PubCtaComponent } from './pub-cta.component';

@Component({
  selector: 'app-how-it-works',
  imports: [MatIconModule, PubCtaComponent],
  template: `
    <section class="hero-backdrop">
      <div class="container page-hero">
        <p class="eyebrow"><mat-icon>route</mat-icon> How it works</p>
        <h1 class="display">Follow a specimen through SampleSense</h1>
        <p class="lead">
          From the moment it is drawn to the final report, each specimen gathers up to three separate statuses. Here is
          what happens at every step.
        </p>
      </div>
    </section>

    <!-- ============================================================ journey -->
    <section class="section journey-section">
      <div class="container">
        <ol class="journey">
          @for (step of steps; track step.title; let i = $index; let even = $even) {
            <li class="stage" [class.flip]="!even">
              <div class="stage-copy">
                <span class="when">{{ step.when }}</span>
                <h2 class="h3 stage-title">{{ step.title }}</h2>
                <p class="body">{{ step.text }}</p>
              </div>
              <div class="node" aria-hidden="true"><span>{{ i + 1 }}</span></div>
              <div class="card stage-card">
                <div class="stage-card-head">
                  <span class="icon-tile" [class]="'icon-tile ' + step.tone"><mat-icon>{{ step.icon }}</mat-icon></span>
                  @if (step.status) { <span class="badge" [class]="'badge ' + step.badge">{{ step.status }}</span> }
                </div>
                <ul class="facts">
                  @for (fact of step.facts; track fact) { <li><mat-icon>check</mat-icon>{{ fact }}</li> }
                </ul>
              </div>
            </li>
          }
        </ol>
      </div>
    </section>

    <!-- ============================================================ inside the model -->
    <section class="section section-soft">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow"><mat-icon>psychology</mat-icon> Inside the risk estimate</p>
          <h2 class="h2">Only what is known at collection time</h2>
          <p class="lead">The model never sees the measured result it is trying to anticipate, or anything that identifies a person.</p>
        </div>
        <div class="grid grid-2">
          <div class="card list-card used">
            <h3 class="h3"><mat-icon>check_circle</mat-icon> Used by the model</h3>
            <ul>
              <li>Specimen type and the tests ordered, including how sensitive each test is to hemolysis</li>
              <li>Encounter type, nursing unit and medical service</li>
              <li>Time of collection</li>
              <li>Patient age band and sex</li>
              <li>The collector's past exceedance rate, from earlier days only</li>
            </ul>
          </div>
          <div class="card list-card unused">
            <h3 class="h3"><mat-icon>block</mat-icon> Never used</h3>
            <ul>
              <li>The hemolysis index, or any other result measured after collection</li>
              <li>Names, identifiers or contact details</li>
              <li>Race or ethnicity</li>
              <li>Draw site (missing for almost every specimen)</li>
            </ul>
          </div>
        </div>

        <div class="card levels-card">
          <div class="levels-copy">
            <h3 class="h3">What the risk levels meant on unseen data</h3>
            <p class="body">
              Test set: the last five days of the dataset (6,872 specimens), evaluated once after the model was chosen.
              A High rating means extra care is worthwhile. It does not mean the specimen will be rejected.
            </p>
          </div>
          <div class="levels" role="table" aria-label="Share of specimens above a threshold, by risk level">
            <div class="lv-head" role="row">
              <span role="columnheader">Level</span><span role="columnheader">Above a threshold</span>
              <span role="columnheader" class="num-col">Rate</span><span role="columnheader" class="num-col">Share of specimens</span>
            </div>
            @for (level of levels; track level.name) {
              <div class="lv" role="row">
                <span role="cell"><span class="badge" [class]="'badge badge-' + level.tone">{{ level.name }}</span></span>
                <span role="cell" class="track"><span class="fill" [class]="'fill ' + level.tone" [style.width.%]="level.rate / 12 * 100"></span></span>
                <b role="cell" class="num-col">{{ level.rate }}%</b>
                <span role="cell" class="num-col muted">{{ level.share }}%</span>
              </div>
            }
          </div>
        </div>
      </div>
    </section>

    <!-- ============================================================ architecture -->
    <section class="section">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow"><mat-icon>hub</mat-icon> Behind the scenes</p>
          <h2 class="h2">How the parts connect</h2>
          <p class="lead">Your browser only ever talks to the gateway. Everything else runs on a private network.</p>
        </div>

        <div class="arch" role="img"
             aria-label="Browser connects to the gateway, which connects to the SampleSense API inside a private network. The API connects to the prediction service and the database.">
          <div class="arch-node public">
            <span class="icon-tile navy"><mat-icon>web</mat-icon></span>
            <b>Web app</b><small>Your browser</small>
          </div>
          <div class="link"><span>HTTPS</span></div>
          <div class="arch-node gateway">
            <span class="icon-tile"><mat-icon>shield</mat-icon></span>
            <b>Gateway</b><small>Checks sign-in, limits traffic, adds security headers</small>
          </div>
          <div class="link"><span>Private</span></div>
          <div class="private">
            <span class="private-label"><mat-icon>lock</mat-icon> Private network</span>
            <div class="arch-node">
              <span class="icon-tile green"><mat-icon>dns</mat-icon></span>
              <b>SampleSense API</b><small>Rules, roles and audit trail</small>
            </div>
            <div class="private-row">
              <div class="arch-node">
                <span class="icon-tile violet"><mat-icon>psychology</mat-icon></span>
                <b>Prediction service</b><small>Risk model</small>
              </div>
              <div class="arch-node">
                <span class="icon-tile crimson"><mat-icon>storage</mat-icon></span>
                <b>Database</b><small>Specimens, results, history</small>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <app-pub-cta title="Put SampleSense to work in your laboratory" />
  `,
  styles: `
    .journey-section { padding-top: 72px; }
    .journey { list-style: none; margin: 0; padding: 0; position: relative; }
    .journey::before { content: ''; position: absolute; top: 24px; bottom: 24px; left: 50%; width: 2px; transform: translateX(-1px);
      background: linear-gradient(180deg, var(--blue-2), var(--violet) 50%, var(--line)); }
    .stage { display: grid; grid-template-columns: 1fr 64px 1fr; gap: 32px; align-items: center; padding: 28px 0; }
    .stage-copy { text-align: right; }
    .stage.flip .stage-copy { order: 3; text-align: left; }
    .stage.flip .node { order: 2; }
    .stage.flip .stage-card { order: 1; }
    .when { display: inline-block; font-size: 12px; font-weight: 700; letter-spacing: 0.08em; text-transform: uppercase; color: var(--blue); margin-bottom: 8px; }
    .stage-title { font-size: 24px; letter-spacing: -0.02em; }
    .stage-copy .body { max-width: 440px; margin-left: auto; }
    .stage.flip .stage-copy .body { margin-left: 0; }
    .node { display: grid; place-items: center; position: relative; z-index: 1; }
    .node span { width: 48px; height: 48px; border-radius: 50%; display: grid; place-items: center; font-weight: 800; font-size: 17px;
      color: var(--blue); background: #fff; border: 2px solid var(--blue-2); box-shadow: 0 0 0 6px #fff, var(--shadow-md); }
    .stage-card { padding: 24px; }
    .stage-card-head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 14px; }
    .stage-card-head .icon-tile { margin: 0; }
    .facts { list-style: none; margin: 0; padding: 0; display: grid; gap: 10px; }
    .facts li { display: flex; gap: 10px; font-size: 14.5px; line-height: 1.5; color: var(--ink-2); }
    .facts .mat-icon { flex: none; font-size: 18px; width: 18px; height: 18px; color: var(--green); margin-top: 2px; }

    .list-card h3 { display: flex; align-items: center; gap: 10px; margin-bottom: 16px; }
    .used h3 .mat-icon { color: var(--green); }
    .unused h3 .mat-icon { color: var(--crimson); }
    .list-card ul { margin: 0; padding-left: 20px; display: grid; gap: 10px; color: var(--ink-2); line-height: 1.55; font-size: 15px; }
    .used { border-top: 4px solid var(--green); }
    .unused { border-top: 4px solid var(--crimson); }

    .levels-card { margin-top: 20px; display: grid; grid-template-columns: 0.9fr 1.4fr; gap: 40px; align-items: center; padding: 32px; }
    .levels { display: grid; gap: 4px; }
    .lv-head, .lv { display: grid; grid-template-columns: 96px 1fr 64px 120px; gap: 14px; align-items: center; }
    .lv-head { font-size: 12px; font-weight: 600; color: var(--muted); padding-bottom: 6px; border-bottom: 1px solid var(--line); }
    .lv { padding: 10px 0; }
    .num-col { text-align: right; font-variant-numeric: tabular-nums; }
    .muted { color: var(--muted); font-size: 14px; }
    .track { display: block; height: 12px; border-radius: 6px; background: var(--soft-2); overflow: hidden; }
    .fill { display: block; height: 100%; border-radius: 6px; }
    .fill.low { background: linear-gradient(90deg, #7cc49b, var(--green)); }
    .fill.medium { background: linear-gradient(90deg, #f1c46b, #c98a1e); }
    .fill.high { background: linear-gradient(90deg, #ea8a91, var(--crimson)); }

    .arch { display: grid; grid-template-columns: 1fr 72px 1.1fr 72px 2fr; align-items: center; }
    .arch-node { display: flex; flex-direction: column; align-items: center; text-align: center; gap: 4px; padding: 22px 16px;
      background: #fff; border: 1px solid var(--line); border-radius: 18px; box-shadow: var(--shadow-sm); }
    .arch-node .icon-tile { margin-bottom: 8px; }
    .arch-node small { color: var(--muted); font-size: 12.5px; line-height: 1.45; }
    .arch-node.gateway { border-color: var(--blue-2); box-shadow: 0 0 0 4px var(--sky), var(--shadow-md); }
    .link { position: relative; height: 2px; background: repeating-linear-gradient(90deg, var(--blue-2) 0 8px, transparent 8px 14px); }
    .link span { position: absolute; left: 50%; top: -24px; transform: translateX(-50%); font-size: 11px; font-weight: 600;
      color: var(--muted); white-space: nowrap; }
    .private { position: relative; display: grid; gap: 16px; padding: 36px 20px 20px; border-radius: 22px;
      border: 2px dashed var(--line-strong); background: var(--soft); }
    .private-label { position: absolute; top: -13px; left: 20px; display: inline-flex; align-items: center; gap: 6px; padding: 3px 10px;
      border-radius: 999px; background: #fff; border: 1px solid var(--line-strong); font-size: 12px; font-weight: 600; color: var(--ink-2); }
    .private-label .mat-icon { font-size: 14px; width: 14px; height: 14px; }
    .private-row { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }

    @media (max-width: 960px) {
      .journey::before { left: 24px; }
      .stage, .stage.flip { grid-template-columns: 48px 1fr; gap: 12px 20px; align-items: start; }
      .stage .node, .stage.flip .node { order: 0; grid-row: span 2; }
      .stage .stage-copy, .stage.flip .stage-copy { order: 1; text-align: left; }
      .stage .stage-card, .stage.flip .stage-card { order: 2; }
      .stage-copy .body { margin-left: 0; }
      .levels-card { grid-template-columns: 1fr; gap: 24px; }
      .arch { grid-template-columns: 1fr; gap: 0; }
      .link { width: 2px; height: 48px; margin: 0 auto; background: repeating-linear-gradient(180deg, var(--blue-2) 0 8px, transparent 8px 14px); }
      .link span { left: 14px; top: 50%; transform: translateY(-50%); }
    }
    @media (max-width: 560px) {
      .lv-head, .lv { grid-template-columns: 84px 1fr 56px; }
      .lv-head span:last-child, .lv span:last-child { display: none; }
      .private-row { grid-template-columns: 1fr; }
    }
  `,
})
export class HowItWorksComponent {
  protected readonly steps = [
    {
      when: 'At collection', title: 'Register the specimen', icon: 'assignment_add', tone: 'navy', status: '', badge: '',
      text: 'A lab technician records the specimen and the tests ordered. Patients are identified only by a pseudonymous code.',
      facts: ['Specimen type, unit, encounter type and service', 'Collector and collection time', 'One or more test orders'],
    },
    {
      when: 'Before measurement', title: 'Request a risk estimate', icon: 'insights', tone: 'violet',
      status: 'ML risk estimate', badge: 'badge-ml',
      text: 'Only collection-time information is sent to the prediction service. The answer is stored with the model version that produced it.',
      facts: ['Low, Medium or High risk', 'Probability shown when the model is calibrated', 'Recorded as unavailable if the service is down, never guessed'],
    },
    {
      when: 'After analysis', title: 'Record the hemolysis index', icon: 'speed', tone: 'green',
      status: 'Hemolysis-based status', badge: 'badge-rule',
      text: 'The measured HI is entered for each test and compared with the threshold that applied on the collection date.',
      facts: ['Above or below threshold, per test', 'Specimen is flagged if any test is above', 'Results are never silently overwritten'],
    },
    {
      when: 'Laboratory decision', title: 'Record the verified outcome', icon: 'fact_check', tone: 'navy',
      status: 'Verified outcome', badge: 'badge-verified',
      text: 'A lab manager records what was actually decided, with a reason. This is the only status that reflects a human decision.',
      facts: ['Accepted, rejected, pending or not applicable', 'Never filled in from a prediction', 'Who and when are recorded'],
    },
    {
      when: 'Continuously', title: 'Review, learn and improve', icon: 'query_stats', tone: 'crimson', status: '', badge: '',
      text: 'Dashboards and reports show where exceedances cluster and what redraws cost, so teams can target training and process changes.',
      facts: ['Reports by unit, service and test', 'Staff feedback on predictions', 'Complete audit trail'],
    },
  ];

  protected readonly levels = [
    { name: 'Low', rate: 1.3, share: 80.6, tone: 'low' },
    { name: 'Medium', rate: 5.4, share: 16.3, tone: 'medium' },
    { name: 'High', rate: 11.6, share: 3.1, tone: 'high' },
  ];
}
