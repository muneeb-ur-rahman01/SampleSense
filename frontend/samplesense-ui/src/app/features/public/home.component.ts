import { Component, inject } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

/** Restrained, content-led home page: real interface, real figures, plain styling. */
@Component({
  selector: 'app-home',
  imports: [RouterLink, MatIconModule],
  template: `
    <!-- ============================================================ hero -->
    <section class="hero">
      <div class="container hero-grid">
        <div class="hero-copy">
          <p class="kicker">Specimen quality for clinical laboratories</p>
          <h1>Fewer hemolysed samples. Fewer avoidable redraws.</h1>
          <p class="intro">
            SampleSense brings specimen tracking, threshold-based hemolysis reporting and a collection-time risk
            estimate into one system, so laboratory teams can see where problems start and act on them.
          </p>
          <div class="actions">
            @if (auth.isAuthenticated()) {
              <a class="btn btn-primary" routerLink="/dashboard">Open SampleSense</a>
            } @else {
              <a class="btn btn-primary" routerLink="/register">Request access</a>
              <a class="btn btn-secondary" routerLink="/login">Sign in</a>
            }
          </div>
          <dl class="facts">
            <div><dt>Specimens analysed</dt><dd>42,951</dd></div>
            <div><dt>Test orders</dt><dd>94,011</dd></div>
            <div><dt>Above a redraw threshold</dt><dd>2.0%</dd></div>
          </dl>
        </div>

        <!-- Example worklist: shows the product itself rather than decoration. -->
        <figure class="worklist" aria-labelledby="worklist-caption">
          <div class="wl-head">
            <span class="wl-title">Specimen worklist</span>
            <span class="wl-meta">Emergency · today</span>
          </div>
          <table>
            <thead>
              <tr><th scope="col">Specimen</th><th scope="col">Tests</th><th scope="col">Risk at collection</th><th scope="col">HI result</th></tr>
            </thead>
            <tbody>
              @for (row of worklist; track row.code) {
                <tr>
                  <td class="mono">{{ row.code }}</td>
                  <td class="tests">{{ row.tests }}</td>
                  <td><span class="risk" [class]="'risk ' + row.risk.toLowerCase()">{{ row.risk }}</span></td>
                  <td [class.alert]="row.hi === 'Above threshold'">{{ row.hi }}</td>
                </tr>
              }
            </tbody>
          </table>
          <figcaption id="worklist-caption">Example data. Risk is estimated at collection; the HI result is added after measurement.</figcaption>
        </figure>
      </div>
    </section>

    <!-- ============================================================ three statuses -->
    <section class="band">
      <div class="container">
        <div class="head">
          <h2>Three statuses, kept separate</h2>
          <p>Each answers a different question. SampleSense shows them side by side and never derives one from another.</p>
        </div>
        <ol class="statuses">
          @for (s of statuses; track s.title; let i = $index) {
            <li>
              <span class="num">0{{ i + 1 }}</span>
              <h3>{{ s.title }}</h3>
              <p class="when">{{ s.when }}</p>
              <p>{{ s.text }}</p>
            </li>
          }
        </ol>
      </div>
    </section>

    <!-- ============================================================ capabilities -->
    <section class="section-plain">
      <div class="container">
        <div class="head">
          <h2>What the system covers</h2>
          <p>From registration at the bedside to monthly quality reporting.</p>
        </div>
        <div class="capabilities">
          @for (c of capabilities; track c.title) {
            <div class="capability">
              <mat-icon fontSet="material-icons-outlined">{{ c.icon }}</mat-icon>
              <div>
                <h3>{{ c.title }}</h3>
                <p>{{ c.text }}</p>
              </div>
            </div>
          }
        </div>
        <a class="more" routerLink="/features">View all features <mat-icon>arrow_forward</mat-icon></a>
      </div>
    </section>

    <!-- ============================================================ model performance -->
    <section class="band">
      <div class="container perf">
        <div class="perf-copy">
          <h2>Model performance on held-out data</h2>
          <p>
            The risk model was selected on validation data and evaluated once on the final five days of the dataset,
            which it had not seen. Higher risk levels identified specimens that exceeded a threshold far more often.
          </p>
          <p>
            Most High-risk specimens were still within limits, so the rating is used to prompt extra care at
            collection, never to accept or reject a sample.
          </p>
          <a class="more" routerLink="/about" fragment="model">Methodology and limitations <mat-icon>arrow_forward</mat-icon></a>
        </div>
        <div class="perf-data">
          <table class="data">
            <caption>Test set: 6,872 specimens</caption>
            <thead>
              <tr><th scope="col">Risk level</th><th scope="col" class="r">Share of specimens</th><th scope="col">Exceeded a threshold</th></tr>
            </thead>
            <tbody>
              @for (level of levels; track level.name) {
                <tr>
                  <th scope="row">{{ level.name }}</th>
                  <td class="r mono">{{ level.share }}%</td>
                  <td>
                    <div class="bar-cell">
                      <span class="bar"><span [class]="'fill ' + level.tone" [style.width.%]="level.rate / 12 * 100"></span></span>
                      <span class="mono">{{ level.rate }}%</span>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
          <dl class="metrics">
            <div><dt>PR-AUC</dt><dd>0.070 <small>vs 0.023 by chance</small></dd></div>
            <div><dt>ROC-AUC</dt><dd>0.735</dd></div>
            <div><dt>Calibration error</dt><dd>0.007</dd></div>
          </dl>
        </div>
      </div>
    </section>

    <!-- ============================================================ workflow -->
    <section class="section-plain">
      <div class="container">
        <div class="head">
          <h2>How it fits into the day</h2>
        </div>
        <ol class="workflow">
          @for (step of steps; track step.title; let i = $index) {
            <li>
              <span class="step-no">{{ i + 1 }}</span>
              <h3>{{ step.title }}</h3>
              <p>{{ step.text }}</p>
            </li>
          }
        </ol>
        <a class="more" routerLink="/how-it-works">Read the full walkthrough <mat-icon>arrow_forward</mat-icon></a>
      </div>
    </section>

    <!-- ============================================================ closing -->
    <section class="closing">
      <div class="container closing-inner">
        <div>
          <h2>Access for laboratory staff</h2>
          <p>Accounts are approved by your administrator, who assigns the role you need.</p>
        </div>
        <div class="actions">
          @if (auth.isAuthenticated()) {
            <a class="btn btn-light" routerLink="/dashboard">Open SampleSense</a>
          } @else {
            <a class="btn btn-light" routerLink="/register">Request access</a>
            <a class="btn btn-outline-light" routerLink="/login">Sign in</a>
          }
        </div>
      </div>
    </section>
  `,
  styles: `
    :host { display: block; }
    h1, h2, h3 { color: var(--ink); letter-spacing: -0.02em; }
    h2 { font-size: clamp(26px, 2.6vw, 32px); line-height: 1.2; font-weight: 700; margin: 0 0 12px; }
    h3 { font-size: 16.5px; font-weight: 650; margin: 0 0 6px; }
    p { color: var(--muted); line-height: 1.65; margin: 0; }
    .mono { font-variant-numeric: tabular-nums; }
    .head { max-width: 640px; margin-bottom: 48px; }
    .head p { font-size: 16.5px; }
    .band { background: #f7f8fa; border-top: 1px solid var(--line); border-bottom: 1px solid var(--line); padding: 88px 0; }
    .section-plain { padding: 88px 0; }
    .more { display: inline-flex; align-items: center; gap: 6px; margin-top: 36px; font-weight: 600; font-size: 15px;
      color: #1a4fb4; text-decoration: none; }
    .more:hover { text-decoration: underline; }
    .more .mat-icon { font-size: 18px; width: 18px; height: 18px; }

    /* hero */
    .hero { padding: 80px 0 88px; border-bottom: 1px solid var(--line); }
    .hero-grid { display: grid; grid-template-columns: 1fr 1.05fr; gap: 64px; align-items: center; }
    .kicker { font-size: 14px; font-weight: 600; color: #1a4fb4; margin-bottom: 16px; }
    h1 { font-size: clamp(34px, 4.2vw, 50px); line-height: 1.1; font-weight: 700; margin: 0 0 20px; }
    .intro { font-size: 18px; max-width: 560px; margin-bottom: 32px; }
    .actions { display: flex; flex-wrap: wrap; gap: 12px; }
    .facts { display: grid; grid-template-columns: repeat(3, auto); justify-content: start; gap: 0; margin: 48px 0 0; }
    .facts div { padding: 0 28px; border-left: 1px solid var(--line); }
    .facts div:first-child { padding-left: 0; border-left: none; }
    .facts dt { font-size: 13px; color: var(--muted); }
    .facts dd { margin: 4px 0 0; font-size: 26px; font-weight: 700; color: var(--ink); font-variant-numeric: tabular-nums; }

    .worklist { margin: 0; border: 1px solid var(--line-strong); border-radius: 12px; background: #fff;
      box-shadow: 0 1px 2px rgba(11, 27, 51, 0.05), 0 12px 32px -16px rgba(11, 27, 51, 0.18); overflow: hidden; }
    .wl-head { display: flex; justify-content: space-between; align-items: center; padding: 14px 18px; border-bottom: 1px solid var(--line); }
    .wl-title { font-weight: 650; font-size: 14.5px; }
    .wl-meta { font-size: 12.5px; color: var(--muted); }
    .worklist table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
    .worklist th { text-align: left; font-weight: 600; font-size: 12px; color: var(--muted); padding: 10px 18px;
      background: #f7f8fa; border-bottom: 1px solid var(--line); }
    .worklist td { padding: 13px 18px; border-bottom: 1px solid var(--line); color: var(--ink-2); }
    .worklist tr:last-child td { border-bottom: none; }
    .worklist .tests { color: var(--muted); }
    .worklist td.alert { color: #a3262f; font-weight: 600; }
    .risk { display: inline-block; min-width: 58px; padding: 2px 8px; border-radius: 4px; font-size: 12px; font-weight: 600; text-align: center; }
    .risk.low { background: #e8f3ec; color: #1d6b42; }
    .risk.medium { background: #fbf1dc; color: #8a5a0f; }
    .risk.high { background: #fbe7e8; color: #a3262f; }
    .worklist figcaption { padding: 12px 18px; border-top: 1px solid var(--line); font-size: 12.5px; color: var(--muted); background: #fcfcfd; }

    /* statuses */
    .statuses { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(3, 1fr); gap: 40px; }
    .statuses li { border-top: 2px solid var(--ink); padding-top: 20px; }
    .num { display: block; font-size: 13px; font-weight: 600; color: var(--muted); margin-bottom: 12px; font-variant-numeric: tabular-nums; }
    .when { font-size: 13px; font-weight: 600; color: #1a4fb4; margin-bottom: 10px; }

    /* capabilities */
    .capabilities { display: grid; grid-template-columns: repeat(3, 1fr); border-top: 1px solid var(--line); border-left: 1px solid var(--line); }
    .capability { display: flex; gap: 16px; padding: 28px; border-right: 1px solid var(--line); border-bottom: 1px solid var(--line); }
    .capability .mat-icon { flex: none; color: var(--ink-2); }
    .capability p { font-size: 14.5px; }

    /* performance */
    .perf { display: grid; grid-template-columns: 0.9fr 1.1fr; gap: 64px; align-items: start; }
    .perf-copy p { margin-bottom: 14px; font-size: 16px; }
    .data { width: 100%; border-collapse: collapse; background: #fff; border: 1px solid var(--line); border-radius: 10px; overflow: hidden; font-size: 14.5px; }
    .data caption { caption-side: top; text-align: left; font-size: 13px; color: var(--muted); padding-bottom: 10px; }
    .data th, .data td { padding: 14px 18px; border-bottom: 1px solid var(--line); text-align: left; }
    .data thead th { font-size: 12px; font-weight: 600; color: var(--muted); background: #fafbfc; }
    .data tbody th { font-weight: 600; color: var(--ink); }
    .data tbody tr:last-child th, .data tbody tr:last-child td { border-bottom: none; }
    .data .r { text-align: right; }
    .bar-cell { display: grid; grid-template-columns: 1fr 52px; gap: 12px; align-items: center; }
    .bar-cell .mono { text-align: right; font-weight: 600; color: var(--ink); }
    .bar { display: block; height: 8px; background: #eef1f5; border-radius: 4px; overflow: hidden; }
    .fill { display: block; height: 100%; background: #6b7a90; }
    .fill.high { background: #a3262f; }
    .metrics { display: grid; grid-template-columns: repeat(3, 1fr); gap: 0; margin: 20px 0 0; border: 1px solid var(--line); border-radius: 10px; background: #fff; }
    .metrics div { padding: 16px 18px; border-left: 1px solid var(--line); }
    .metrics div:first-child { border-left: none; }
    .metrics dt { font-size: 12.5px; color: var(--muted); }
    .metrics dd { margin: 4px 0 0; font-size: 20px; font-weight: 700; color: var(--ink); font-variant-numeric: tabular-nums; }
    .metrics small { display: block; font-size: 12px; font-weight: 400; color: var(--muted); }

    /* workflow */
    .workflow { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(4, 1fr); gap: 32px; position: relative; }
    .workflow::before { content: ''; position: absolute; top: 15px; left: 16px; right: 16px; height: 1px; background: var(--line-strong); }
    .workflow li { position: relative; }
    .step-no { display: grid; place-items: center; width: 32px; height: 32px; border-radius: 50%; background: #fff;
      border: 1px solid var(--ink); color: var(--ink); font-weight: 600; font-size: 14px; margin-bottom: 18px; position: relative; }
    .workflow p { font-size: 14.5px; }

    /* closing */
    .closing { background: var(--navy); padding: 56px 0; }
    .closing-inner { display: flex; flex-wrap: wrap; gap: 24px; align-items: center; justify-content: space-between; }
    .closing h2 { color: #fff; font-size: 24px; margin-bottom: 6px; }
    .closing p { color: #b6c3d8; }

    @media (max-width: 1000px) {
      .hero-grid, .perf { grid-template-columns: 1fr; gap: 48px; }
      .capabilities { grid-template-columns: repeat(2, 1fr); }
      .workflow { grid-template-columns: repeat(2, 1fr); }
      .workflow::before { display: none; }
    }
    @media (max-width: 640px) {
      .hero { padding: 56px 0 64px; }
      .band, .section-plain { padding: 64px 0; }
      .statuses, .capabilities, .workflow { grid-template-columns: 1fr; }
      .facts { grid-template-columns: 1fr 1fr; row-gap: 20px; }
      .facts div:nth-child(3) { padding-left: 0; border-left: none; }
      .worklist th:nth-child(2), .worklist td:nth-child(2) { display: none; }
      .metrics { grid-template-columns: 1fr; }
      .metrics div { border-left: none; border-top: 1px solid var(--line); }
      .metrics div:first-child { border-top: none; }
    }
  `,
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);

  // Example rows for the illustrative worklist (test names follow the dataset's orderable names).
  protected readonly worklist = [
    { code: 'SP-10482', tests: 'Comp Met Plas, LD', risk: 'High', hi: 'Above threshold' },
    { code: 'SP-10483', tests: 'Basic Met Plas', risk: 'Low', hi: 'Below threshold' },
    { code: 'SP-10484', tests: 'Thyroid Cascade', risk: 'Medium', hi: 'Below threshold' },
    { code: 'SP-10485', tests: 'Comp Met Plas', risk: 'Low', hi: 'Awaiting result' },
  ];

  protected readonly statuses = [
    { title: 'Risk at collection', when: 'Before measurement',
      text: 'A Low, Medium or High estimate from information available when the sample is drawn. Stored with the model version.' },
    { title: 'Hemolysis-based status', when: 'After measurement',
      text: 'The measured hemolysis index compared with the threshold that applied to each test on the collection date.' },
    { title: 'Verified outcome', when: 'Laboratory decision',
      text: 'What the laboratory actually decided, recorded by a lab manager. Never filled in from a prediction.' },
  ];

  protected readonly capabilities = [
    { icon: 'assignment', title: 'Specimen registration', text: 'Specimen type, unit, service, collector, collection time and test orders.' },
    { icon: 'science', title: 'Hemolysis results', text: 'HI entry per test, checked against versioned thresholds. Results are never overwritten.' },
    { icon: 'analytics', title: 'Risk estimates', text: 'Collection-time predictions with full history, model versioning and staff feedback.' },
    { icon: 'bar_chart', title: 'Quality reporting', text: 'Exceedance rates by unit, service and test, with confidence intervals and redraw costs.' },
    { icon: 'admin_panel_settings', title: 'Access control', text: 'Four roles, administrator-approved accounts and limits on repeated sign-in attempts.' },
    { icon: 'history', title: 'Audit trail', text: 'Sign-ins and every data change recorded with user, time and before and after values.' },
  ];

  protected readonly levels = [
    { name: 'Low', share: 80.6, rate: 1.3, tone: 'low' },
    { name: 'Medium', share: 16.3, rate: 5.4, tone: 'medium' },
    { name: 'High', share: 3.1, rate: 11.6, tone: 'high' },
  ];

  protected readonly steps = [
    { title: 'Register', text: 'The specimen and its test orders are recorded at collection.' },
    { title: 'Assess risk', text: 'A risk estimate is requested before the sample reaches the analyser.' },
    { title: 'Record the result', text: 'The measured HI is entered and checked against each test’s threshold.' },
    { title: 'Review', text: 'Reports show where exceedances cluster, to guide training and process changes.' },
  ];
}
