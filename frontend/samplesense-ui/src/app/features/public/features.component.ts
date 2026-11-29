import { Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { PubCtaComponent } from './pub-cta.component';

interface Feature { icon: string; title: string; text: string; }
interface FeatureGroup { id: string; icon: string; tone: string; eyebrow: string; title: string; lead: string; items: Feature[]; }

@Component({
  selector: 'app-features',
  imports: [RouterLink, MatIconModule, PubCtaComponent],
  template: `
    <section class="hero-backdrop">
      <div class="container page-hero">
        <p class="eyebrow"><mat-icon>auto_awesome</mat-icon> Features</p>
        <h1 class="display">Built for the way laboratories work</h1>
        <p class="lead">
          SampleSense covers the whole specimen journey, from collection to reporting, and keeps measured results,
          verified decisions and model estimates clearly apart.
        </p>
        <nav class="jump" aria-label="Feature groups">
          @for (group of groups; track group.id) {
            <a routerLink="/features" [fragment]="group.id"><mat-icon>{{ group.icon }}</mat-icon>{{ group.eyebrow }}</a>
          }
        </nav>
      </div>
    </section>

    @for (group of groups; track group.id; let odd = $odd) {
      <section [id]="group.id" class="section" [class.section-soft]="odd">
        <div class="container group">
          <div class="group-intro">
            <span class="icon-tile" [class]="'icon-tile ' + group.tone"><mat-icon>{{ group.icon }}</mat-icon></span>
            <p class="eyebrow">{{ group.eyebrow }}</p>
            <h2 class="h2">{{ group.title }}</h2>
            <p class="body">{{ group.lead }}</p>
          </div>
          <div class="grid grid-2">
            @for (item of group.items; track item.title) {
              <article class="card card-hover item">
                <mat-icon class="item-icon">{{ item.icon }}</mat-icon>
                <div>
                  <h3 class="h3">{{ item.title }}</h3>
                  <p class="body">{{ item.text }}</p>
                </div>
              </article>
            }
          </div>
        </div>
      </section>
    }

    <section id="roles" class="section section-dark">
      <div class="container">
        <div class="section-head">
          <p class="eyebrow">Roles and permissions</p>
          <h2 class="h2">The right access for each person</h2>
          <p class="lead">Every account is approved by an administrator, who assigns one of four roles. The same rules are enforced on every request.</p>
        </div>
        <div class="matrix-wrap">
          <table class="matrix">
            <thead>
              <tr>
                <th scope="col">Capability</th>
                @for (role of roles; track role) { <th scope="col">{{ role }}</th> }
              </tr>
            </thead>
            <tbody>
              @for (row of permissions; track row.capability) {
                <tr>
                  <th scope="row">{{ row.capability }}</th>
                  @for (allowed of row.allowed; track $index) {
                    <td>
                      @if (allowed) { <mat-icon class="yes" aria-label="Allowed">check_circle</mat-icon> }
                      @else { <mat-icon class="no" aria-label="Not allowed">remove</mat-icon> }
                    </td>
                  }
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    </section>

    <app-pub-cta title="See SampleSense with your own team" />
  `,
  styles: `
    .jump { display: flex; flex-wrap: wrap; justify-content: center; gap: 10px; margin-top: 36px; }
    .jump a { display: inline-flex; align-items: center; gap: 8px; padding: 10px 16px; border-radius: 999px; background: #fff;
      border: 1px solid var(--line); box-shadow: var(--shadow-sm); text-decoration: none; color: var(--ink-2); font-weight: 550; font-size: 14px;
      transition: border-color 0.15s ease, color 0.15s ease, transform 0.15s ease; }
    .jump a:hover { border-color: var(--blue-2); color: var(--blue); transform: translateY(-1px); }
    .jump .mat-icon { font-size: 18px; width: 18px; height: 18px; color: var(--blue); }

    .group { display: grid; grid-template-columns: 0.8fr 1.6fr; gap: 56px; align-items: start; }
    .group-intro { position: sticky; top: 104px; }
    .group-intro .h2 { font-size: clamp(26px, 2.8vw, 34px); }

    .item { display: flex; gap: 16px; padding: 24px; }
    .item .h3 { font-size: 16.5px; margin-bottom: 6px; }
    .item .body { font-size: 14.5px; }
    .item-icon { flex: none; color: var(--blue); background: var(--sky); border-radius: 10px; padding: 8px; box-sizing: content-box; }

    .matrix-wrap { overflow-x: auto; border-radius: 20px; border: 1px solid rgba(255, 255, 255, 0.1); background: rgba(255, 255, 255, 0.03); }
    .matrix { width: 100%; border-collapse: collapse; min-width: 640px; }
    .matrix th, .matrix td { padding: 16px 20px; border-bottom: 1px solid rgba(255, 255, 255, 0.08); text-align: center; }
    .matrix thead th { font-size: 13px; letter-spacing: 0.03em; color: #b9cdf5; font-weight: 650; }
    .matrix th[scope='row'], .matrix thead th:first-child { text-align: left; font-weight: 500; color: #e6edf7; font-size: 15px; }
    .matrix tbody tr:last-child th, .matrix tbody tr:last-child td { border-bottom: none; }
    .matrix tbody tr:hover { background: rgba(255, 255, 255, 0.03); }
    .yes { color: #5ee0a0; }
    .no { color: rgba(255, 255, 255, 0.25); }

    @media (max-width: 960px) {
      .group { grid-template-columns: 1fr; gap: 32px; }
      .group-intro { position: static; }
    }
  `,
})
export class FeaturesComponent {
  protected readonly groups: FeatureGroup[] = [
    {
      id: 'specimens', icon: 'science', tone: '',
      eyebrow: 'Specimens and results',
      title: 'One place for every specimen',
      lead: 'Record what was collected, where and when, and the hemolysis index for each test.',
      items: [
        { icon: 'assignment_add', title: 'Specimen registration', text: 'Specimen type, collection unit, encounter type, service, collector, collection time and the tests ordered.' },
        { icon: 'speed', title: 'Hemolysis index entry', text: 'Enter the measured HI per test. Results are never silently overwritten.' },
        { icon: 'rule', title: 'Threshold rules with history', text: 'Each test has its own redraw threshold, and past results keep the threshold that applied at the time.' },
        { icon: 'fact_check', title: 'Verified outcomes', text: 'Managers record the actual laboratory decision separately from the rule-based status.' },
        { icon: 'badge', title: 'Pseudonymous patients', text: 'Only a patient code, sex and age band are stored. No names, birth dates or contact details.' },
        { icon: 'upload_file', title: 'Dataset import', text: 'Load a cleaned historical dataset in one step, with every import recorded.' },
      ],
    },
    {
      id: 'prediction', icon: 'insights', tone: 'violet',
      eyebrow: 'Risk prediction',
      title: 'A risk estimate before the sample is measured',
      lead: 'A machine-learning model rates each specimen using only information available at collection time.',
      items: [
        { icon: 'stacked_bar_chart', title: 'Low, Medium or High', text: 'Each prediction gives a risk level, plus a probability when the model is calibrated.' },
        { icon: 'history', title: 'Full prediction history', text: 'Every request is stored with the model version and time, including requests that failed.' },
        { icon: 'thumb_up', title: 'Staff feedback', text: 'Staff mark a prediction as useful or not and add a comment, to guide future models.' },
        { icon: 'model_training', title: 'Model governance', text: 'An administrator reviews each new model version and its test results before activating it.' },
        { icon: 'do_not_disturb_on', title: 'Never invented', text: 'If the prediction service is unavailable, SampleSense says so. It never shows a guessed result.' },
        { icon: 'compare_arrows', title: 'Side by side', text: 'Predictions are shown next to the measured status and verified outcome, so they are easy to check.' },
      ],
    },
    {
      id: 'reports', icon: 'bar_chart', tone: 'navy',
      eyebrow: 'Reports and analytics',
      title: 'See where problems cluster',
      lead: 'Find the units, services and tests with the most threshold exceedances, and what they cost.',
      items: [
        { icon: 'dashboard', title: 'Dashboard', text: 'Specimen volumes, exceedance rates, verified outcomes, predictions by risk level and daily trends.' },
        { icon: 'query_stats', title: 'Hemolysis report', text: 'Exceedance rates by encounter type, unit, service, test or specimen type, with confidence intervals.' },
        { icon: 'payments', title: 'Redraw cost report', text: 'Estimated redraw costs using the cost that applied on each collection date.' },
        { icon: 'groups', title: 'Collector analytics', text: 'Fair comparisons between collectors: small samples are not ranked worst. Managers only.' },
        { icon: 'download', title: 'CSV export', text: 'Export report tables for further analysis.' },
      ],
    },
    {
      id: 'security', icon: 'shield', tone: 'green',
      eyebrow: 'Security and privacy',
      title: 'Designed for sensitive data',
      lead: 'Access is limited to approved staff, and every change is traceable.',
      items: [
        { icon: 'how_to_reg', title: 'Approved accounts only', text: 'New accounts start inactive. An administrator approves each one and assigns a role.' },
        { icon: 'admin_panel_settings', title: 'Role-based access', text: 'Four roles, enforced on every request, not just hidden in the interface.' },
        { icon: 'lock', title: 'Protected sign-in', text: 'Strong passwords, lockout after repeated failures, rate limiting and sessions that expire.' },
        { icon: 'receipt_long', title: 'Audit trail', text: 'Sign-ins and every data change are logged with who made them and the before and after values.' },
        { icon: 'security', title: 'Single secure entry point', text: 'All traffic passes through a gateway. Internal services and keys are never exposed to the browser.' },
      ],
    },
  ];

  protected readonly roles = ['Admin', 'Lab manager', 'Lab technician', 'Viewer'];

  // Mirrors the API's authorization policies (AppPolicies): AdminOnly, Managers/OutcomeVerifiers, LabStaff, signed-in.
  protected readonly permissions = [
    { capability: 'View specimens, results, predictions and reports', allowed: [true, true, true, true] },
    { capability: 'Register patients and specimens, enter results', allowed: [true, true, true, false] },
    { capability: 'Request predictions and give feedback', allowed: [true, true, true, false] },
    { capability: 'Record verified outcomes', allowed: [true, true, false, false] },
    { capability: 'View collector analytics', allowed: [true, true, false, false] },
    { capability: 'Manage users, thresholds, master data and models', allowed: [true, false, false, false] },
    { capability: 'Import datasets and view the audit log', allowed: [true, false, false, false] },
  ];
}
