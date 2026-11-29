import { Component, inject, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { AuthService } from '../../core/services/auth.service';
import { EnumLabelPipe } from '../../shared/pipes/enum-label.pipe';

@Component({
  selector: 'app-navbar',
  imports: [MatToolbarModule, MatButtonModule, MatIconModule, MatMenuModule, MatDividerModule],
  template: `
    <mat-toolbar class="toolbar">
      <button mat-icon-button (click)="toggleMenu.emit()" aria-label="Toggle navigation"><mat-icon>menu</mat-icon></button>
      <span class="spacer"></span>
      @if (auth.user(); as user) {
        <button mat-button [matMenuTriggerFor]="menu" class="user">
          <mat-icon>account_circle</mat-icon>
          <span class="name">{{ user.fullName }}</span>
        </button>
        <mat-menu #menu="matMenu">
          <div class="menu-head">
            <div class="email">{{ user.email }}</div>
            <div class="roles">{{ rolesLabel(user.roles) }}</div>
          </div>
          <mat-divider />
          <button mat-menu-item (click)="changePassword()"><mat-icon>key</mat-icon>Change password</button>
          <button mat-menu-item (click)="auth.logout()"><mat-icon>logout</mat-icon>Sign out</button>
        </mat-menu>
      }
    </mat-toolbar>
  `,
  styles: `
    .toolbar { background: var(--mat-sys-surface); border-bottom: 1px solid var(--mat-sys-outline-variant);
      position: sticky; top: 0; z-index: 2; }
    .spacer { flex: 1; }
    .user .name { margin-left: 6px; }
    .menu-head { padding: 8px 16px 10px; }
    .email { font-weight: 500; }
    .roles { font-size: 12px; color: var(--mat-sys-on-surface-variant); }
    @media (max-width: 600px) { .user .name { display: none; } }
  `,
})
export class NavbarComponent {
  readonly toggleMenu = output<void>();
  protected readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly label = new EnumLabelPipe(); // used in code, not in the template

  protected rolesLabel(roles: string[]): string {
    return roles.map((r) => this.label.transform(r)).join(', ');
  }

  protected changePassword(): void {
    // Loaded on demand so forms code is not part of the initial bundle.
    void import('../../features/auth/change-password/change-password-dialog.component')
      .then((m) => this.dialog.open(m.ChangePasswordDialogComponent, { width: '420px' }));
  }
}
