import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmText?: string;
  danger?: boolean;
}

/** Usage: dialog.open(ConfirmDialogComponent, { data }).afterClosed() -> true when confirmed. */
@Component({
  selector: 'app-confirm-dialog',
  imports: [MatDialogModule, MatButtonModule],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content><p>{{ data.message }}</p></mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button [mat-dialog-close]="false">Cancel</button>
      <button mat-flat-button [class.danger]="data.danger" [mat-dialog-close]="true">{{ data.confirmText ?? 'Confirm' }}</button>
    </mat-dialog-actions>
  `,
  styles: `.danger { --mat-button-filled-container-color: #a4262c; }`,
})
export class ConfirmDialogComponent {
  protected readonly data = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
}

export interface PromptDialogData {
  title: string;
  label: string;
  value?: string;
  type?: 'text' | 'password' | 'number';
  hint?: string;
  confirmText?: string;
  required?: boolean;
}

/** Usage: dialog.open(PromptDialogComponent, { data }).afterClosed() -> entered string, or undefined when cancelled. */
@Component({
  selector: 'app-prompt-dialog',
  imports: [MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule, FormsModule],
  template: `
    <h2 mat-dialog-title>{{ data.title }}</h2>
    <mat-dialog-content>
      <mat-form-field appearance="outline" class="full">
        <mat-label>{{ data.label }}</mat-label>
        <input matInput [type]="data.type ?? 'text'" [(ngModel)]="value" (keyup.enter)="canSubmit() && submit()" cdkFocusInitial />
        @if (data.hint) { <mat-hint>{{ data.hint }}</mat-hint> }
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancel</button>
      <button mat-flat-button [disabled]="!canSubmit()" [mat-dialog-close]="value">{{ data.confirmText ?? 'Save' }}</button>
    </mat-dialog-actions>
  `,
  styles: `.full { width: 100%; min-width: 320px; }`,
})
export class PromptDialogComponent {
  protected readonly data = inject<PromptDialogData>(MAT_DIALOG_DATA);
  protected value = this.data.value ?? '';
  private readonly dialogRef = inject(MatDialogRef<PromptDialogComponent, string>);

  protected canSubmit(): boolean {
    return this.data.required === false || this.value.trim().length > 0;
  }

  /** Enter key submits the dialog. */
  protected submit(): void {
    this.dialogRef.close(this.value);
  }
}
