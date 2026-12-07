[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $StockfishWindowsArchive,
    [Parameter(Mandatory)][string] $StockfishSourceArchive,
    [Parameter(Mandatory)][string] $StockfishNetwork,
    [Parameter(Mandatory)][string] $StockfishAndroidRoot,
    [string] $BerserkBundleRoot,
    [string] $ChaSolverRoot = (Join-Path $PSScriptRoot '../../artifacts/cha-solver'),
    [string] $OutputDirectory = (Join-Path $PSScriptRoot '../../artifacts/m1-packaging/packages')
)

$ErrorActionPreference = 'Stop'

function Assert-FileHash([string] $Path, [string] $Expected)
{
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Expected)
    {
        throw "SHA-256 mismatch for $Path."
    }
}

function Invoke-DotNet([string[]] $BuildArguments)
{
    & dotnet @BuildArguments
    if ($LASTEXITCODE -ne 0)
    {
        throw "dotnet $($BuildArguments[0]) failed with exit code $LASTEXITCODE."
    }
}

$StockfishWindowsArchive = (Resolve-Path -LiteralPath $StockfishWindowsArchive).Path
$StockfishSourceArchive = (Resolve-Path -LiteralPath $StockfishSourceArchive).Path
$StockfishNetwork = (Resolve-Path -LiteralPath $StockfishNetwork).Path
$StockfishAndroidRoot = (Resolve-Path -LiteralPath $StockfishAndroidRoot).Path
$ChaSolverRoot = (Resolve-Path -LiteralPath $ChaSolverRoot).Path
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path

Assert-FileHash $StockfishWindowsArchive '3c8bf1f9ea66a09350a40df4f632288285ac206d99f33ab5842c408fc30b48a7'
Assert-FileHash $StockfishSourceArchive '519b653d0d1ffb96531d982ccbe5c6a19425e8388e0e3c2f70f34b424ab32d76'
Assert-FileHash $StockfishNetwork '1a298aa575a085434d29027978dc36867fe9c5bcea9376654b7a8eba1e52dfc2'
foreach ($required in 'win-x64/blunderkind_cha.dll', 'x86_64/libblunderkind_cha.so', 'arm64-v8a/libblunderkind_cha.so', 'LICENSES.txt')
{
    if (!(Test-Path -LiteralPath (Join-Path $ChaSolverRoot $required) -PathType Leaf))
    {
        throw "CHA-Solver input is missing $required. Run tools/cha-solver/Build.ps1 first."
    }
}

$output = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
$staging = (New-Item -ItemType Directory -Path (Join-Path $output ('build-' + [guid]::NewGuid().ToString('N')))).FullName
$stockfish = Join-Path $staging 'stockfish'
$upstream = Join-Path $staging 'upstream-win'
$source = Join-Path $staging 'source'
New-Item -ItemType Directory -Path (Join-Path $stockfish 'win-x64'), $source | Out-Null
foreach ($abi in 'x86_64', 'arm64-v8a')
{
    $binary = Join-Path $StockfishAndroidRoot "$abi/libstockfish.so"
    $destination = (New-Item -ItemType Directory -Path (Join-Path $stockfish $abi)).FullName
    Copy-Item -LiteralPath $binary -Destination $destination
}
Expand-Archive -LiteralPath $StockfishWindowsArchive -DestinationPath $upstream
Copy-Item -LiteralPath (Join-Path $upstream 'stockfish/stockfish-windows-x86-64-universal.exe') -Destination (Join-Path $stockfish 'win-x64/stockfish.exe')
Copy-Item -LiteralPath (Join-Path $upstream 'stockfish/Copying.txt') -Destination (Join-Path $stockfish 'STOCKFISH-COPYING.txt')
Copy-Item -LiteralPath $StockfishSourceArchive -Destination (Join-Path $source 'Stockfish-sf_19.tar.gz')
Copy-Item -LiteralPath $StockfishNetwork -Destination (Join-Path $source 'nn-1a298aa575a0.nnue')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-StockfishAndroid.sh') -Destination $source

@(
    'Stockfish 19 is licensed under GPL version 3. See STOCKFISH-COPYING.txt.'
    'Upstream release: https://github.com/official-stockfish/Stockfish/releases/tag/sf_19'
    'Source revision: edb0d9db6731067ec50ce619ff372b463bc4dd5d'
    'The Windows x64 executable is the upstream universal release binary.'
    'The Android builds use the unmodified source, embedded nn-1a298aa575a0.nnue,'
    'and the 16 KB-aligned build recipe in Build-StockfishAndroid.sh.'
    'The matching source, network and Android build script are in the companion'
    'Stockfish-19-corresponding-source.zip. Build Android from that archive on a'
    'Linux x64 host with NDK r27c and GNU make.'
    ''
    'bash Build-StockfishAndroid.sh Stockfish-sf_19.tar.gz /path/to/android-ndk-r27c ./out nn-1a298aa575a0.nnue'
    ''
    'The upstream Windows recipe is in the source archive under .github/workflows.'
) | Set-Content -LiteralPath (Join-Path $stockfish 'STOCKFISH-SOURCE.txt') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $stockfish 'STOCKFISH-SOURCE.txt'), (Join-Path $stockfish 'STOCKFISH-COPYING.txt') -Destination $source

