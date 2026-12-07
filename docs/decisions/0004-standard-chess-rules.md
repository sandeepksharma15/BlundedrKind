# 0004 — Standard chess rules

**Status** Accepted, 2026-12-07

Use Gera.Chess 1.2.0 inside the shared `BlunderKind.Rules` project. `BlunderKind.Domain` defines the board contract and coordinate move, position and outcome types. Gera.Chess types stay inside the rules implementation. Windows and Android use the same implementation. Stockfish remains the search and analysis engine. The reference checks passed for both Gera.Chess and Rudzoft when initialized to a valid position. Gera.Chess supplies the notation and standard board APIs needed for M1. [Gera.Chess package](https://www.nuget.org/packages/Gera.Chess/1.2.0)

`LocalChessGame` keeps position history in memory. It distinguishes claimable threefold repetition and 50-move draws from automatic fivefold repetition and 75-move draws. A player may claim on a qualifying legal intended move without changing the position. A repetition includes an en passant target only when an en passant capture is legal. Checkmate takes precedence over the 75-move rule. [FIDE Laws of Chess](https://handbook.fide.com/chapter/E012023)

The player whose clock expires loses unless the opponent is proven unable to checkmate by any legal sequence under FIDE Article 6.9. The timeout check considers both sides' material, including whether the flagging player's pieces could block their own king. It checks legal continuations up to six plies and 128 positions to prove cases such as a forced capture of the last mating piece. A move accepted before expiry keeps its normal result. A move submitted after expiry cannot receive increment or change the result. [FIDE Laws of Chess, Article 6.9](https://handbook.fide.com/chapter/E012023)

The Windows and Android hosts can package CHA-Solver 3.0.0 for broader, offline analysis. Two impossibility proofs end a dead position, while a proof for the non-flagging color awards a timeout draw. The shared rules fall back to the alpha's existing behavior when the solver is unavailable or cannot prove the result. [Build, verification, and limits](../ChessAdjudication.md)

PGN support covers the main move line. Preserving PGN annotations, variations and application-specific results is future work. Live sessions rebuild position history by replaying saved moves from the starting position. A FEN alone carries no repetition history.

Revisit source ownership when a reproducible rules defect, platform issue or measured workload requires a change the package cannot support. Preserve upstream provenance and notices if any source is adopted.

## Verification

The solution tests cover six reference positions at depth 3, promotion, en passant, castling, board outcomes, a PGN round trip and draw adjudication. Both platform diagnostics reject an illegal move, play five legal moves to checkmate, and produce PGN containing the mating move. The diagnostic is separate from the interactive board, which remains M1 work.

On Windows, run from the solution root after building:

```powershell
dotnet src/BlunderKind.Desktop/bin/Debug/net11.0/BlunderKind.Desktop.dll --rules-smoke
```

On Android, install the signed Debug APK, then run the diagnostic from a cold start. Set `$device` to the test device's serial.

```powershell
$device = 'emulator-5554'
adb -s $device install -r src/BlunderKind.Android/bin/Debug/net11.0-android/org.blunderkind.app-Signed.apk
$component = (adb -s $device shell cmd package resolve-activity --brief org.blunderkind.app | Select-Object -Last 1).Trim()
adb -s $device shell am force-stop org.blunderkind.app
adb -s $device shell am start -W -n $component --ez rulesSmoke true
$appProcess = (adb -s $device shell pidof org.blunderkind.app).Trim()
adb -s $device logcat -d "--pid=$appProcess" -s 'BlunderKind.Rules:V' '*:S'
```

Both hosts should report `PASS` and checkmate for White. Android was verified on an API 36 x64 phone emulator.
