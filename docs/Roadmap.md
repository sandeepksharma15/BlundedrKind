# Development roadmap

Windows leads development. Validate Android on a phone form factor for each milestone and across rotation, app lifecycle and tablet layouts when those behaviours change.

| Milestone | Scope | Exit criteria |
| --- | --- | --- |
| M0 · Technical foundation | Solution, shared Avalonia startup, dependency validation, platform and engine spikes | Restore and build both hosts, run starter tests, launch on Windows and Android, and prove a viable Stockfish transport and distribution path. |
| M1 · Playable alpha | Standard chess rules, responsive 2D board, Stockfish play, local modes, clocks, local profiles and multiple saved games | Complete legal games and recover interrupted sessions on Windows and Android. Validate perft, essential clock and rule cases, and PGN/FEN foundations. |
| M2 · Intelligence beta | Illustrated personalities, optional adaptive play, onboarding and assessment, provisional rating, review and practice from mistakes | Demonstrate distinct opponent behaviour, auditable assistance eligibility, evidence-based coaching and offline practice with real saved games. |
| M3 · Version 1.0 | Analysis board and library, richer statistics, learning content, offline packs and release polish | Verify import/export, migrations and recovery, basic accessibility, phone and tablet layouts, offline operation and release notices. |
| Next | Variants, iOS and other deferred scope | Use [Backlog](Backlog.md) to choose independently verifiable increments. |

Feature branches merge into `master` after checks when collaboration is set up. GitHub Actions is the planned CI service. Keep milestone documents current as scope and acceptance are validated.

## M0 status · 2026-12-07

- The solution restores and builds with stable .NET SDK `11.0.100`, Android workload `37.2.31/11.0.100` and centrally pinned stable packages. The Windows smoke launch displayed the BlunderKind window.
- A signed debug APK installed and displayed the shared startup screen on an Android 16 (API 36) x64 phone emulator. The APK includes its managed assemblies and uses AppCompat 1.7.1.4 for compatible AndroidX dependencies.
- Two xUnit.net v3 smoke tests cover Domain assembly dependencies and a SQLite query through EF Core. The four other test projects are starter shells.
- The Stockfish 19 UCI process started, returned a move, cancelled an active search and returned a reply from the same session on Windows x64 and on the Android API 36 x64 emulator. [Smoke test and packaging blockers](StockfishSmoke.md)
- Stockfish release packaging and licensing, minimum supported operating systems, native ABI coverage, physical Android devices and 16 KB Android runtime validation remain open. iOS remains future scope.

## M1 status · 2026-12-07

- The shared rules and local session completed a scripted game on Windows and the Android 16 x64 emulator. Six depth-3 reference positions and the draw adjudication tests passed. [Rules decision and verification](decisions/0004-standard-chess-rules.md)
- The interactive board supports click or tap, drag, keyboard selection, legal destinations, promotion, check and game results, move history, and board orientation.
- Local two-player and optional Stockfish play share the game session. Preset clocks, including Fischer increment and delay, pause in the background. Multiple unfinished games save to local SQLite and can be resumed.
- Local profiles own separate saved games. The active profile and its latest unfinished game are restored at launch. Older saves are migrated to the default Player profile.
- Stockfish setup offers White, Black, or Random. Custom clocks support a base time and optional Fischer increment or delay. Saved games retain the resolved color and clock settings. Windows and the Android 16 x64 emulator verified both sides against Stockfish, custom increment and delay setup, and restoration of the randomly chosen side and custom clock after restart.
- Computer-vs-computer supports separate engine selection for White and Black and saves manual pause state. Stockfish self-play was verified on Windows and the Android 16 x64 emulator. Both hosts held the position and clocks while paused, restored the paused match after restart, and continued on resume.
- Clock expiry awards a loss unless the opponent is proven unable to checkmate. The shared rules cover material-based cases and short legal continuations. Automated tests cover timeout draws. The Windows app and Android 16 x64 emulator verified a loss at zero and rejection of late input.
- CHA-Solver adds offline proof of position-specific timeout draws and dead positions. Its search limit and lack of game-history input leave some cases unresolved. [Adjudication build and verification](ChessAdjudication.md)
- Local Windows x64 ZIP and Android APK/App Bundle packaging include both engines, notices and a Stockfish corresponding-source archive. Both engines passed on Windows and from the APK and Release splits on Android 16 x64 at 4 KB and 16 KB page sizes. The ARM64 split passed payload checks. Physical ARM64 runtime verification and production signing remain open. [Local packages and blockers](M1Packaging.md)

