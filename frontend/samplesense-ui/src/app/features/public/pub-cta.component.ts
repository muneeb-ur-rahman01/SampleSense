import { Component, inject, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

/** Closing call to action shared by the public pages. */
@Component({
  selector: 'app-pub-cta',
  imports: [RouterLink, MatIconModule],
  template: `
    <section class="section-sm">
      <div class="container">
        <div class="cta-panel">
          <div>
            <h2>{{ title() }}</h2>
            <p>{{ text() }}</p>
          </div>
          <div class="actions">
            @if (auth.isAuthenticated()) {
              <a class="btn btn-light" routerLink="/dashboard">Open the app <mat-icon>arrow_forward</mat-icon></a>
            } @else {
              <a class="btn btn-light" routerLink="/register">Request access <mat-icon>arrow_forward</mat-icon></a>
              <a class="btn btn-outline-light" routerLink="/login">Sign in</a>
            }
          </div>
        </div>
      </div>
    </section>
  `,
})
export class PubCtaComponent {
  protected readonly auth = inject(AuthService);
  readonly title = input('Ready to see where your redraws come from?');
  readonly text = input('Request an account. An administrator reviews every request and assigns the right role.');
}
