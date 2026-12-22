param(
    [switch]$NoBrowser,
    [switch]$KeepAlive
)

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$RootDir     = Split-Path -Parent $PSScriptRoot
$LogDir      = Join-Path $RootDir ".logs"
$AiDir       = Join-Path $RootDir "ai-service"
$BackendDir  = Join-Path $RootDir "backend\RestaurantAI.Api"
$FrontendDir = Join-Path $RootDir "frontend"

if (-not (Test-Path $LogDir)) {
    New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
}

function Test-HttpOk([string]$Url, [int]$TimeoutSec = 3) {
    try {
        $resp = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec $TimeoutSec -ErrorAction Stop
        return ($resp.StatusCode -ge 200 -and $resp.StatusCode -lt 400)
    } catch {
        return $false
    }
}

function Wait-HttpOk([string]$Url, [int]$MaxWaitSec, [string]$Label) {
    $deadline = (Get-Date).AddSeconds($MaxWaitSec)
    while ((Get-Date) -lt $deadline) {
        if (Test-HttpOk $Url 2) {
            Write-Host "  [OK] $Label đã sẵn sàng ($Url)" -ForegroundColor Green
            return $true
        }
        Start-Sleep -Milliseconds 800
    }
    Write-Host "  [WARN] $Label chưa phản hồi sau ${MaxWaitSec}s. Xem log tại $LogDir" -ForegroundColor Yellow
    return $false
}

