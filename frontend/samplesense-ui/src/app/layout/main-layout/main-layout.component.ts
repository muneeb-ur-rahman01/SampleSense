import { BreakpointObserver } from '@angular/cdk/layout';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatSidenavModule } from '@angular/material/sidenav';
import { RouterOutlet } from '@angular/router';
import { map } from 'rxjs';
import { FooterComponent } from '../footer/footer.component';
import { NavbarComponent } from '../navbar/navbar.component';
import { SidebarComponent } from '../sidebar/sidebar.component';

/** Shell for signed-in pages: side navigation (collapsible on small screens), top bar, content and footer. */
@Component({
  selector: 'app-main-layout',
  imports: [MatSidenavModule, RouterOutlet, SidebarComponent, NavbarComponent, FooterComponent],
  template: `
    <mat-sidenav-container class="container">
      <mat-sidenav #nav [mode]="isSmall() ? 'over' : 'side'" [opened]="!isSmall()" class="sidenav">
        <app-sidebar (navigated)="isSmall() && nav.close()" />
      </mat-sidenav>
      <mat-sidenav-content class="content">
        <app-navbar (toggleMenu)="nav.toggle()" />
        <main><router-outlet /></main>
        <app-footer />
      </mat-sidenav-content>
    </mat-sidenav-container>
  `,
  styles: `
    .container { height: 100vh; }
    .sidenav { width: 264px; border-right: 1px solid var(--mat-sys-outline-variant); }
    .content { display: flex; flex-direction: column; min-height: 100%; background: var(--mat-sys-surface-container-low); }
    main { flex: 1; padding: 24px; max-width: 1400px; width: 100%; box-sizing: border-box; margin: 0 auto; }
    @media (max-width: 600px) { main { padding: 16px 12px; } }
  `,
})
export class MainLayoutComponent {
  protected readonly isSmall = toSignal(
    inject(BreakpointObserver).observe('(max-width: 959px)').pipe(map((state) => state.matches)),
    { initialValue: false },
  );
}
