param([switch]$PassThru)
$ErrorActionPreference = 'Stop'
$questProjectRoot = Split-Path $PSScriptRoot -Parent
$runtimeKey = 'HKLM:\SOFTWARE\Khronos\OpenXR\1'
$registeredRuntime = if (Test-Path $runtimeKey) { (Get-ItemProperty $runtimeKey -ErrorAction SilentlyContinue).ActiveRuntime }
$effectiveRuntime = if ($env:XR_RUNTIME_JSON) { $env:XR_RUNTIME_JSON } else { $registeredRuntime }
$runtimeExists = $effectiveRuntime -and (Test-Path -LiteralPath $effectiveRuntime)
$metaRuntime = $runtimeExists -and $effectiveRuntime -match '(?i)oculus|meta'
$linkService = Get-Service -Name OVRService -ErrorAction SilentlyContinue
$gamePath = Join-Path $questProjectRoot 'Builds/ConsoleGrip/FruitFlyParenting.exe'
$status = [PSCustomObject]@{
    Headset = 'Meta Quest 3 (user confirmed)'
    Mode = 'Windows PC / Quest Link'
    ActiveRuntime = $effectiveRuntime
    RuntimeFileExists = [bool]$runtimeExists
    MetaRuntimeSelected = [bool]$metaRuntime
    LinkService = if ($linkService) { $linkService.Status.ToString() } else { 'Not installed' }
    GameExists = (Test-Path -LiteralPath $gamePath)
    PcPrerequisitesReady = [bool]($metaRuntime -and $linkService -and $linkService.Status -eq 'Running' -and (Test-Path -LiteralPath $gamePath))
    HeadsetConnection = 'Not verified: launch Quest Link inside the headset before starting the game.'
}
if ($PassThru) { return $status }
$status | Format-List

