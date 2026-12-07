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
- The interactive local two-player board supports click or tap, keyboard selection, legal destinations, promotion, check and game results, move history, board orientation and confirmed restart. Games run in memory.
- Game clocks, save and resume, drag input, and connecting game sessions to Stockfish remain M1 work.
