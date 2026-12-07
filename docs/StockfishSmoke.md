# Stockfish M0 smoke test

The diagnostic starts Stockfish 19 as a child process with redirected UCI streams. It waits for `uciok` and `readyok`, verifies a legal White move at depth 6, waits for a depth update from an infinite search, then cancels it. Cancellation sends `stop` and consumes the terminal `bestmove`. The same process then searches Black's reply to `1.e4`. This detects a stale White move leaking across searches. The diagnostic shuts the engine down with `quit`.

## Windows x64

Extract the Windows x64 universal archive from the [Stockfish 19 release](https://github.com/official-stockfish/Stockfish/releases/tag/sf_19). The archive SHA-256 is `3c8bf1f9ea66a09350a40df4f632288285ac206d99f33ab5842c408fc30b48a7`.

From the project root, run the desktop assembly through `dotnet` to see the diagnostic output.

```powershell
dotnet build src/BlunderKind.Desktop/BlunderKind.Desktop.csproj
dotnet src/BlunderKind.Desktop/bin/Debug/net11.0/BlunderKind.Desktop.dll --stockfish-smoke <path-to-stockfish-exe>
```

The diagnostic returns code 0 on success. A normal launch opens the Avalonia window.

## Android x86_64

The upstream release offers Android ARM packages. Build a native x86_64 engine from the same `sf_19` source tag for the x64 emulator. The tested build used the Linux x86_64 Android NDK r27c (`27.2.12479018`) under WSL. The Stockfish Makefile selects the Android API 29 compiler and `make net` downloads and verifies the NNUE network. [Upstream Android build workflow](https://github.com/official-stockfish/Stockfish/blob/sf_19/.github/workflows/arm_compilation.yml)

From the Stockfish source's `src` directory on Linux or WSL, set `ANDROID_NDK_HOME` to the extracted NDK and `ENGINE_OUTPUT` to a writable directory visible to Windows.

```bash
export PATH="$ANDROID_NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin:$PATH"
make net
LDFLAGS="-static -Wl,-z,max-page-size=16384 -Wno-unused-command-line-argument" make -j6 build ARCH=x86-64 COMP=ndk
llvm-strip stockfish
mkdir -p "$ENGINE_OUTPUT/x86_64"
cp stockfish "$ENGINE_OUTPUT/x86_64/libstockfish.so"
llvm-readelf -l "$ENGINE_OUTPUT/x86_64/libstockfish.so"
```

Keep `x86_64` as the parent directory so MSBuild can infer the ABI. The `libstockfish.so` name lets the APK carry the executable in its native library directory. The app runs it from the installed native library directory, which avoids executing files from writable app storage. Check each `LOAD` segment for `0x4000` alignment. [Android execution restrictions](https://developer.android.com/about/versions/10/behavior-changes-10), [16 KB page-size support](https://developer.android.com/guide/practices/page-sizes)

From the BlunderKind root on Windows, substitute the full binary path and the emulator serial. The opt-in APK stays under ignored build artifacts. Normal builds omit the engine.

```powershell
$binary = 'C:\path\to\x86_64\libstockfish.so'
dotnet build src/BlunderKind.Android/BlunderKind.Android.csproj --artifacts-path artifacts/stockfish-smoke "-p:StockfishAndroidBinary=$binary"
$apk = Get-ChildItem artifacts/stockfish-smoke/bin -Recurse -Filter 'org.blunderkind.app-Signed.apk' | Select-Object -First 1
$device = 'emulator-5554'
adb -s $device install -r $apk.FullName
$component = (adb -s $device shell cmd package resolve-activity --brief org.blunderkind.app | Select-Object -Last 1).Trim()
adb -s $device shell am force-stop org.blunderkind.app
adb -s $device shell am start -W -n $component --ez stockfishSmoke true
$appProcess = (adb -s $device shell pidof org.blunderkind.app).Trim()
adb -s $device logcat -d "--pid=$appProcess" -s 'BlunderKind.Stockfish:V' '*:S'
```

Look for `Ready`, `Move`, `Cancelled` and `PASS` in order.

## Verified on 2026-12-07

| Host | Engine | First move | Cancel active search | Same-session reply to `1.e4` |
| --- | --- | --- | --- | --- |
| Windows x64 desktop diagnostic | Stockfish 19 upstream x64 universal | `e2e4` | Passed | `e7e5` |
| Android 16 API 36 x64 phone emulator | Stockfish 19 locally built Android x86_64 | `e2e4` | Passed | `c7c5` |

The Android binary was built from Stockfish commit `edb0d9db6731067ec50ce619ff372b463bc4dd5d` with network `nn-1a298aa575a0.nnue`. The engine file embedded in the verified APK had SHA-256 `e5484e24e39736c509d0efc0fad456eb19be847ed90e062c58a2b6baff786b17`. The normal solution and opt-in APK built with zero warnings and zero errors.

## Packaging work before distribution

- Validate launch from the installed native library directory with the final package format, release signing and App Bundle delivery on a physical ARM64 device.
- The API 36 x64 emulator uses 4 KB pages. The final test binary has 16 KB-aligned ELF segments. Runtime acceptance on a 16 KB device or system image remains open.
- The upstream Android ARM64 executable crashed through the x64 emulator's translation layer. Use the native x64 build on this emulator. Physical ARM64 validation remains open.
- The tested Stockfish binary targets Android API 29 while the scaffold permits API 24. Confirm the actual minimum Android version and supported ABIs before including Stockfish in a release. Measure the impact of the embedded NNUE weights on APK and install size.
- Keep engine binaries outside source control. Record the exact source, build flags, network and hashes for every shipped binary. Provide the required GPL notices and corresponding source. [Licensing](Licensing.md)
