[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ports = @(8000, 5050, 5173)

Write-Host "Đang dừng các dịch vụ RestaurantAI (ports: 8000, 5050, 5173)..." -ForegroundColor Cyan
foreach ($p in $ports) {
    $conns = Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue
    if ($conns) {
        $pids = $conns | Select-Object -ExpandProperty OwningProcess -Unique
        foreach ($procId in $pids) {
            if ($procId -gt 4) {
                $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
                $name = if ($proc) { $proc.ProcessName } else { "PID $procId" }
                Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
                Write-Host "  [STOPPED] Port $p ($name - PID $procId)" -ForegroundColor Yellow
            }
        }
    } else {
        Write-Host "  [IDLE] Port $p không có tiến trình nào đang chạy" -ForegroundColor DarkGray
    }
}
Write-Host "Đã dừng toàn bộ hệ thống." -ForegroundColor Green
