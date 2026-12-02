param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$questProjectRoot = Split-Path $PSScriptRoot -Parent
$status = & (Join-Path $PSScriptRoot 'Test-QuestLink.ps1') -PassThru
$status | Format-List
if ($CheckOnly) { return }
if (-not $status.PcPrerequisitesReady) {
    throw 'Finish Meta Horizon Link installation, select its OpenXR runtime in Settings > General, and start Link. See docs/quest-link-setup.md.'
}
$gamePath = Join-Path $questProjectRoot 'Builds/ConsoleGrip/FruitFlyParenting.exe'
$existingGames = Get-CimInstance Win32_Process -Filter "Name = 'FruitFlyParenting.exe'" | Where-Object {
    $_.ExecutablePath -and $_.ExecutablePath.StartsWith((Join-Path $questProjectRoot 'Builds') + '\', [StringComparison]::OrdinalIgnoreCase)
}
foreach ($existingGame in $existingGames) {
    $process = Get-Process -Id $existingGame.ProcessId -ErrorAction SilentlyContinue
    if ($process) {
        $null = $process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) { throw 'Close the existing game window, then run this script again.' }
    }
}
$logDirectory = Join-Path $questProjectRoot 'Logs'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
$gameLog = Join-Path $logDirectory ('quest-link-player-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') + '.log')
$gameArguments = '-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "{0}"' -f $gameLog
# Visible game window is intentional for this interactive launcher.
$player = Start-Process -FilePath $gamePath -WorkingDirectory (Split-Path $gamePath) -ArgumentList $gameArguments -PassThru
Write-Output "Game launched (PID $($player.Id)). Log: $gameLog"
Write-Output 'Headset tracking must still be checked in-game. If it opens in desktop mode, enter Quest Link in the headset and restart the game.'
