# Architecture

BlunderKind is a local modular monolith. The stable baseline uses .NET 11, C# 15, Avalonia 12, CommunityToolkit.Mvvm, EF Core 11 with SQLite, and xUnit.net v3. The root solution groups nine source projects and six test projects. Package versions are maintained in `Directory.Packages.props`.

| Module | Responsibility | Direct internal dependencies |
| --- | --- | --- |
| Domain | Positions, moves, legality, outcomes and domain values | None |
| Application | Game sessions, clocks, use cases and service contracts | Domain |
| Engine | UCI transport, Stockfish lifecycle, cancellation and output parsing | Application |
| Intelligence | Candidate selection, opponent behaviour, coach and game analysis | Application |
| Training | Lessons, puzzles, assessment and personalized practice | Application |
| Persistence | SQLite storage, repositories and migrations | Application |
| UI | Shared Avalonia views, ViewModels, theme, custom board and navigation | Application |
| Desktop | Windows entry point and future desktop platform composition | UI |
| Android | Android application, activity and future Android platform composition | UI |

Each test project references its corresponding non-UI module. The scaffold reserves all six test projects. Domain and Persistence run the initial dependency and SQLite checks. Add feature tests as their modules gain behavior. Use desktop and Android launch checks for the shared UI. When real services exist, compose them in the hosts and keep view models on application contracts. Keep platform services at host boundaries, including app-data paths, lifecycle hooks and engine execution.

## Data and rules

The domain owns legality and end conditions. Validate engine moves and imported positions before applying them. Use versioned SQLite migrations and atomic writes for the position, moves, clocks and eligibility. Persist a session identity for reliable resume and a stable completion identity for idempotent rating updates. Define app background and clock behavior in the first playable milestone. PGN and FEN are interchange formats. Keep database models and operating-system details outside the domain.

## Platform decisions

The Desktop executable targets `net11.0`, with Windows as its supported platform for the initial product. Android targets `net11.0-android`. API 24 is the Avalonia template's scaffold floor and `org.blunderkind.app` is the development application ID. Confirm both support policy and release ID before distribution. A future iOS host can reuse the shared UI and core and supply its own launcher, storage paths, lifecycle and native engine adapter. Validate on macOS with the appropriate iOS workload and Xcode when scheduled.

See [decisions](decisions/README.md) and the [Avalonia platform support guide](https://docs.avaloniaui.net/docs/supported-platforms).
