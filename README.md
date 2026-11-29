# SampleSense: Hemolysis Risk Analysis

SampleSense is a full-stack laboratory application. It manages specimens, records hemolysis results, and reports **rule-derived** threshold exceedances, **verified** laboratory outcomes and **ML-predicted** collection-time risk. These three are always kept separate.

```
Angular ──/api──▶ Gateway (5000, public) ──▶ ASP.NET Core API (5253, internal) ──▶ SQL Server (SampleSense)
                                                       └──X-API-Key──▶ Python FastAPI ML service (8000, internal)
```

The browser talks only to the gateway. The gateway checks the token, rate-limits and forwards `/api` to the API, and it has no route to the ML service. The API refuses requests that did not come through the gateway. See `docs/security.md`.

## Prerequisites

- .NET 9 SDK and the `dotnet-ef` tool
- SQL Server (local default instance, Windows authentication)
- Node.js ≥ 22.12 (for Angular 21)
- Python 3.14, with a virtual environment in `.venv`

## First-time setup

```powershell
# Python
.venv\Scripts\pip install -r ml-service\requirements.txt

# Database
cd backend
dotnet ef database update -p SampleSense.Infrastructure -s SampleSense.API

# Secrets (user-secrets, never in appsettings): set these once
dotnet user-secrets set "Jwt:SigningKey" "<random 48+ byte string>" --project SampleSense.API
dotnet user-secrets set "Seed:AdminEmail" "admin@samplesense.local" --project SampleSense.API
dotnet user-secrets set "Seed:AdminPassword" "<strong password>" --project SampleSense.API
dotnet user-secrets set "MLService:ApiKey" "<random key>" --project SampleSense.API
dotnet user-secrets set "Gateway:SharedSecret" "<random 32+ byte string>" --project SampleSense.API

# Gateway: the same JWT signing key and gateway secret as the API
dotnet user-secrets set "Jwt:SigningKey" "<same as API>" --project SampleSense.Gateway
dotnet user-secrets set "Gateway:SharedSecret" "<same as API>" --project SampleSense.Gateway

# Frontend
cd ..\frontend\samplesense-ui
npm install
```

## Data and model

```powershell
.venv\Scripts\python.exe ml-service\src\preprocessing\clean_data.py   # raw -> dataset/processed
.venv\Scripts\python.exe ml-service\src\training\train_model.py       # -> ml-service/models
```

Then, as Admin, open **Administration → Dataset imports → Import**. Next, open **Administration → ML models**: click **Register served model**, review its metrics, and click **Activate**.

## Run (four terminals)

```powershell
# 1. ML service (reads the API key from the API user-secrets; Ctrl+C to stop)
powershell -ExecutionPolicy Bypass -File ml-service\run-dev.ps1

# 2. API (internal; requests must come through the gateway)
cd backend; dotnet run --project SampleSense.API --launch-profile http

# 3. Gateway (the public entry point)
cd backend; dotnet run --project SampleSense.Gateway --launch-profile http

# 4. UI with live reload: http://localhost:4200 (ng serve proxies /api to the gateway)
cd frontend\samplesense-ui; npm start
```

To run like production without `ng serve`, run `npx ng build` and then start the gateway with `$env:Gateway__SpaRoot = "D:\SampleSense\frontend\samplesense-ui\dist\samplesense-ui\browser"`. The app is then served at http://localhost:5000.

Swagger (http://localhost:5253/swagger) still loads in Development. Its "Try it out" calls go to the API directly, so they get 403. To use them locally, run `dotnet user-secrets set "Gateway:RequireGatewaySecret" "false" --project SampleSense.API` and remove that setting afterwards.

To see the stored secrets, run `dotnet user-secrets list --project backend\SampleSense.API`.

## Tests

| Part | Command | Notes |
|---|---|---|
| Backend and gateway (xUnit) | `cd backend; dotnet test` | 71 API tests (integration tests create and drop a temporary SQL Server database) and 13 gateway tests |
| Frontend (Vitest) | `cd D:\SampleSense\frontend\samplesense-ui; npx ng test --watch=false` | Run from an upper-case `D:\` path; Vitest fails to start from `d:\` |
| Python (pytest) | `cd ml-service; ..\.venv\Scripts\python.exe -m pytest` | |
| Database constraints | `sqlcmd -S localhost -d SampleSense -E -C -i database\tests\constraint_smoke_test.sql` | |

## Documentation

- `dataset/README.md`: dataset, data-quality issues and the agreed target definition
- `docs/database-design.md`: schema and constraints
- `docs/ml-documentation.md`: model, evaluation and honest limitations
- `docs/security.md`: authentication, validation, rate limits, gateway, secrets and the production checklist
