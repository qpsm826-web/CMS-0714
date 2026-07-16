import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { FormGroup } from '@angular/forms';
import { of } from 'rxjs';
import { MessageService } from 'primeng/api';

import { AuthService } from '@core/services/auth.service';
import { ProfileResponse } from '@core/models/auth.model';
import { Profile } from './profile';

describe('Profile', () => {
  let fixture: ComponentFixture<Profile>;
  let component: Profile;
  let messageService: MessageService;

  // Real signals so the template binds and the "shell" name reflects an update.
  const userName = signal('Helen Chen');
  let updateProfile: jasmine.Spy;
  let changePassword: jasmine.Spy;

  function form(): FormGroup {
    return (component as unknown as { form: FormGroup }).form;
  }

  function passwordForm(): FormGroup {
    return (component as unknown as { passwordForm: FormGroup }).passwordForm;
  }

  function fillPasswordForm(values: {
    currentPassword: string;
    newPassword: string;
    confirmPassword: string;
  }): void {
    passwordForm().setValue(values);
  }

  beforeEach(async () => {
    userName.set('Helen Chen');
    updateProfile = jasmine
      .createSpy('updateProfile')
      .and.callFake((name: string) => {
        // Mirror the real service: renaming refreshes the shell's userName signal.
        userName.set(name);
        return of<ProfileResponse>({ userId: 'helen', userName: name });
      });
    changePassword = jasmine.createSpy('changePassword').and.returnValue(of(undefined));

    const fakeAuth = {
      userId: signal('helen'),
      roles: signal(['Admin', 'Editor']),
      userName,
      updateProfile,
      changePassword,
    };

    await TestBed.configureTestingModule({
      imports: [Profile],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: fakeAuth },
        MessageService,
      ],
    }).compileComponents();

    messageService = TestBed.inject(MessageService);

    fixture = TestBed.createComponent(Profile);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('shows the UserId read-only (not an editable field)', () => {
    const userIdEl = fixture.nativeElement.querySelector('[data-testid="profile-userid"]');
    expect(userIdEl.textContent).toContain('helen');
    expect(userIdEl.tagName).not.toBe('INPUT');
    // UserId is displayed, never as an input — the only account input is the editable UserName.
    const userNameInput = fixture.nativeElement.querySelector('[data-testid="profile-username-input"]');
    expect(userNameInput).toBeTruthy();
    expect(userNameInput.tagName).toBe('INPUT');
  });

  it('shows the roles read-only as chips', () => {
    const chips = fixture.nativeElement.querySelectorAll('p-chip');
    expect(chips.length).toBe(2);
    const rolesText = fixture.nativeElement.querySelector('[data-testid="profile-roles"]').textContent;
    expect(rolesText).toContain('Admin');
    expect(rolesText).toContain('Editor');
  });

  it('saves the trimmed UserName and refreshes the shell name', () => {
    const toast = spyOn(messageService, 'add');
    form().controls['userName'].setValue('  Helen Wu  ');

    (component as unknown as { save(): void }).save();

    expect(updateProfile).toHaveBeenCalledWith('Helen Wu');
    // The shell's userName signal now reflects the saved name.
    expect(userName()).toBe('Helen Wu');
    expect(toast).toHaveBeenCalledWith(jasmine.objectContaining({ severity: 'success' }));
  });

  it('does not save a whitespace-only UserName', () => {
    form().controls['userName'].setValue('   ');

    (component as unknown as { save(): void }).save();

    expect(updateProfile).not.toHaveBeenCalled();
  });

  describe('change password', () => {
    function changePasswordFn(): void {
      (component as unknown as { changePassword(): void }).changePassword();
    }

    it('renders the three password fields', () => {
      expect(
        fixture.nativeElement.querySelector('[data-testid="current-password-input"]'),
      ).toBeTruthy();
      expect(
        fixture.nativeElement.querySelector('[data-testid="new-password-input"]'),
      ).toBeTruthy();
      expect(
        fixture.nativeElement.querySelector('[data-testid="confirm-password-input"]'),
      ).toBeTruthy();
    });

    it('rejects a new password that fails the complexity policy', () => {
      // 8+ chars but only one class (lowercase) — too few character classes.
      fillPasswordForm({
        currentPassword: 'OldPa55!',
        newPassword: 'abcdefghij',
        confirmPassword: 'abcdefghij',
      });

      changePasswordFn();

      expect(passwordForm().controls['newPassword'].hasError('complexity')).toBeTrue();
      expect(changePassword).not.toHaveBeenCalled();
    });

    it('rejects a new password shorter than 8 characters', () => {
      fillPasswordForm({
        currentPassword: 'OldPa55!',
        newPassword: 'Ab1!',
        confirmPassword: 'Ab1!',
      });

      changePasswordFn();

      expect(passwordForm().controls['newPassword'].hasError('complexity')).toBeTrue();
      expect(changePassword).not.toHaveBeenCalled();
    });

    it('shows the bilingual complexity message once the new-password field is touched', () => {
      const newPassword = passwordForm().controls['newPassword'];
      newPassword.setValue('abcdefghij');
      newPassword.markAsTouched();
      fixture.detectChanges();

      const error = fixture.nativeElement.querySelector('[data-testid="new-password-error"]');
      expect(error).toBeTruthy();
      expect(error.textContent).toContain('密碼長度至少需 8 碼');
      expect(error.textContent).toContain('uppercase / lowercase / digit / symbol');
    });

    it('rejects when the confirmation does not match the new password', () => {
      fillPasswordForm({
        currentPassword: 'OldPa55!',
        newPassword: 'NewPa55word!',
        confirmPassword: 'DifferentPa55!',
      });

      changePasswordFn();

      expect(passwordForm().hasError('mismatch')).toBeTrue();
      expect(changePassword).not.toHaveBeenCalled();
    });

    it('rejects when required fields are empty', () => {
      fillPasswordForm({ currentPassword: '', newPassword: '', confirmPassword: '' });

      changePasswordFn();

      expect(passwordForm().invalid).toBeTrue();
      expect(changePassword).not.toHaveBeenCalled();
    });

    it('submits a valid change, resets the form, and toasts success', () => {
      const toast = spyOn(messageService, 'add');
      fillPasswordForm({
        currentPassword: 'OldPa55!',
        newPassword: 'NewPa55word!',
        confirmPassword: 'NewPa55word!',
      });

      changePasswordFn();

      expect(changePassword).toHaveBeenCalledWith({
        currentPassword: 'OldPa55!',
        newPassword: 'NewPa55word!',
        confirmPassword: 'NewPa55word!',
      });
      expect(passwordForm().controls['newPassword'].value).toBe('');
      expect(toast).toHaveBeenCalledWith(jasmine.objectContaining({ severity: 'success' }));
    });
  });
});
