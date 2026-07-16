import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
import { MessageService } from 'primeng/api';

import { AuthProfile } from '@core/models/auth.model';
import { AuthService } from '@core/services/auth.service';
import { Login } from './login';

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let component: Login;
  let auth: jasmine.SpyObj<AuthService>;
  let router: jasmine.SpyObj<Router>;

  const profile: AuthProfile = { userId: 'helen', userName: 'Helen Chen', accessToken: 'a.b.c' };

  beforeEach(async () => {
    auth = jasmine.createSpyObj<AuthService>('AuthService', ['login']);
    router = jasmine.createSpyObj<Router>('Router', ['navigate']);

    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideNoopAnimations(),
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
        MessageService,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('does not call login while the form is invalid', () => {
    (component as unknown as { submit(): void }).submit();
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('logs in and navigates home on success', () => {
    auth.login.and.returnValue(of(profile));
    const form = (component as unknown as { form: import('@angular/forms').FormGroup }).form;
    form.setValue({ userId: 'helen', password: 'pw' });

    (component as unknown as { submit(): void }).submit();

    expect(auth.login).toHaveBeenCalledWith({ userId: 'helen', password: 'pw' });
    expect(router.navigate).toHaveBeenCalledWith(['/']);
  });

  it('surfaces an error and stays put on failure', () => {
    auth.login.and.returnValue(throwError(() => new HttpErrorResponse({ status: 401 })));
    const messages = TestBed.inject(MessageService);
    const addSpy = spyOn(messages, 'add');
    const form = (component as unknown as { form: import('@angular/forms').FormGroup }).form;
    form.setValue({ userId: 'helen', password: 'bad' });

    (component as unknown as { submit(): void }).submit();

    expect(router.navigate).not.toHaveBeenCalled();
    expect(addSpy).toHaveBeenCalled();
  });
});
