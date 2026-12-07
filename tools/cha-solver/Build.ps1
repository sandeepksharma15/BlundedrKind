[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $AndroidNdkRoot,
    [string] $CargoPath = 'cargo'
)

$ErrorActionPreference = 'Stop'
$toolchain = '+1.85.0-x86_64-pc-windows-gnu'
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$artifacts = Join-Path $PSScriptRoot '../../artifacts/cha-solver'
$buildPath = Join-Path $artifacts 'build'
$clang = Join-Path $AndroidNdkRoot 'toolchains/llvm/prebuilt/windows-x86_64/bin/clang.exe'
if (!(Test-Path -LiteralPath $clang -PathType Leaf))
{
    throw "Android NDK clang was not found at $clang."
}

$env:CARGO_TARGET_X86_64_LINUX_ANDROID_LINKER = $clang
$env:CARGO_TARGET_AARCH64_LINUX_ANDROID_LINKER = $clang
$env:CARGO_TARGET_X86_64_LINUX_ANDROID_RUSTFLAGS = '-Clink-arg=--target=x86_64-linux-android24'
$env:CARGO_TARGET_AARCH64_LINUX_ANDROID_RUSTFLAGS = '-Clink-arg=--target=aarch64-linux-android24'

$targets = @(
    @{ Target = 'x86_64-pc-windows-gnu'; Output = 'win-x64'; Library = 'blunderkind_cha.dll' }
    @{ Target = 'x86_64-linux-android'; Output = 'x86_64'; Library = 'libblunderkind_cha.so' }
    @{ Target = 'aarch64-linux-android'; Output = 'arm64-v8a'; Library = 'libblunderkind_cha.so' }
)

foreach ($target in $targets)
{
    & $CargoPath $toolchain build --locked --release --manifest-path $manifest --target-dir $buildPath --target $target.Target
    if ($LASTEXITCODE -ne 0)
    {
        throw "CHA-Solver build failed for $($target.Target)."
    }
}

$metadata = & $CargoPath $toolchain metadata --locked --manifest-path $manifest --format-version 1
if ($LASTEXITCODE -ne 0)
{
    throw 'Cargo could not resolve CHA-Solver license metadata.'
}

$notices = foreach ($package in ($metadata | ConvertFrom-Json).packages | Where-Object source | Sort-Object name)
{
    "$($package.name) $($package.version) ($($package.license))"
    $crate = Split-Path -Parent $package.manifest_path
    Get-ChildItem -LiteralPath $crate -File |
        Where-Object Name -Match '^(LICENSE|COPYING|COPYRIGHT|NOTICE)' |
        ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }
    ''
}

$notices | Set-Content -LiteralPath (Join-Path $artifacts 'LICENSES.txt') -Encoding utf8
foreach ($target in $targets)
{
    $destination = Join-Path $artifacts $target.Output
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    $library = Join-Path $buildPath "$($target.Target)/release/$($target.Library)"
    Copy-Item -LiteralPath $library -Destination $destination
}
