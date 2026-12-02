param(
    [Parameter(Mandatory=$true)][int]$CoordinatorId,
    [Parameter(Mandatory=$true)][string]$StatusPath,
    [Parameter(Mandatory=$true)][string]$ReleasePath
)
$ErrorActionPreference = 'Stop'
$restoreService = $false
try {
    $coordinator = Get-Process -Id $CoordinatorId -ErrorAction Stop
    $coordinatorStarted = $coordinator.StartTime
    $service = Get-Service -Name OVRService
    $restoreService = $service.Status -ne 'Stopped'
    if ($restoreService) { Stop-Service -Name OVRService }
    (Get-Service OVRService).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(25))
    Get-CimInstance Win32_Process -Filter "Name='OVRServer_x64.exe'" |
        Where-Object { $_.ExecutablePath -eq 'C:\Program Files\Meta Horizon\Support\oculus-runtime\OVRServer_x64.exe' } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    'ready' | Set-Content -LiteralPath $StatusPath -Encoding UTF8
    while (-not (Test-Path -LiteralPath $ReleasePath)) {
        $running = Get-Process -Id $CoordinatorId -ErrorAction SilentlyContinue
        if (-not $running -or $running.StartTime -ne $coordinatorStarted) { break }
        Start-Sleep -Seconds 2
    }
} catch {
    ('error: ' + $_.Exception.Message) | Set-Content -LiteralPath $StatusPath -Encoding UTF8
} finally {
    if ($restoreService) { Start-Service -Name OVRService }
}
