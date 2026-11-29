import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { provideRouter } from '@angular/router';
import { RegisterComponent } from './register.component';

const STRONG = 'Register-Passw0rd!';

function setup() {
  TestBed.configureTestingModule({
    imports: [RegisterComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', children: [] }])],
  });
  const fixture = TestBed.createComponent(RegisterComponent);
  fixture.detectChanges();
  // form and submit are protected (template-only); the test reaches them directly.
  const component = fixture.componentInstance as unknown as { form: FormGroup; submit(): void };
  return { fixture, component, http: TestBed.inject(HttpTestingController) };
}

describe('RegisterComponent', () => {
  afterEach(() => sessionStorage.clear());

  it('requires matching passwords that meet the policy', () => {
    const { component } = setup();
    component.form.setValue({ fullName: 'New Person', email: 'new@samplesense.test', password: 'weak', confirmPassword: 'weak' });
    expect(component.form.valid).toBe(false);

    component.form.setValue({ fullName: 'New Person', email: 'new@samplesense.test', password: STRONG, confirmPassword: 'Different-Passw0rd!' });
    expect(component.form.hasError('mismatch')).toBe(true);

    component.form.setValue({ fullName: 'New Person', email: 'new@samplesense.test', password: STRONG, confirmPassword: STRONG });
    expect(component.form.valid).toBe(true);
  });

  it('sends only name, email and password, then shows the pending-approval confirmation', () => {
    const { fixture, component, http } = setup();
    component.form.setValue({ fullName: ' New Person ', email: 'new@samplesense.test', password: STRONG, confirmPassword: STRONG });
    component.submit();

    const request = http.expectOne('/api/auth/register');
    expect(request.request.body).toEqual({ fullName: 'New Person', email: 'new@samplesense.test', password: STRONG });
    request.flush({ message: 'Your account request has been submitted.' }, { status: 202, statusText: 'Accepted' });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Request submitted');
    expect(text).toContain('administrator');
    expect(sessionStorage.getItem('samplesense.session')).toBeNull(); // registering never signs anyone in
  });
});
