# Architecture

BlunderKind is a local modular monolith. The stable baseline uses .NET 11, C# 15, Avalonia 12, CommunityToolkit.Mvvm, EF Core 11 with SQLite, and xUnit.net v3. Package versions are maintained in `Directory.Packages.props`.

| Module | Responsibility | Direct internal dependencies |
| --- | --- | --- |
| Domain | Positions, moves, outcomes, domain values and the board contract | None |
| Application | Game sessions, clocks, use cases and service contracts | Domain |
| Rules | Standard chess board, move validation and notation through Gera.Chess | Domain |
| Engine | UCI transport, Stockfish lifecycle, cancellation and output parsing | Application |
| Intelligence | Candidate selection, opponent behaviour, coach and game analysis | Application |
| Training | Lessons, puzzles, assessment and personalized practice | Application |
| Persistence | SQLite storage, repositories and migrations | Application |
| UI | Shared Avalonia views, view models, themes, custom board and navigation | Application, Intelligence, Training |
| Desktop | Windows entry point and platform composition | UI, Rules, Engine, Persistence |
| Android | Android application, activity and platform composition | UI, Rules, Engine, Persistence |
| iOS | iPhone and iPad entry point, lifecycle and local storage | UI, Intelligence, Rules, Persistence |

Tests cover rules and session adjudication, Domain dependencies and SQLite. The hosts compose the rules diagnostic and own platform services, including app-data paths, lifecycle hooks and engine execution. View models use application contracts.

## Source layout

- **Application** groups game sessions and saves under Games, studies and reviews under Analysis, engine contracts and opponent settings under Engines, and repertoire and explorer logic under Openings.
- **Training** groups authored content under Lessons, retry and assessment workflows under Practice, FEN mate tasks under Challenges, and the licensed puzzle catalog under Puzzles. The training test project mirrors those folders.
- **UI** keeps Avalonia startup at the project root, state and commands under ViewModels, localization helpers under Localization, catalogs and theme lookup under Resources, and paired views and code-behind under Views. The PlayView shell keeps shared styles and screen navigation. Feature folders under Views/Play contain the markup for each screen alongside its event handlers, with board interaction and coaching in their own folders.

Folders group related source while existing assembly namespaces, localization resources, and asset identifiers stay stable. Engine process verification uses the [Stockfish smoke test](StockfishSmoke.md).

## Data and rules

Domain defines the board contract. Rules generates and applies legal moves. Application owns game history and adjudicates draw claims and automatic draws. Validate engine moves through the same contract as player moves. Use versioned SQLite migrations and atomic writes for the position, moves, clocks and eligibility. Persist a session identity for reliable resume and a stable completion identity for idempotent rating updates. Define app background and clock behavior in the first playable milestone. PGN and FEN are interchange formats. See the [standard chess rules decision](decisions/0004-standard-chess-rules.md).

## Platform decisions

The Desktop executable targets `net11.0`, with Windows as its supported platform for the initial product. Android targets `net11.0-android`. API 24 is the Avalonia template's scaffold floor and `org.blunderkind.app` is the development application ID. Confirm both support policy and release ID before distribution. The iOS host targets `net11.0-ios` and uses the same development application ID. Its local database lives in Application Support. It uses Avalonia’s single-view lifetime and UIKit lifecycle notifications to resume play and checkpoint the clock and board on deactivation. Building and running the host requires macOS, the iOS workload, and compatible Xcode. See the [iOS build and verification steps](iOS.md).

See [decisions](decisions/README.md) and the [Avalonia platform support guide](https://docs.avaloniaui.net/docs/supported-platforms).
