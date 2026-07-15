import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Bilingual message shown when the new password fails the complexity policy. Mirrors the backend
 * `PasswordPolicy.ComplexityMessage`; the server is the authority, this is pre-submit feedback.
 */
export const PASSWORD_COMPLEXITY_MESSAGE =
  '密碼長度至少需 8 碼，且內容須至少包含四種字元的其中三種：大寫英文／小寫英文／數字／符號 ' +
  '(Password must be at least 8 characters and contain at least 3 of the 4 classes: ' +
  'uppercase / lowercase / digit / symbol.)';

/**
 * True when the password is at least 8 characters AND covers at least three of the four character
 * classes: uppercase, lowercase, digit, symbol (any non-alphanumeric). Mirrors the backend policy.
 */
export function isPasswordCompliant(password: string): boolean {
  if (password.length < 8) {
    return false;
  }
  const classes =
    (/[A-Z]/.test(password) ? 1 : 0) +
    (/[a-z]/.test(password) ? 1 : 0) +
    (/[0-9]/.test(password) ? 1 : 0) +
    (/[^A-Za-z0-9]/.test(password) ? 1 : 0);
  return classes >= 3;
}

/**
 * Reactive-forms validator enforcing the new-password complexity policy. Empty is left to the
 * `required` validator, so this only flags a non-empty value that fails the policy: `{ complexity: true }`.
 */
export const passwordComplexityValidator: ValidatorFn = (
  control: AbstractControl,
): ValidationErrors | null => {
  const value = control.value as string;
  if (!value) {
    return null;
  }
  return isPasswordCompliant(value) ? null : { complexity: true };
};

/**
 * Group validator: `newPassword` and `confirmPassword` must be equal. Only flags a mismatch once
 * both are non-empty (so `required` owns the empty case): `{ mismatch: true }` on the group.
 */
export const passwordsMatchValidator: ValidatorFn = (
  group: AbstractControl,
): ValidationErrors | null => {
  const newPassword = group.get('newPassword')?.value;
  const confirmPassword = group.get('confirmPassword')?.value;
  if (!newPassword || !confirmPassword) {
    return null;
  }
  return newPassword === confirmPassword ? null : { mismatch: true };
};