function Resolve-DotnetExe {
    $cmd = Get-Command "dotnet" -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        (Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"),
        "C:\Program Files\dotnet\dotnet.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    throw "Không tìm thấy .NET 8 SDK (dotnet.exe)."
}

function Ensure-AiService {
    if (Test-HttpOk "http://127.0.0.1:8000/health") {
        return $true
    }
    $aiEnv = Join-Path $AiDir ".env"
    $aiEnvExample = Join-Path $AiDir ".env.example"
    if ((-not (Test-Path $aiEnv)) -and (Test-Path $aiEnvExample)) {
        Copy-Item $aiEnvExample $aiEnv
    }

    $venvPython = Join-Path $AiDir ".venv\Scripts\python.exe"
    $pyExe = if (Test-Path $venvPython) { $venvPython } else { "python" }
    $aiOut = Join-Path $LogDir "ai-service.out.log"
    $aiErr = Join-Path $LogDir "ai-service.err.log"

    Start-Process -FilePath $pyExe `
        -ArgumentList "-m uvicorn app.main:app --host 127.0.0.1 --port 8000" `
        -WorkingDirectory $AiDir `
        -WindowStyle Hidden `
        -RedirectStandardOutput $aiOut `
        -RedirectStandardError $aiErr | Out-Null

    return (Wait-HttpOk "http://127.0.0.1:8000/health" 45 "AI Service")
}

function Ensure-BackendApi {
    if (Test-HttpOk "http://localhost:5050/health") {
        return $true
    }
    $dotnetExe = Resolve-DotnetExe
    $env:DOTNET_ROOT = Split-Path -Parent $dotnetExe
    $dllPath = Join-Path $BackendDir "bin\Debug\net8.0\RestaurantAI.Api.dll"

    if (-not (Test-Path $dllPath)) {
        Write-Host "  Đang build Backend lần đầu..." -ForegroundColor Yellow
        Push-Location $BackendDir
        try { & $dotnetExe build --nologo | Out-Null } finally { Pop-Location }
    }

    $apiOut = Join-Path $LogDir "backend.out.log"
    $apiErr = Join-Path $LogDir "backend.err.log"
    Start-Process -FilePath $dotnetExe `
        -ArgumentList "run --no-build --urls http://localhost:5050" `
        -WorkingDirectory $BackendDir `
        -WindowStyle Hidden `
        -RedirectStandardOutput $apiOut `
        -RedirectStandardError $apiErr | Out-Null

    return (Wait-HttpOk "http://localhost:5050/health" 35 "Backend API")
}

function Ensure-FrontendWeb {
    if (Test-HttpOk "http://localhost:5173/portal") {
        return $true
    }
    $nodeModules = Join-Path $FrontendDir "node_modules"
    if (-not (Test-Path $nodeModules)) {
        Write-Host "  Đang cài đặt thư viện Frontend (npm install)..." -ForegroundColor Yellow
        Push-Location $FrontendDir
        try { & cmd.exe /c "npm install" | Out-Null } finally { Pop-Location }
    }

    $feOut = Join-Path $LogDir "frontend.out.log"
    $feErr = Join-Path $LogDir "frontend.err.log"
    Start-Process -FilePath "cmd.exe" `
        -ArgumentList "/c npm run dev -- --port 5173 --strictPort" `
        -WorkingDirectory $FrontendDir `
        -WindowStyle Hidden `
        -RedirectStandardOutput $feOut `
        -RedirectStandardError $feErr | Out-Null

    return (Wait-HttpOk "http://localhost:5173/portal" 25 "Frontend Web")
}

Write-Host ""
Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  NHÀ HÀNG SEN VIỆT — KHỞI ĐỘNG HỆ THỐNG RESTAURANT AI      " -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

# 1. Kiểm tra SQL Server
Write-Host "[1/4] Kiểm tra SQL Server (RestaurantAIReviewDB)..." -ForegroundColor White
$sqlSvc = Get-Service -Name "MSSQLSERVER" -ErrorAction SilentlyContinue
if ($sqlSvc -and $sqlSvc.Status -ne "Running") {
    Write-Host "  Đang bật dịch vụ MSSQLSERVER..." -ForegroundColor Yellow
    Start-Service -Name "MSSQLSERVER" -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 3
}
$sqlCmd = Get-Command "sqlcmd" -ErrorAction SilentlyContinue
if ($sqlCmd) {
    & sqlcmd -S localhost -E -d RestaurantAIReviewDB -I -f 65001 -Q "SET NOCOUNT ON; SELECT 1;" -b *> $null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  [OK] SQL Server kết nối thành công (RestaurantAIReviewDB)" -ForegroundColor Green
    } else {
        Write-Host "  [WARN] Chưa kết nối được DB RestaurantAIReviewDB — kiểm tra SQL Server." -ForegroundColor Yellow
    }
}

# 2. AI Service
Write-Host "[2/4] Kiểm tra AI Service (FastAPI - port 8000)..." -ForegroundColor White
if (Test-HttpOk "http://127.0.0.1:8000/health") {
    Write-Host "  [OK] AI Service đang chạy sẵn (http://127.0.0.1:8000)" -ForegroundColor Green
} else {
    Ensure-AiService | Out-Null
}

# 3. Backend API
Write-Host "[3/4] Kiểm tra Backend API (ASP.NET Core 8 - port 5050)..." -ForegroundColor White
if (Test-HttpOk "http://localhost:5050/health") {
    Write-Host "  [OK] Backend API đang chạy sẵn (http://localhost:5050)" -ForegroundColor Green
} else {
    Ensure-BackendApi | Out-Null
}

# 4. Frontend Web
Write-Host "[4/4] Kiểm tra Frontend Web (Vue 3 - port 5173)..." -ForegroundColor White
if (Test-HttpOk "http://localhost:5173/portal") {
    Write-Host "  [OK] Frontend Web đang chạy sẵn (http://localhost:5173)" -ForegroundColor Green
} else {
    Ensure-FrontendWeb | Out-Null
}

Write-Host ""
Write-Host "============================================================" -ForegroundColor Green
Write-Host "  HỆ THỐNG ĐÃ SẴN SÀNG HOẠT ĐỘNG!                           " -ForegroundColor Green
Write-Host "  • Cổng Khách hàng : http://localhost:5173/portal          " -ForegroundColor White
Write-Host "  • Đăng nhập Quản lý: http://localhost:5173/login          " -ForegroundColor White
Write-Host "  • Swagger API     : http://localhost:5050/swagger         " -ForegroundColor White
Write-Host "  • AI Service Docs : http://127.0.0.1:8000/docs            " -ForegroundColor White
Write-Host "------------------------------------------------------------" -ForegroundColor DarkGray
Write-Host "  Tài khoản: admin/Admin@123 | manager1/Manager@123 | lethaovy/Customer@123" -ForegroundColor Yellow
Write-Host "============================================================" -ForegroundColor Green

if (-not $NoBrowser) {
    Start-Process "http://localhost:5173/portal" | Out-Null
}

if ($KeepAlive) {
    Write-Host "[AUTO-GUARD] Đang giám sát ngầm 3 dịch vụ (tự bật lại nếu bị tắt)..." -ForegroundColor DarkCyan
    while ($true) {
        Start-Sleep -Seconds 12
        if (-not (Test-HttpOk "http://127.0.0.1:8000/health")) { Ensure-AiService | Out-Null }
        if (-not (Test-HttpOk "http://localhost:5050/health")) { Ensure-BackendApi | Out-Null }
        if (-not (Test-HttpOk "http://localhost:5173/portal")) { Ensure-FrontendWeb | Out-Null }
    }
}
