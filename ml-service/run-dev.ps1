# Starts the SampleSense ML service for local development.
# The API key is read from the ASP.NET Core API's user-secrets (MLService:ApiKey), so the backend and this service
# always share the same key. The key is never printed or written to disk.
#
# Usage (from any folder):   powershell -ExecutionPolicy Bypass -File D:\SampleSense\ml-service\run-dev.ps1
# Stop with Ctrl+C.

$ErrorActionPreference = 'Stop'
$mlDir = $PSScriptRoot
$root = Split-Path $mlDir -Parent
$python = Join-Path $root '.venv\Scripts\python.exe'
$apiProject = Join-Path $root 'backend\SampleSense.API'

if (-not (Test-Path $python)) { throw "Python virtual environment not found at $python. See README.md (First-time setup)." }
if (-not (Test-Path (Join-Path $mlDir 'models\model.joblib'))) { throw 'No trained model. Run: .venv\Scripts\python.exe ml-service\src\training\train_model.py' }

$line = dotnet user-secrets list --project $apiProject | Where-Object { $_ -like 'MLService:ApiKey = *' }
if (-not $line) { throw "MLService:ApiKey is not set. Run: dotnet user-secrets set `"MLService:ApiKey`" `"<random key>`" --project $apiProject" }
$env:SAMPLESENSE_ML_API_KEY = ($line -split ' = ', 2)[1]

Write-Host 'SampleSense ML service: http://127.0.0.1:8000 (internal only; health: /health). Press Ctrl+C to stop.'
Set-Location $mlDir
try {
    & $python -m uvicorn app.main:app --host 127.0.0.1 --port 8000
}
finally {
    Remove-Item Env:SAMPLESENSE_ML_API_KEY -ErrorAction SilentlyContinue
}
