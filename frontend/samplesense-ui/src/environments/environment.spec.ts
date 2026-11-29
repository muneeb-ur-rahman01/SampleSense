import { environment } from './environment';

// Everything in environment.ts is shipped to the browser. Secrets (ML API key, JWT signing key, gateway secret)
// live only in server-side configuration; this test fails if one is ever added here.
describe('environment', () => {
  it('contains only the relative API base URL', () => {
    expect(Object.keys(environment)).toEqual(['apiUrl']);
    expect(environment.apiUrl).toBe('/api');
  });

  it('contains nothing that looks like a credential', () => {
    expect(JSON.stringify(environment)).not.toMatch(/key|secret|token|password/i);
  });
});
