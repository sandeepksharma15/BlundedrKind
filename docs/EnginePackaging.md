# Local engine packages

The Windows x64 and Android engine packages can include Stockfish 19 and Berserk 14. Stockfish remains the default computer opponent. **Settings → Check for updates** queries the official GitHub releases for these bundled engines. Android receives engines through the engine-enabled BlunderKind APK.

On desktop, use **Settings → Chess engines → Add UCI engine** to register a trusted local executable. On Linux, enter its full path. On Windows and macOS, select the executable in the file picker. Keep the executable and its companion files together. The app checks the UCI handshake and remembers the location across restarts. Choose **New game → Play against a UCI engine** for a human-versus-engine game, or assign the engine either color in **Computer vs computer**. **Get Berserk for Windows** opens the upstream release when Berserk is missing.

## Recover Stockfish on an existing installation

On Windows x64, open **Settings → Chess engines → Download Stockfish** when Stockfish is missing. The app downloads the official Stockfish 19 Windows archive, checks its pinned SHA-256, and starts the engine to verify it before installing it in the current user's BlunderKind data folder. The engine is ready without restarting and is discovered on later launches. Cancel in Settings or retry a failed download from the same page. A missing-engine message in **New game** links directly to this page.

On Android, install the BlunderKind APK with engines. The engines are packaged in the APK's native library directory so Android can launch them under the app's permissions.

## Build input

Use the Stockfish inputs and CHA-Solver build described in [Stockfish smoke](StockfishSmoke.md). For a package with both engines, pass the following Berserk input directory as `-BerserkBundleRoot` to `tools/packaging/Build-M1Packages.ps1`.

| File | Origin |
| --- | --- |
| `win-x64/berserk.exe` | The `berserk-14-x86-64.exe` asset from the [Berserk 14 release](https://github.com/jhonnold/berserk/releases/tag/14), saved as `berserk.exe`. |
| `berserk-9b84c340af7e.nn` | The network from the same release. |
| `berserk-14-source.tar.gz` | The [Berserk 14 source archive](https://codeload.github.com/jhonnold/berserk/tar.gz/refs/tags/14). |
| `x86_64/libberserk.so` and `arm64-v8a/libberserk.so` | Android UCI executables built using the recipe below. |
| `BERSERK-COPYING.txt` | The `LICENSE` file from the source archive. |
| `BERSERK-SOURCE.txt` | Notice identifying the release, the embedded network, and the companion `Berserk-14-corresponding-source.zip`. |

Build Android on Linux x64 with Android NDK r27c, using the inputs above.

```bash
bash tools/packaging/Build-BerserkAndroid.sh berserk-14-source.tar.gz \
  berserk-9b84c340af7e.nn /path/to/android-ndk-r27c /path/to/berserk-bundle
```

The two executables use 16 KB-aligned load segments. Android packages them in the extracted native library directory on API 29 and higher. The package script verifies the official Windows executable, source archive and evaluation network against their pinned SHA-256 digests. It records hashes for the local packages and native binaries. Keep the matching source archives with binaries when sharing a package. Binaries, local build inputs and packages belong under the ignored `artifacts` directory.

The Windows host also supports `--stockfish <path>` and `BLUNDERKIND_STOCKFISH` for a separately supplied Stockfish. A normal source build can still run offline with local two-player games. Pass `StockfishBundleRoot` and `BerserkBundleRoot` as MSBuild properties when building from the local engine directories.

## Local verification

Windows x64 and the Android API 36 x86_64 emulator both restored saved appearance choices after a full app restart. Both ran a Berserk versus Stockfish match and paused and resumed it. The update check reached the two official releases from each app and reported both installed versions as current. Both Android ABIs are packaged, and the ARM64 Berserk build passed the 16 KB segment-alignment check. A physical ARM64 Android device was unavailable for runtime verification. A Windows build with Stockfish alone was also used to register Berserk from its executable, restart the app and play a Berserk versus Stockfish match.
