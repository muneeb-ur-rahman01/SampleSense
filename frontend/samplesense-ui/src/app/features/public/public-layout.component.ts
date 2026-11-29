import { Component, HostListener, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';

/** Shell for the public pages: Home, Features, How it works and About. No sign-in required. */
@Component({
  selector: 'app-public-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatIconModule],
  host: { class: 'pub' },
  template: `
    <a class="skip" href="#main" (click)="skipToContent($event)">Skip to content</a>

    <header class="top" [class.scrolled]="scrolled()">
      <div class="container bar">
        <a routerLink="/" class="brand" aria-label="SampleSense home">
          <span class="mark"><mat-icon>water_drop</mat-icon></span>
          <span class="word">SampleSense</span>
        </a>

        <nav id="public-nav" class="nav" [class.open]="menuOpen()" aria-label="Main">
          <div class="links">
            @for (link of links; track link.route) {
              <a [routerLink]="link.route" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">{{ link.label }}</a>
            }
          </div>
          <div class="cta">
            @if (auth.isAuthenticated()) {
              <a class="btn btn-primary btn-sm" routerLink="/dashboard">Open the app <mat-icon>arrow_forward</mat-icon></a>
            } @else {
              <a class="btn btn-ghost btn-sm" routerLink="/login">Sign in</a>
              <a class="btn btn-primary btn-sm" routerLink="/register">Request access</a>
            }
          </div>
        </nav>

        <button class="menu-btn" type="button" (click)="menuOpen.set(!menuOpen())"
                [attr.aria-expanded]="menuOpen()" aria-controls="public-nav" aria-label="Menu">
          <mat-icon>{{ menuOpen() ? 'close' : 'menu' }}</mat-icon>
        </button>
      </div>
    </header>

    <main id="main" tabindex="-1"><router-outlet /></main>

    <footer class="foot">
      <div class="container">
        <div class="foot-grid">
          <div class="foot-brand">
            <a routerLink="/" class="brand light">
              <span class="mark"><mat-icon>water_drop</mat-icon></span><span class="word">SampleSense</span>
            </a>
            <p>Hemolysis risk analysis and reporting for laboratory teams.</p>
          </div>
          <nav aria-label="Product">
            <h4>Product</h4>
            <a routerLink="/features">Features</a>
            <a routerLink="/how-it-works">How it works</a>
          </nav>
          <nav aria-label="Company">
            <h4>About</h4>
            <a routerLink="/about">Our approach</a>
            <a routerLink="/about" fragment="model">The model</a>
          </nav>
          <nav aria-label="Account">
            <h4>Account</h4>
            <a routerLink="/login">Sign in</a>
            <a routerLink="/register">Request access</a>
          </nav>
        </div>
        <div class="foot-bottom">
          <span>© {{ year }} SampleSense</span>
          <span class="disclaimer">
            Decision support for laboratory staff. Risk predictions are estimates and never replace a measured
            hemolysis index or a verified laboratory decision. Not a medical device.
          </span>
        </div>
      </div>
    </footer>
  `,
  styles: `
    :host { display: flex; flex-direction: column; min-height: 100vh; }
    main { flex: 1; outline: none; }

    .skip { position: absolute; left: 16px; top: -60px; z-index: 100; padding: 10px 14px; border-radius: 10px;
      background: var(--navy); color: #fff; text-decoration: none; font-weight: 600; }
    .skip:focus { top: 12px; }

    .top { position: sticky; top: 0; z-index: 50; background: rgba(255, 255, 255, 0.72);
      backdrop-filter: saturate(180%) blur(14px); -webkit-backdrop-filter: saturate(180%) blur(14px);
      border-bottom: 1px solid transparent; transition: border-color 0.2s ease, box-shadow 0.2s ease, background 0.2s ease; }
    .top.scrolled { background: rgba(255, 255, 255, 0.9); border-bottom-color: var(--line); box-shadow: 0 6px 24px -18px rgba(11, 27, 51, 0.35); }
    .bar { height: 72px; display: flex; align-items: center; gap: 32px; }

    .brand { display: inline-flex; align-items: center; gap: 10px; text-decoration: none; color: var(--ink); }
    .mark { display: grid; place-items: center; width: 34px; height: 34px; border-radius: 10px; color: #fff;
      background: linear-gradient(145deg, #e0636c, #b3333d); box-shadow: 0 6px 14px -6px rgba(200, 65, 75, 0.8); }
    .mark .mat-icon { font-size: 20px; width: 20px; height: 20px; }
    .word { font-weight: 750; font-size: 18.5px; letter-spacing: -0.02em; }
    .brand.light { color: #fff; }

    .nav { flex: 1; display: flex; align-items: center; justify-content: space-between; gap: 16px; }
    .links { display: flex; gap: 2px; }
    .links a { position: relative; padding: 8px 14px; border-radius: 10px; text-decoration: none; color: var(--ink-2);
      font-weight: 550; font-size: 14.5px; transition: color 0.15s ease, background 0.15s ease; }
    .links a:hover { color: var(--ink); background: var(--soft-2); }
    .links a.active { color: var(--blue); }
    .links a.active::after { content: ''; position: absolute; left: 14px; right: 14px; bottom: 2px; height: 2px;
      border-radius: 2px; background: var(--blue); }
    .cta { display: flex; gap: 8px; align-items: center; }

    .menu-btn { display: none; margin-left: auto; width: 42px; height: 42px; border-radius: 10px; border: 1px solid var(--line);
      background: #fff; color: var(--ink); cursor: pointer; place-items: center; }

    .foot { background: #071a33; color: #9fb0c8; margin-top: 0; }
    .foot-grid { display: grid; grid-template-columns: 2fr 1fr 1fr 1fr; gap: 40px; padding: 72px 0 48px; }
    .foot-brand p { margin: 16px 0 0; max-width: 300px; line-height: 1.6; font-size: 14.5px; }
    .foot h4 { margin: 4px 0 14px; color: #fff; font-size: 13px; font-weight: 650; letter-spacing: 0.04em; text-transform: uppercase; }
    .foot nav a { display: block; color: #9fb0c8; text-decoration: none; font-size: 14.5px; padding: 5px 0; }
    .foot nav a:hover { color: #fff; }
    .foot-bottom { display: flex; flex-wrap: wrap; gap: 12px 32px; justify-content: space-between; padding: 24px 0 32px;
      border-top: 1px solid rgba(255, 255, 255, 0.08); font-size: 13px; }
    .disclaimer { max-width: 640px; line-height: 1.55; color: #7f92ad; }

    @media (max-width: 900px) {
      .menu-btn { display: grid; }
      .nav { display: none; position: absolute; top: 72px; left: 0; right: 0; flex-direction: column; align-items: stretch;
        gap: 12px; padding: 16px 20px 24px; background: #fff; border-bottom: 1px solid var(--line); box-shadow: var(--shadow-md); }
      .nav.open { display: flex; }
      .links { flex-direction: column; }
      .links a { padding: 12px 14px; font-size: 16px; }
      .links a.active::after { display: none; }
      .links a.active { background: var(--sky); }
      .cta { flex-direction: column; align-items: stretch; }
      .cta .btn { height: 46px; }
      .foot-grid { grid-template-columns: 1fr 1fr; }
      .foot-brand { grid-column: 1 / -1; }
    }
  `,
})
export class PublicLayoutComponent {
  protected readonly auth = inject(AuthService);
  protected readonly menuOpen = signal(false);
  protected readonly scrolled = signal(false);
  protected readonly year = new Date().getFullYear();
  protected readonly links = [
    { route: '/', label: 'Home' },
    { route: '/features', label: 'Features' },
    { route: '/how-it-works', label: 'How it works' },
    { route: '/about', label: 'About' },
  ];

  constructor() {
    // Close the mobile menu after navigating (the router restores scroll position and handles #fragments).
    inject(Router).events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe(() => this.menuOpen.set(false));
  }

  @HostListener('window:scroll')
  protected onScroll(): void {
    this.scrolled.set(window.scrollY > 8);
  }

  protected skipToContent(event: Event): void {
    event.preventDefault();
    document.getElementById('main')?.focus();
  }
}