$shared = @("-p:StockfishBundleRoot=$stockfish", "-p:ChaSolverRoot=$ChaSolverRoot")
$berserkSourceZip = $null
if ($BerserkBundleRoot)
{
    $BerserkBundleRoot = (Resolve-Path -LiteralPath $BerserkBundleRoot).Path
    Assert-FileHash (Join-Path $BerserkBundleRoot 'win-x64/berserk.exe') '84572e3f3c8fb345aebdc63a7658508edce16a6b5d4d144e5bd3d1bfdb909dbe'
    Assert-FileHash (Join-Path $BerserkBundleRoot 'berserk-14-source.tar.gz') '3031835f691cf6f42e31c4f385563ac44649ca1dc44e0b86459de8ebef9e1b2d'
    Assert-FileHash (Join-Path $BerserkBundleRoot 'berserk-9b84c340af7e.nn') '9b84c340af7e45f6e07f0046235ccb327f4ae0840c8ee2c4b97b99121e5c5084'
    $berserkSource = @('berserk-14-source.tar.gz', 'berserk-9b84c340af7e.nn', 'BERSERK-COPYING.txt', 'BERSERK-SOURCE.txt') |
        ForEach-Object { Join-Path $BerserkBundleRoot $_ }
    $berserkSource += Join-Path $PSScriptRoot 'Build-BerserkAndroid.sh'
    $berserkSourceZip = Join-Path $output 'Berserk-14-corresponding-source.zip'
    Compress-Archive -LiteralPath $berserkSource -DestinationPath $berserkSourceZip -Force
    $shared += "-p:BerserkBundleRoot=$BerserkBundleRoot"
}
$desktop = Join-Path $staging 'windows'
$debug = Join-Path $staging 'android-debug'
$release = Join-Path $staging 'android-release'
Push-Location $repository
try
{
    Invoke-DotNet (@('publish', 'src/BlunderKind.Desktop/BlunderKind.Desktop.csproj',
        '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-o', $desktop) + $shared)
    Invoke-DotNet (@('build', 'src/BlunderKind.Android/BlunderKind.Android.csproj',
        '-c', 'Debug', '--artifacts-path', $debug) + $shared)
    Invoke-DotNet (@('build', 'src/BlunderKind.Android/BlunderKind.Android.csproj',
        '-c', 'Release', '--artifacts-path', $release, '-p:AndroidPackageFormats=aab',
        '-p:EnablePackagingDiagnostics=true') + $shared)
}
finally
{
    Pop-Location
}

$apk = @(Get-ChildItem -LiteralPath (Join-Path $debug 'bin/BlunderKind.Android') -Recurse -Filter 'org.blunderkind.app-Signed.apk')
$aab = @(Get-ChildItem -LiteralPath (Join-Path $release 'bin/BlunderKind.Android') -Recurse -Filter 'org.blunderkind.app-Signed.aab')
if ($apk.Count -ne 1 -or $aab.Count -ne 1)
{
    throw 'Expected one signed debug APK and one locally signed Release AAB.'
}

$desktopZip = Join-Path $output 'BlunderKind-Windows-x64-local.zip'
$debugApk = Join-Path $output 'BlunderKind-Android-debug.apk'
$releaseAab = Join-Path $output 'BlunderKind-Android-local.aab'
$sourceZip = Join-Path $output 'Stockfish-19-corresponding-source.zip'
Compress-Archive -Path (Join-Path $desktop '*') -DestinationPath $desktopZip -Force
Compress-Archive -Path (Join-Path $source '*') -DestinationPath $sourceZip -Force
Copy-Item -LiteralPath $apk[0].FullName -Destination $debugApk -Force
Copy-Item -LiteralPath $aab[0].FullName -Destination $releaseAab -Force

@($desktopZip, $debugApk, $releaseAab, $sourceZip, $berserkSourceZip) | Where-Object { $_ } | ForEach-Object {
    $hash = Get-FileHash -LiteralPath $_ -Algorithm SHA256
    "$($hash.Hash.ToLowerInvariant())  $(Split-Path $_ -Leaf)"
} | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ascii

$nativeFiles = @(
    (Join-Path $stockfish 'win-x64/stockfish.exe')
    (Join-Path $stockfish 'x86_64/libstockfish.so')
    (Join-Path $stockfish 'arm64-v8a/libstockfish.so')
    (Join-Path $ChaSolverRoot 'win-x64/blunderkind_cha.dll')
    (Join-Path $ChaSolverRoot 'x86_64/libblunderkind_cha.so')
    (Join-Path $ChaSolverRoot 'arm64-v8a/libblunderkind_cha.so')
)
if ($BerserkBundleRoot)
{
    $nativeFiles += @('win-x64/berserk.exe', 'x86_64/libberserk.so', 'arm64-v8a/libberserk.so') |
        ForEach-Object { Join-Path $BerserkBundleRoot $_ }
}
$nativeFiles | ForEach-Object {
    $hash = Get-FileHash -LiteralPath $_ -Algorithm SHA256
    $file = Get-Item -LiteralPath $_
    "$($hash.Hash.ToLowerInvariant())  $($file.Directory.Name)/$($file.Name)  ($($file.Length) bytes)"
} | Set-Content -LiteralPath (Join-Path $output 'Native-SHA256SUMS.txt') -Encoding ascii

Write-Output "Local packages are in $output"
