<#
.SYNOPSIS
    Entity Framework migration helper for PantauLead API (Windows PowerShell)
.DESCRIPTION
    Generates a new EF Core migration, then rebuilds and restarts the Docker API container.
    Usage: .\migrate.ps1 AddCrmEntities
.PARAMETER MigrationName
    The name of the migration to generate (e.g. AddCustomerTable)
#>

param(
    [Parameter(Mandatory = $true)]
    [string]$MigrationName
)

$ErrorActionPreference = "Stop"

# Load .env from repo root
$envFile = "..\.env"
if (Test-Path $envFile) {
    Write-Host "==> Loading $envFile" -ForegroundColor Cyan
    Get-Content $envFile | ForEach-Object {
        if ($_ -match "^\s*([^#=]+)=(.*)$") {
            [Environment]::SetEnvironmentVariable($matches[1].Trim(), $matches[2].Trim())
        }
    }
} else {
    Write-Host "ERROR: .env file not found. Copy .env.example to .env and fill in values." -ForegroundColor Red
    exit 1
}

$dbName = [Environment]::GetEnvironmentVariable("DB_NAME")
$dbUser = [Environment]::GetEnvironmentVariable("DB_USER")
$dbPass = [Environment]::GetEnvironmentVariable("DB_PASSWORD")

Write-Host "==> DB_NAME=$dbName DB_USER=$dbUser" -ForegroundColor Cyan

if ([string]::IsNullOrEmpty($dbName) -or [string]::IsNullOrEmpty($dbUser) -or [string]::IsNullOrEmpty($dbPass)) {
    Write-Host "ERROR: DB_NAME, DB_USER, or DB_PASSWORD is empty in .env" -ForegroundColor Red
    exit 1
}

Write-Host "==> Generating migration: $MigrationName" -ForegroundColor Cyan

$connString = "Host=localhost;Database=$dbName;Username=$dbUser;Password=$dbPass"
$env:ConnectionStrings__DefaultConnection = $connString

dotnet ef migrations add $MigrationName `
    --project src/PantauLead.Infrastructure `
    --startup-project src/PantauLead.API `
    --output-dir Persistence/Migrations

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: dotnet ef migrations add failed." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "==> Migration generated. Rebuilding API container..." -ForegroundColor Cyan
docker compose build api

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: docker compose build api failed." -ForegroundColor Red
    exit 1
}

Write-Host "==> Restarting API container..." -ForegroundColor Cyan
docker compose up -d api

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: docker compose up api failed." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "==> Done! Migration '$MigrationName' applied." -ForegroundColor Green