import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';

async function open(url: string): Promise<{ harness: RouterTestingHarness; router: Router }> {
  TestBed.configureTestingModule({
    providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
  });
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  return { harness, router: TestBed.inject(Router) };
}

describe('Public pages', () => {
  beforeEach(() => sessionStorage.clear());

  const pages: [string, string][] = [
    ['/', 'Fewer hemolysed samples'],
    ['/features', 'Built for the way laboratories work'],
    ['/how-it-works', 'Follow a specimen through SampleSense'],
    ['/about', 'Why SampleSense exists'],
  ];

  for (const [url, heading] of pages) {
    it(`${url} is reachable without signing in`, async () => {
      const { harness, router } = await open(url);
      expect(router.url).toBe(url);
      expect(harness.routeNativeElement?.textContent).toContain(heading);
      expect(harness.routeNativeElement?.textContent).toContain('Not a medical device');
    });
  }

  it('the signed-in app still requires a sign-in', async () => {
    const { router } = await open('/dashboard');
    expect(router.url).toBe('/login?returnUrl=%2Fdashboard');
  });
});
