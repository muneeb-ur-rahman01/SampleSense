# SampleSense: Security Design

```
Browser ──HTTPS──▶ Gateway (public, :5000) ──X-Gateway-Secret──▶ API (internal, :5253) ──X-API-Key──▶ ML service (internal, 127.0.0.1:8000)
                    │                                              │
                    ├─ serves the Angular app                      └─▶ SQL Server
                    ├─ forwards /api/** only
                    └─ JWT check, rate limits, size limits, security headers
```

Only the gateway is exposed. The API and the ML service listen on internal addresses, and each one refuses callers that lack its secret.

## 1. Authentication and authorization

| Control | Where | Details |
|---|---|---|
| Sign-in | API `POST /api/auth/login` | ASP.NET Core Identity. Passwords need 12+ characters with upper, lower, digit and symbol. 5 failures lock the account for 15 minutes. |
| Token | API | JWT (HMAC-SHA256), lasting 60 minutes. The issuer, audience, lifetime and signature are all checked. A deactivated user is rejected on the next request, even if the token hasn't expired. |
| Self-registration | API `POST /api/auth/register`, Angular `/register` | Creates an **inactive** account with **no role** and status `PendingApproval`. An admin approves it (assigning a role) or rejects it under **Users and roles**. The reply is the same whether or not the email exists, so it can't be used to discover accounts. A role can't be requested. A database check constraint stops any unapproved account from being active. Turn it off with `Registration:Enabled=false`. |
| Edge check | Gateway | The same JWT checks run before any request reaches the API. Login, registration and `/health` are the only anonymous routes. |
| Deny by default | API | A fallback policy requires a signed-in user **with at least one role** on every endpoint. `[AllowAnonymous]` is used only on login, registration and `/health`. |
| Roles | API | Policies `AdminOnly`, `LabStaff`, `OutcomeVerifiers` and `Managers` are applied per endpoint. A user without the required role gets 403. |
| Token in the browser | Angular | Kept in `sessionStorage`, so it's cleared when the tab closes. It's sent only to `/api`. The user is signed out on 401 and when the token expires. |

## 2. Validation

- **Request DTOs:** DataAnnotations on every request DTO (required fields, lengths, ranges, list sizes); `[ApiController]` returns 400 with ProblemDetails.
- **Codes:** specimen, order and patient codes must match `^[A-Za-z0-9][A-Za-z0-9_.\-]*$` (`ValidationPatterns.Code`). The Angular forms apply the same rule.
- **JSON:**
  - Unknown fields are rejected.
  - Enums are accepted only as names (`"Male"`, not `1`).
  - Nesting deeper than 32 levels is rejected.
  - Undefined enum values in query strings are rejected (`?status=99`).
- **Business rules:** enforced in the services and by SQL check constraints (see `docs/database-design.md`).
- **ML service:** Pydantic with `extra="forbid"`. A request containing post-collection data such as `hemolysisIndex` is refused (422).
- **Errors:** errors never include stack traces or SQL. Unexpected errors return a generic 500 and are logged on the server only.

## 3. Rate limiting

| Layer | Limit (per minute unless stated) | Key |
|---|---|---|
| Gateway: login | 10 | client IP |
| Gateway: anonymous `/api` traffic | 60 | client IP |
| Gateway: signed-in `/api` traffic | 300 | user id |
| API: all requests | 600 | user id, otherwise IP |
| API: login and password change | 10 | client IP |
| API: prediction requests and model sync (call the ML service) | 20 | user id |
| API: dataset import | 5 per hour | user id |

When a limit is exceeded the response is 429 ProblemDetails with `Retry-After`. All limits are configurable: `Gateway:RateLimiting:*` and `RateLimiting:*`.

## 4. API gateway (`backend/SampleSense.Gateway`, YARP)

