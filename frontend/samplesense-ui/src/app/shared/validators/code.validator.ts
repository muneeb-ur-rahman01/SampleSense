import { Validators } from '@angular/forms';

/** Same rule as the API (ValidationPatterns.Code): letters, digits, '_', '-' or '.'; must start with a letter or digit. */
export const CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9_.\-]*$/;
export const codeValidators = [Validators.required, Validators.maxLength(50), Validators.pattern(CODE_PATTERN)];
export const CODE_HINT = "Letters, digits, '_', '-' or '.' only";
