/**
 * The Angular app only talks to the SampleSense gateway (relative URL), which forwards /api to the ASP.NET Core API.
 * In development `ng serve` proxies /api to the gateway at http://localhost:5000 (see proxy.conf.json).
 * In production the gateway also serves the built app (Gateway:SpaRoot), so everything is same-origin.
 * Never put secrets here: this file is shipped to the browser (see environment.spec.ts).
 */
export const environment = {
  apiUrl: '/api',
};