## M2 status · 2026-12-08

- New Game offers Mira Moss, Calder Slate and Lady Vesper with three fixed Stockfish skill levels. Unfinished games retain the opponent through restart. [Illustrated opponents and verification](Opponents.md)
- Custom strength offers Stockfish Elo targets from 1400–3100 in steps of 100 and saves the target with the game.
- The roster now has six illustrated personalities with style-based move selection, from Mira Moss the Blunderer to Lady Vesper the Strategist. Existing saved personality games keep their original settings.
- The skippable introduction provides a pawn practice move and an experience-based opponent recommendation. Local profiles remember dismissal and can replay it from Settings.
- The optional assessment uses three offline positions to refine the first opponent recommendation. The score is for the introduction session. Player ratings are separate future work.
- Home is the startup destination. It links directly to play, saved games, the introductory recommendation, and the assessment. Themed Windows chrome and shared navigation frame those features and the planned Learn, Analyze, and Progress destinations.
- New Game gives opponents larger portraits and a readable playing-style description. The match layout brings player identities, clocks, and a color-labeled move record around the board.
- The match screen groups Chess Coach and match actions around the board. Practice enables coaching. Unassisted saves the match rules with the game and keeps coaching and takebacks off. In Practice, optional Stockfish blunder alerts flag significant evaluation drops and newly allowed forced mates. The switch is saved per match. Ranked results remain future work.
- Completed games can be reviewed with Stockfish directly after a match or from the Analyze library for the active profile. The review identifies key mistakes and compares the played move with a better move on the board.
- Practice from Mistakes lets players retry a flagged position in Game Review before revealing the Stockfish recommendation.
- Practice analysis previews the top two Stockfish continuations on miniature boards with their own evaluations and numbered arrows for the move and expected reply.
- Home highlights the previous game and groups navigation under Play, Learn, Analyze, and Progress. Progress shows the completed-game count for the active local profile.
- Practice includes on-demand assessment of legal destinations for the selected piece. Windows Settings can register local UCI engines.
- Game Review now saves completed analyses locally, marks key moments in a move timeline, and lets each local profile save mistakes for later retries under Learn.

## M3 status · 2026-12-17

- Analyze includes a standalone board for editing a position, creating and stepping through move variations, and importing and exporting PGN and FEN. Windows x64 and the Android 16 x64 phone emulator verified editing, branch navigation, and saving and reopening both formats through the system file picker. [Analysis Board workflow](UX.md#standalone-analysis-board)
- Stockfish evaluates the current study position, including custom FEN setups. Its top three available continuations can be previewed on the board without adding moves to the study. Windows x64 and the Android 16 x64 phone emulator verified evaluation, line selection, stepping, and a custom Black-to-move position.
- The local Analysis Library stores named, profile-specific studies. Windows x64 and the Android 16 x64 phone emulator verified saving two named studies and reopening both the existing and added Stockfish variations after restarting.
- Analysis Board moves support editable notes and the six common move symbols. Windows x64 and the Android 16 x64 phone emulator verified that marks and notes on two branches survive reopening from the library and exporting and reimporting a PGN file.
- Individual Analysis Board moves can carry arrows and square highlights. Windows x64 and the Android 16 x64 phone emulator verified that both types of marks on separate branches survive a restart and a PGN file round trip.
