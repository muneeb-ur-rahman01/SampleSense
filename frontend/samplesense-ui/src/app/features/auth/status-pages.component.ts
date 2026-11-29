import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-forbidden',
  imports: [MatIconModule, MatButtonModule, RouterLink],
  template: `
    <div class="status">
      <mat-icon>block</mat-icon>
      <h1>Access denied</h1>
      <p>Your role does not allow access to this page. Ask an administrator if you need it.</p>
      <a mat-stroked-button routerLink="/dashboard">Go to dashboard</a>
    </div>
  `,
  styleUrl: './status-pages.scss',
})
export class ForbiddenComponent {}

@Component({
  selector: 'app-not-found',
  imports: [MatIconModule, MatButtonModule, RouterLink],
  template: `
    <div class="status">
      <mat-icon>search_off</mat-icon>
      <h1>Page not found</h1>
      <p>The page you requested does not exist.</p>
      <a mat-stroked-button routerLink="/dashboard">Go to dashboard</a>
    </div>
  `,
  styleUrl: './status-pages.scss',
})
export class NotFoundComponent {}
