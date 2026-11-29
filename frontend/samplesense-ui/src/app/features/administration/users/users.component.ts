import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { UserAccount } from '../../../core/models/user.model';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { PromptDialogComponent } from '../../../shared/components/dialogs.component';
import { EnumLabelPipe } from '../../../shared/pipes/enum-label.pipe';
import { PASSWORD_POLICY_HINT, passwordPolicyValidator } from '../../auth/change-password/change-password-dialog.component';

@Component({
  selector: 'app-users',
  imports: [PageHeaderComponent, EnumLabelPipe, ReactiveFormsModule, DatePipe, MatTableModule, MatSelectModule,
    MatSlideToggleModule, MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, MatExpansionModule, MatProgressBarModule],
  template: `
    <app-page-header title="Users and roles" subtitle="Staff accounts. Accounts are deactivated, never deleted." />

    @if (pendingRequests().length) {
      <section class="panel requests">
        <h2><mat-icon>how_to_reg</mat-icon> Account requests <span class="count">{{ pendingRequests().length }}</span></h2>
        <p class="muted small">Self-registered accounts cannot sign in until you approve them. Check the person is a member of
          staff and choose the least-privileged role they need.</p>
        @for (u of pendingRequests(); track u.id) {
          <div class="request">
            <div class="who"><b>{{ u.fullName }}</b><div class="muted small">{{ u.email }} · requested {{ u.createdAt | date: 'medium' }}</div></div>
            <mat-form-field class="role-pick" subscriptSizing="dynamic">
              <mat-label>Role</mat-label>
              <mat-select [value]="approvalRole[u.id] ?? 'Viewer'" (selectionChange)="approvalRole[u.id] = $event.value">
                @for (r of roles(); track r) { <mat-option [value]="r">{{ r | enumLabel }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <button mat-flat-button (click)="approve(u)"><mat-icon>check</mat-icon> Approve</button>
            <button mat-stroked-button (click)="reject(u)"><mat-icon>block</mat-icon> Reject</button>
          </div>
        }
      </section>
    }

    <mat-expansion-panel class="create">
      <mat-expansion-panel-header><mat-panel-title><mat-icon>person_add</mat-icon>&nbsp;Create user</mat-panel-title></mat-expansion-panel-header>
      <form [formGroup]="form" (ngSubmit)="create()">
        <div class="form-grid">
          <mat-form-field><mat-label>Full name</mat-label><input matInput formControlName="fullName" /></mat-form-field>
          <mat-form-field><mat-label>Email</mat-label><input matInput type="email" formControlName="email" /></mat-form-field>
          <mat-form-field><mat-label>Initial password</mat-label><input matInput type="password" formControlName="password" autocomplete="new-password" />
            <mat-hint>{{ hint }}</mat-hint></mat-form-field>
          <mat-form-field><mat-label>Role</mat-label>
            <mat-select formControlName="role">@for (r of roles(); track r) { <mat-option [value]="r">{{ r | enumLabel }}</mat-option> }</mat-select>
          </mat-form-field>
        </div>
        <button mat-flat-button type="submit" [disabled]="form.invalid || busy()">Create user</button>
      </form>
    </mat-expansion-panel>

    @if (users.isLoading()) { <mat-progress-bar mode="indeterminate" /> }
    <div class="table-wrap">
      <table mat-table [dataSource]="otherUsers()">
        <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Name</th>
          <td mat-cell *matCellDef="let u"><b>{{ u.fullName }}</b><div class="muted small">{{ u.email }}</div></td></ng-container>
        <ng-container matColumnDef="roles"><th mat-header-cell *matHeaderCellDef>Roles</th>
          <td mat-cell *matCellDef="let u">
            <mat-form-field class="roles">
              <mat-select multiple [value]="u.roles" (closed)="null" (selectionChange)="pending[u.id] = $event.value">
                @for (r of roles(); track r) { <mat-option [value]="r" [disabled]="r === 'Admin' && u.id === me">{{ r | enumLabel }}</mat-option> }
              </mat-select>
            </mat-form-field>
            @if (pending[u.id]) { <button mat-stroked-button (click)="saveRoles(u)">Save roles</button> }
          </td></ng-container>
        <ng-container matColumnDef="created"><th mat-header-cell *matHeaderCellDef>Created</th><td mat-cell *matCellDef="let u">{{ u.createdAt | date: 'mediumDate' }}</td></ng-container>
        <ng-container matColumnDef="active"><th mat-header-cell *matHeaderCellDef>Active</th>
          <td mat-cell *matCellDef="let u">
            @if (u.accountStatus === 'Rejected') { <span class="rejected">Request rejected</span> }
            @else { <mat-slide-toggle [checked]="u.isActive" [disabled]="u.id === me" (change)="setActive(u, $event.checked)" /> }
          </td></ng-container>
        <ng-container matColumnDef="actions"><th mat-header-cell *matHeaderCellDef></th>
          <td mat-cell *matCellDef="let u"><button mat-button (click)="resetPassword(u)"><mat-icon>lock_reset</mat-icon> Reset password</button></td></ng-container>
        <tr mat-header-row *matHeaderRowDef="columns"></tr>
        <tr mat-row *matRowDef="let row; columns: columns"></tr>
      </table>
    </div>
  `,
  styles: `
    .create { margin-bottom: 16px; } .roles { width: 220px; margin-right: 8px; } .small { font-size: 12px; }
    .requests { margin-bottom: 16px; border-left: 4px solid #f2a33a; }
    .requests h2 { display: flex; align-items: center; gap: 8px; margin: 0 0 4px; font-size: 18px; }
    .count { background: #f2a33a; color: #fff; border-radius: 10px; padding: 0 8px; font-size: 13px; }
    .request { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; padding: 10px 0; border-top: 1px solid var(--mat-sys-outline-variant); }
    .who { flex: 1 1 240px; } .role-pick { width: 180px; }
    .rejected { color: var(--mat-sys-on-surface-variant); font-size: 13px; }
  `,
})
export class UsersComponent {
  private readonly api = inject(ApiService);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(NotificationService);
  protected readonly me = inject(AuthService).user()?.id;
  protected readonly hint = PASSWORD_POLICY_HINT;
  protected readonly columns = ['name', 'roles', 'created', 'active', 'actions'];
  protected readonly users = rxResource({ stream: () => this.api.users() });
  protected readonly pendingRequests = computed(() => (this.users.value() ?? []).filter((u) => u.accountStatus === 'PendingApproval'));
  protected readonly otherUsers = computed(() => (this.users.value() ?? []).filter((u) => u.accountStatus !== 'PendingApproval'));
  protected readonly approvalRole: Record<string, string | undefined> = {};
  protected readonly roles = toSignal(this.api.roles(), { initialValue: [] as string[] });
  protected readonly pending: Record<string, string[] | undefined> = {};
  protected readonly busy = signal(false);
  protected readonly form = inject(NonNullableFormBuilder).group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, passwordPolicyValidator]],
    role: ['Viewer', Validators.required],
  });

  protected create(): void {
    this.busy.set(true);
    this.api.createUser(this.form.getRawValue()).subscribe({
      next: (u) => {
        this.busy.set(false);
        this.form.reset({ fullName: '', email: '', password: '', role: 'Viewer' });
        this.notifications.success(`User ${u.email} created. Share the initial password securely and ask them to change it.`);
        this.users.reload();
      },
      error: (err) => { this.busy.set(false); this.notifications.apiError(err, 'The user could not be created.'); },
    });
  }

  protected saveRoles(user: UserAccount): void {
    const roles = this.pending[user.id];
    if (!roles?.length) { this.notifications.error('A user needs at least one role.'); return; }
    this.api.setUserRoles(user.id, roles).subscribe({
      next: () => { this.pending[user.id] = undefined; this.notifications.success('Roles updated. They apply at the user\'s next sign-in.'); this.users.reload(); },
      error: (err) => this.notifications.apiError(err),
    });
  }

  protected setActive(user: UserAccount, isActive: boolean): void {
    this.api.setUserActive(user.id, isActive).subscribe({
      next: () => this.notifications.success(`${user.email} ${isActive ? 'activated' : 'deactivated (signed out immediately)'}.`),
      error: (err) => { this.notifications.apiError(err); this.users.reload(); },
    });
  }

  protected approve(user: UserAccount): void {
    const role = this.approvalRole[user.id] ?? 'Viewer';
    this.api.approveUser(user.id, role).subscribe({
      next: () => { this.notifications.success(`${user.email} approved as ${role}. They can sign in now.`); this.users.reload(); },
      error: (err) => this.notifications.apiError(err, 'The request could not be approved.'),
    });
  }

  protected reject(user: UserAccount): void {
    this.api.rejectUser(user.id).subscribe({
      next: () => { this.notifications.success(`Request from ${user.email} rejected.`); this.users.reload(); },
      error: (err) => this.notifications.apiError(err, 'The request could not be rejected.'),
    });
  }

  protected resetPassword(user: UserAccount): void {
    this.dialog.open(PromptDialogComponent, {
      data: { title: `Reset password for ${user.fullName}`, label: 'Temporary password', type: 'password', hint: PASSWORD_POLICY_HINT, confirmText: 'Reset' },
    }).afterClosed().subscribe((password?: string) => {
      if (!password) return;
      this.api.resetPassword(user.id, password).subscribe({
        next: () => this.notifications.success('Password reset and account unlocked. Ask the user to change it after signing in.'),
        error: (err) => this.notifications.apiError(err, 'The password could not be reset.'),
      });
    });
  }
}
