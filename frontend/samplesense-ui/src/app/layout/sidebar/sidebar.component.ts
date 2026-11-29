import { Component, computed, inject, output } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { ROLE_GROUPS } from '../../core/models/common.model';
import { AuthService } from '../../core/services/auth.service';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  roles?: readonly string[];
}

interface NavSection {
  title?: string;
  items: NavItem[];
}

const NAVIGATION: NavSection[] = [
  { items: [{ label: 'Dashboard', icon: 'dashboard', route: '/dashboard' }] },
  {
    title: 'Laboratory',
    items: [
      { label: 'Specimens', icon: 'science', route: '/specimens' },
      { label: 'Patients', icon: 'badge', route: '/patients' },
      { label: 'Hemolysis results', icon: 'bloodtype', route: '/hemolysis-results' },
      { label: 'Result entry', icon: 'edit_note', route: '/hemolysis-results/entry', roles: ROLE_GROUPS.labStaff },
    ],
  },
  {
    title: 'Risk prediction',
    items: [
      { label: 'Request prediction', icon: 'insights', route: '/predictions/new', roles: ROLE_GROUPS.labStaff },
      { label: 'Prediction history', icon: 'history', route: '/predictions' },
    ],
  },
  {
    title: 'Collectors',
    items: [
      { label: 'Collectors', icon: 'groups', route: '/collectors' },
      { label: 'Collector analytics', icon: 'query_stats', route: '/collectors/analytics', roles: ROLE_GROUPS.managers },
    ],
  },
  {
    title: 'Reports',
    items: [
      { label: 'Hemolysis report', icon: 'bar_chart', route: '/reports/hemolysis' },
      { label: 'Redraw report', icon: 'autorenew', route: '/reports/redraw' },
      { label: 'Cost report', icon: 'payments', route: '/reports/cost' },
    ],
  },
  {
    title: 'Administration',
    items: [
      { label: 'Users', icon: 'manage_accounts', route: '/admin/users', roles: ROLE_GROUPS.adminOnly },
      { label: 'Master data', icon: 'list_alt', route: '/admin/master-data', roles: ROLE_GROUPS.adminOnly },
      { label: 'Thresholds & costs', icon: 'tune', route: '/admin/thresholds', roles: ROLE_GROUPS.adminOnly },
      { label: 'ML models', icon: 'model_training', route: '/admin/ml-models', roles: ROLE_GROUPS.adminOnly },
      { label: 'Dataset imports', icon: 'upload_file', route: '/admin/imports', roles: ROLE_GROUPS.adminOnly },
      { label: 'Audit log', icon: 'policy', route: '/admin/audit-log', roles: ROLE_GROUPS.adminOnly },
    ],
  },
];

@Component({
  selector: 'app-sidebar',
  imports: [MatListModule, MatIconModule, RouterLink, RouterLinkActive],
  template: `
    <div class="brand">
      <mat-icon class="logo">water_drop</mat-icon>
      <div><div class="name">SampleSense</div><div class="tag">Hemolysis risk</div></div>
    </div>
    <nav>
      @for (section of sections(); track section.title ?? 'main') {
        @if (section.title) { <div class="section">{{ section.title }}</div> }
        <mat-nav-list>
          @for (item of section.items; track item.route) {
            <a mat-list-item [routerLink]="item.route" routerLinkActive="active"
               [routerLinkActiveOptions]="{ exact: true }" (click)="navigated.emit()">
              <mat-icon matListItemIcon>{{ item.icon }}</mat-icon>
              <span matListItemTitle>{{ item.label }}</span>
            </a>
          }
        </mat-nav-list>
      }
    </nav>
  `,
  styles: `
    :host { display: block; padding-bottom: 16px; }
    .brand { display: flex; align-items: center; gap: 10px; padding: 18px 16px 10px; }
    .logo { color: #c8414b; font-size: 32px; width: 32px; height: 32px; }
    .name { font-weight: 600; font-size: 18px; }
    .tag { font-size: 12px; color: var(--mat-sys-on-surface-variant); }
    .section { padding: 14px 16px 2px; font-size: 11px; text-transform: uppercase; letter-spacing: .06em;
      color: var(--mat-sys-on-surface-variant); }
    mat-nav-list { padding-top: 0; }
    .active { background: var(--mat-sys-secondary-container); border-radius: 24px; }
  `,
})
export class SidebarComponent {
  readonly navigated = output<void>();
  private readonly auth = inject(AuthService);

  protected readonly sections = computed(() => {
    this.auth.user(); // recompute when the user changes
    return NAVIGATION
      .map((section) => ({ ...section, items: section.items.filter((i) => !i.roles || this.auth.hasAnyRole(i.roles)) }))
      .filter((section) => section.items.length > 0);
  });
}
