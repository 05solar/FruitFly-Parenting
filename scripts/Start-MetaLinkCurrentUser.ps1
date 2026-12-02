# Launches Meta Link as the current Windows user with ASCII profile aliases
# scoped to its child processes. No account, global environment, service startup
# type, installation files, or school policy is changed.
$ErrorActionPreference = 'Stop'
$runtimePath = 'C:\Program Files\Meta Horizon\Support\oculus-runtime\OVRServer_x64.exe'
$clientPath = 'C:\Program Files\Meta Horizon\Support\oculus-client\Client.exe'
$profilePath = $env:USERPROFILE
$stateDirectory = Join-Path $env:LOCALAPPDATA 'MetaLinkCurrentUser'
$aliasPath = 'C:\Users\Public\Documents\MetaLinkProfileAlias'
$statePath = Join-Path $stateDirectory 'state.json'
New-Item -ItemType Directory -Path $stateDirectory -Force | Out-Null
foreach ($executable in @($runtimePath, $clientPath)) {
    if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) { throw "Missing Meta executable: $executable" }
}
if (Test-Path -LiteralPath $aliasPath) {
    $alias = Get-Item -LiteralPath $aliasPath -Force
    if ($alias.LinkType -ne 'Junction' -or $alias.Target -notcontains $profilePath) {
        throw 'The profile alias belongs to a different account or is not a junction.'
    }
} else {
    New-Item -ItemType Junction -Path $aliasPath -Target $profilePath | Out-Null
}

# These assignments affect only this launcher and its children.
$env:USERPROFILE = $aliasPath
$env:APPDATA = Join-Path $aliasPath 'AppData\Roaming'
$env:LOCALAPPDATA = Join-Path $aliasPath 'AppData\Local'
$accountSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$mutex = New-Object Threading.Mutex($false, ('Local\MetaLinkCurrentUser-' + $accountSid))
$ownsMutex = $false
$runtime = $null
$releasePath = $null
$state = [ordered]@{ status='starting'; started=(Get-Date).ToString('o'); coordinatorId=$PID; runtimeId=$null; clientId=$null; alias=$aliasPath; error=$null }
function Save-State { $state | ConvertTo-Json | Set-Content -LiteralPath $statePath -Encoding UTF8 }
try {
    try { $ownsMutex = $mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $ownsMutex = $true }
    if (-not $ownsMutex) {
        Start-Process -FilePath $clientPath -WorkingDirectory (Split-Path $clientPath)
        exit
    }
    Save-State
    $sessionId = (Get-Process -Id $PID).SessionId
    Get-Process -Name Client -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -eq $sessionId -and $_.Path -eq $clientPath } |
        ForEach-Object {
            if ($_.MainWindowHandle -ne 0) { [void]$_.CloseMainWindow() }
            if (-not $_.WaitForExit(3000)) { Stop-Process -Id $_.Id -Force }
        }
    $runId = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $serviceStatusPath = Join-Path $stateDirectory ('service-' + $runId + '.txt')
    $releasePath = Join-Path $stateDirectory ('release-' + $runId + '.flag')
    $helperArguments = '-NoProfile -ExecutionPolicy Bypass -File "{0}" -CoordinatorId {1} -StatusPath "{2}" -ReleasePath "{3}"' -f (Join-Path $PSScriptRoot 'Watch-MetaLinkService.ps1'), $PID, $serviceStatusPath, $releasePath
    $helper = Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -ArgumentList $helperArguments -PassThru
    $deadline = (Get-Date).AddSeconds(40)
    while (-not (Test-Path -LiteralPath $serviceStatusPath)) {
        if ($helper.HasExited -or (Get-Date) -gt $deadline) { throw 'The service helper did not become ready.' }
        Start-Sleep -Milliseconds 500
    }
    $serviceStatus = (Get-Content -LiteralPath $serviceStatusPath -Raw).Trim()
    if ($serviceStatus -ne 'ready') { throw $serviceStatus }
    $runtime = Start-Process -FilePath $runtimePath -WorkingDirectory (Split-Path $runtimePath) -WindowStyle Hidden -RedirectStandardOutput (Join-Path $stateDirectory ('runtime-' + $runId + '.log')) -RedirectStandardError (Join-Path $stateDirectory ('runtime-' + $runId + '-error.log')) -PassThru
    $state.runtimeId = $runtime.Id
    Save-State
    if ($runtime.WaitForExit(8000)) { throw 'The Meta runtime exited during startup.' }
    # Visible client is the interactive application requested by the user.
    $client = Start-Process -FilePath $clientPath -WorkingDirectory (Split-Path $clientPath) -PassThru
    $state.clientId = $client.Id
    $state.status = 'running'
    Save-State
    while (-not $runtime.WaitForExit(10000)) {
        $state.lastChecked = (Get-Date).ToString('o')
        Save-State
    }
    $state.status = 'runtime_exited'
    Save-State
} catch {
    $state.status = 'failed'
    $state.error = $_.Exception.Message
    Save-State
    Add-Type -AssemblyName System.Windows.Forms
    [void][System.Windows.Forms.MessageBox]::Show($state.error, 'Meta Link launcher')
} finally {
    if ($ownsMutex) {
        if ($runtime -and -not $runtime.HasExited) { Stop-Process -Id $runtime.Id -ErrorAction SilentlyContinue }
        if ($releasePath) { 'release' | Set-Content -LiteralPath $releasePath -Encoding UTF8 }
        $mutex.ReleaseMutex()
    }
    $mutex.Dispose()
}
