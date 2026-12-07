[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $Serial,
    [string] $Apk,
    [string] $AdbPath = 'adb',
    [switch] $RequirePhysicalArm64
)

$ErrorActionPreference = 'Stop'
$package = 'org.blunderkind.app'

function Invoke-Device([string[]] $DeviceArguments)
{
    $lines = & $AdbPath -s $Serial @DeviceArguments
    if ($LASTEXITCODE -ne 0)
    {
        throw "ADB $($DeviceArguments[0]) failed for $Serial with exit code $LASTEXITCODE."
    }

    $lines
}

$state = Invoke-Device @('get-state')
if ($state -ne 'device')
{
    throw "ADB did not report an authorized device at $Serial."
}

$abi = Invoke-Device @('shell', 'getprop', 'ro.product.cpu.abi')
$virtual = $Serial -like 'emulator-*' -or (Invoke-Device @('shell', 'getprop', 'ro.kernel.qemu')) -eq '1'
$pageSize = Invoke-Device @('shell', 'getconf', 'PAGE_SIZE')
$api = Invoke-Device @('shell', 'getprop', 'ro.build.version.sdk')
if ([int]$api -lt 29 -or $abi -notin 'arm64-v8a', 'x86_64')
{
    throw "The combined package needs Android API 29 or later and a supported ABI. Found API $api, ABI $abi."
}
if ($RequirePhysicalArm64 -and ($virtual -or $abi -ne 'arm64-v8a'))
{
    throw "$Serial is not a physical ARM64 Android target."
}

"Device $Serial, API $api, ABI $abi, page size $pageSize, emulator $virtual"
if ($Apk)
{
    $apkPath = (Resolve-Path -LiteralPath $Apk).Path
    $result = Invoke-Device @('install', '-r', $apkPath)
    $result
    if ($result -notcontains 'Success')
    {
        throw "Installation did not report success on $Serial."
    }
}

$component = (Invoke-Device @('shell', 'cmd', 'package', 'resolve-activity', '--brief', $package) | Select-Object -Last 1).Trim()
if (!$component.StartsWith("$package/", [StringComparison]::Ordinal))
{
    throw "Could not find the installed BlunderKind activity on $Serial."
}

$null = Invoke-Device @('shell', 'am', 'force-stop', $package)
Invoke-Device @('shell', 'am', 'start', '-W', '-n', $component,
    '--ez', 'stockfishSmoke', 'true', '--ez', 'adjudicationSmoke', 'true')
$appProcess = Invoke-Device @('shell', 'pidof', $package)

for ($attempt = 0; $attempt -lt 25; $attempt++)
{
    $log = Invoke-Device @('logcat', '-d', "--pid=$appProcess", '-s',
        'BlunderKind.Stockfish:V', 'BlunderKind.Adjudication:V', '*:S')
    if ($log -match 'FAIL:')
    {
        $log
        throw "A packaged component failed on $Serial."
    }

    if (($log -match 'BlunderKind.Stockfish: PASS:') -and ($log -match 'BlunderKind.Adjudication: PASS:'))
    {
        $log
        return
    }

    Start-Sleep -Seconds 1
}

$log
throw "The installed package did not report success for both components on $Serial."