- **The single public entry point.** It serves the built Angular app (`Gateway:SpaRoot`) and forwards `/api/**` to the API.
- **No public route to internal services.** Swagger, `/predict` and `/model-info` don't exist at the gateway.
- **Strips client-supplied internal headers.** `X-API-Key`, `X-Gateway-Secret` and `Cookie` are removed, then the gateway adds its own `X-Gateway-Secret`. The API refuses requests without that secret (403), so the gateway can't be bypassed. `/health` stays open for container probes.
- **Request size.** The body limit is 1 MB and the header limit is 32 KB.
- **Security headers on every response:**
  - `Content-Security-Policy`: `script-src 'self'` and `frame-ancestors 'none'`, plus the Google Fonts origins.
  - `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy` and `Cross-Origin-Opener-Policy`.
  - `/api` responses also get `Cache-Control: no-store`.
  - The `Server` header is removed, and HSTS is sent outside development.
  - The Angular build disables critical-CSS inlining because it relies on an inline `onload` handler, which this policy would block.
- **CORS.** Same origin only. Other origins must be listed in `Gateway:AllowedCorsOrigins`.

## 5. Secrets: never in the frontend

| Secret | Held by | Storage |
|---|---|---|
| `Jwt:SigningKey` | API, gateway | user-secrets (dev) / environment variables (prod) |
| `Gateway:SharedSecret` | API, gateway | same |
| `MLService:ApiKey` / `SAMPLESENSE_ML_API_KEY` | API, ML service | same |
| `Seed:AdminPassword` | API (first run only) | same |

- **The frontend holds no secrets.** The Angular app contains only `apiUrl: '/api'`. `environment.spec.ts` fails if anything credential-like is ever added.
- **Checked:** the production bundle was scanned and contains no key names or values.
- **The ML service is fail-closed:** it refuses protected calls when it has no key (503), its OpenAPI docs are off unless `SAMPLESENSE_ML_ENABLE_DOCS=true`, and bodies over 64 KB are rejected.

## 6. Protected endpoints: how this is tested

| Test | Proves |
|---|---|
| `RegistrationTests` (8) | Requests stay pending and can't sign in. Approval assigns the role. Rejected or pending accounts can't be switched on. Duplicate emails get the same reply. A role can't be self-assigned. |
| `SecurityTests.Only_login_registration_and_health_allow_anonymous_access` | A new anonymous endpoint fails the build until it's deliberately added to the allow-list. |
| `SecurityTests.Every_other_endpoint_rejects_requests_without_a_token` | Calls **every** route without a token and expects 401. |
| `SecurityTests.Forged_and_tampered_tokens_are_rejected` | Unsigned, altered and garbage tokens are rejected. |
| `SecurityTests.Invalid_*` | Unknown fields, numeric or undefined enums, bad codes and oversized page sizes return 400. |
| `GatewayTrustAndRateLimitTests` | Calling the API directly returns 403, and login throttling returns 429. |
| `SampleSense.Gateway.Tests` (13) | Covers: invalid, expired, wrong-key or wrong-audience tokens never reach the API; internal headers are stripped and replaced; no ML or Swagger routes; 413 for large bodies; security headers; 429s. |
| `ml-service/tests/test_prediction_api.py` | Covers: API key required; leakage fields rejected; docs not published; 413 for large bodies; tampered model refused. |

## 7. Production checklist (before deployment)

- [ ] Set every secret as an environment variable, each with a fresh random value of at least 32 bytes.
- [ ] Use HTTPS at the gateway, with a real certificate on Kestrel or a TLS-terminating load balancer. If you use a load balancer, add it to `Gateway:KnownProxies`.
- [ ] Publish only the gateway port. Keep the API, the ML service (`--host 127.0.0.1`, or an internal network) and SQL Server internal.
- [ ] Keep `Gateway:RequireGatewaySecret=true` (the default).
- [ ] Use a least-privilege SQL login for the API instead of Windows authentication.
- [ ] Rotate the seed admin password after first sign-in, and remove `Seed:*` settings.
- [ ] Set `AllowedHosts` to the public host name.
- [ ] Decide whether self-registration stays on (`Registration:Enabled`). If it does, check pending requests regularly.
