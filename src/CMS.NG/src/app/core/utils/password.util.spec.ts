import { FormControl, FormGroup } from '@angular/forms';

import {
  isPasswordCompliant,
  passwordComplexityValidator,
  passwordsMatchValidator,
} from './password.util';

describe('password.util', () => {
  describe('isPasswordCompliant', () => {
    it('rejects passwords shorter than 8 characters', () => {
      expect(isPasswordCompliant('Ab1!')).toBeFalse();
      expect(isPasswordCompliant('Abcde1!')).toBeFalse(); // 7 chars, 4 classes
      expect(isPasswordCompliant('')).toBeFalse();
    });

    it('rejects passwords covering fewer than 3 character classes', () => {
      expect(isPasswordCompliant('abcdefgh')).toBeFalse(); // lowercase only
      expect(isPasswordCompliant('ABCDEFGH')).toBeFalse(); // uppercase only
      expect(isPasswordCompliant('12345678')).toBeFalse(); // digits only
      expect(isPasswordCompliant('!!!!!!!!')).toBeFalse(); // symbols only
      expect(isPasswordCompliant('Abcdefgh')).toBeFalse(); // upper + lower = 2
      expect(isPasswordCompliant('abcdefg1')).toBeFalse(); // lower + digit = 2
    });

    it('accepts 8+ char passwords with at least 3 classes', () => {
      expect(isPasswordCompliant('Abcdefg1')).toBeTrue(); // upper + lower + digit
      expect(isPasswordCompliant('abcdef1!')).toBeTrue(); // lower + digit + symbol
      expect(isPasswordCompliant('Abcde12!')).toBeTrue(); // all four
    });
  });

  describe('passwordComplexityValidator', () => {
    it('returns null for an empty value (required owns that case)', () => {
      expect(passwordComplexityValidator(new FormControl(''))).toBeNull();
    });

    it('flags a non-compliant value', () => {
      expect(passwordComplexityValidator(new FormControl('abcdefgh'))).toEqual({ complexity: true });
    });

    it('passes a compliant value', () => {
      expect(passwordComplexityValidator(new FormControl('Abcde12!'))).toBeNull();
    });
  });

  describe('passwordsMatchValidator', () => {
    function group(newPassword: string, confirmPassword: string): FormGroup {
      return new FormGroup({
        newPassword: new FormControl(newPassword),
        confirmPassword: new FormControl(confirmPassword),
      });
    }

    it('flags a mismatch when both are filled', () => {
      expect(passwordsMatchValidator(group('Abcde12!', 'Different1!'))).toEqual({ mismatch: true });
    });

    it('passes when the two match', () => {
      expect(passwordsMatchValidator(group('Abcde12!', 'Abcde12!'))).toBeNull();
    });

    it('does not flag while either field is still empty', () => {
      expect(passwordsMatchValidator(group('Abcde12!', ''))).toBeNull();
      expect(passwordsMatchValidator(group('', 'Abcde12!'))).toBeNull();
    });
  });
});
