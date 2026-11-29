import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ProblemDetails } from '../models/common.model';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 3500, panelClass: 'snack-success' });
  }

  error(message: string): void {
    this.snackBar.open(message, 'Dismiss', { duration: 8000, panelClass: 'snack-error' });
  }

  /** Shows the most useful message from an API error (ProblemDetails / validation errors). */
  apiError(error: unknown, fallback = 'Something went wrong.'): void {
    this.error(NotificationService.describe(error, fallback));
  }

  static describe(error: unknown, fallback = 'Something went wrong.'): string {
    if (!(error instanceof HttpErrorResponse)) return fallback;
    if (error.status === 0) return 'The SampleSense API cannot be reached.';
    const problem = error.error as ProblemDetails | null;
    if (problem?.errors) {
      const messages = Object.values(problem.errors).flat();
      if (messages.length) return messages.join(' ');
    }
    return problem?.detail ?? problem?.title ?? fallback;
  }
}
