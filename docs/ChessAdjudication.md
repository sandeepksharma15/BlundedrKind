# Clock expiry and dead positions

Under FIDE Article 6.9, the player whose clock expires loses unless the opponent is unable to checkmate by any legal sequence. A dead position ends immediately when neither side can checkmate under Article 5.2.2. Both rules allow cooperation when deciding whether a mating sequence exists. [FIDE Laws of Chess](https://handbook.fide.com/chapter/E012023)

BlunderKind uses CHA-Solver 3.0.0 offline. The solver checks for provable unwinnability and searches for cooperative mates when the fast analysis is inconclusive. BlunderKind accepts only an impossibility proof when declaring a draw. It uses one proof for the opponent at timeout and requires a proof for each color to end an ongoing game as dead. The managed material checks and bounded timeout search remain available when the native library is missing.

The solver can return an inconclusive result at its search limit. Its position input does not include BlunderKind's repetition history or enforce the 75-move rule along its search. The shared game session still enforces those automatic draws during play, and the managed timeout search also checks the 75-move limit during its short proof. Inconclusive timeouts use the alpha's loss-on-time default. Inconclusive dead positions continue unless a separate rule ends the game. [CHA-Solver source and scope](https://github.com/miguel-ambrona/chasolver) · [CHA-Solver algorithm](https://chasolver.org/how-it-works)

## Build locally on Windows

Install Rust 1.85.0 with the x64 GNU toolchain and an Android NDK. The local build used NDK r30. The Rust bridge is pinned by `tools/cha-solver/Cargo.lock`.

```powershell
rustup toolchain install 1.85.0-x86_64-pc-windows-gnu --profile minimal
rustup target add --toolchain 1.85.0-x86_64-pc-windows-gnu x86_64-linux-android aarch64-linux-android
./tools/cha-solver/Build.ps1 -AndroidNdkRoot 'C:\path\to\android-ndk-r30'
dotnet build BlunderKind.slnx
```

The script writes the solver libraries and dependency notices to the ignored `artifacts/cha-solver` folder. The .NET hosts include the matching artifacts when present. Build the native bridge first for solver-enabled packages. Clean the .NET outputs before checking fallback behavior after a solver-enabled build.

For combined packages containing Stockfish and CHA-Solver, see the [local M1 packaging guide](M1Packaging.md).

## Verify

On Windows, run the existing desktop host with the solver next to it.

```powershell
dotnet src/BlunderKind.Desktop/bin/Debug/net11.0/BlunderKind.Desktop.dll --adjudication-smoke
```

On Android, install the signed debug APK, replace the serial with the target device, and run the same fixtures from a cold start.

```powershell
$device = 'emulator-5580'
$package = 'org.blunderkind.app'
adb -s $device install -r src/BlunderKind.Android/bin/Debug/net11.0-android/org.blunderkind.app-Signed.apk
$component = (adb -s $device shell cmd package resolve-activity --brief $package | Select-Object -Last 1).Trim()
adb -s $device shell am force-stop $package
adb -s $device shell am start -W -n $component --ez adjudicationSmoke true
$appProcess = (adb -s $device shell pidof $package).Trim()
adb -s $device logcat -d "--pid=$appProcess" -s 'BlunderKind.Adjudication:V' '*:S'
```

The fixtures use locked and one-sided positions from the [CHA-Solver test corpus](https://github.com/miguel-ambrona/chasolver/blob/59fa990fa122a5a06ab1b4b0fa66c17ece082b95/tests/positions.txt). They verify an already dead position, a move into a dead position, an ending that requires the full solver, and a timeout draw or win depending on which side flags.

The solver-enabled Windows x64 app and Android 16 x64 emulator passed the shared adjudication and ordinary checkmate diagnostics. The signed debug APK contains the x64 and ARM64 libraries and passes the 16 KB alignment check. ARM64 was built and packaged, with physical-device execution still pending.
