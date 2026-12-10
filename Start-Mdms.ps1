$ErrorActionPreference = 'Stop'

$backend = Join-Path (Split-Path -Parent $PSScriptRoot) 'MDMS-Backend'

docker compose --project-directory $backend up --build -d --wait --wait-timeout 300 mdms-api mdms-worker mdms-web
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

docker compose --project-directory $PSScriptRoot up --build -d --wait --wait-timeout 300 mdms-razor
exit $LASTEXITCODE
