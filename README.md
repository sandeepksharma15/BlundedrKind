# BlunderKind

BlunderKind is an offline-first chess project for Windows and Android. Both hosts open a shared board for local two-player chess. The product plan covers play, analysis, coaching and training.

## Build and run

Install stable .NET SDK `11.0.100`, which is pinned in `global.json`. To build the full solution, use the .NET Android workload and a compatible Android SDK and JDK.

```powershell
dotnet --version
dotnet workload list
dotnet build BlunderKind.slnx
dotnet test --solution BlunderKind.slnx --no-build
```

Tests cover chess move generation, notation and adjudication, Domain dependency boundaries, and an in-memory SQLite query. They use xUnit.net v3 with Microsoft Testing Platform.

To run Windows directly, with the desktop SDK alone:

```powershell
dotnet run --project src/BlunderKind.Desktop
```

To build the Android debug APK:

```powershell
dotnet build src/BlunderKind.Android/BlunderKind.Android.csproj
```

The signed debug APK is under `src/BlunderKind.Android/bin/Debug/net11.0-android/`. Install it on a chosen emulator or device using `adb -s <serial> install -r <signed-apk>` and open BlunderKind from the launcher. The scaffold uses `org.blunderkind.app` as its development ID.

Select a piece and then a legal destination, or drag the piece to its destination. On Windows, Tab enters the board, the arrow keys move between squares, and Enter or Space selects a square. Escape clears the selection or closes a prompt. Use **Flip board** to change the view.

**New game** offers untimed play, preset clocks, and custom clocks. Set a custom base time from 1 second to 180 minutes and optionally add up to 120 seconds of Fischer increment or delay per move. Clocks pause in the background and resume in the foreground. Use the **Profile** button to add or select a local player. SQLite saves each game's settings, moves, and clocks under the active profile. Opening the app restores the last selected profile and resumes its most recent unfinished game. **Saved games** shows that profile's other unfinished games. Saves from before profiles were added belong to **Player**.

To play Stockfish on Windows, start the desktop project with a local Stockfish executable and select **Play against Stockfish** in **New game**. Choose White, Black, or Random. A random color is chosen once and saved with the game. The desktop host also recognizes `BLUNDERKIND_STOCKFISH` or `stockfish.exe` beside the application.

```powershell
dotnet run --project src/BlunderKind.Desktop -- --stockfish 'C:\path\to\stockfish.exe'
```

For Android, use the opt-in debug APK from the [Stockfish smoke guide](docs/StockfishSmoke.md). The computer uses a fixed search depth for this milestone.

The optional [Stockfish smoke test](docs/StockfishSmoke.md) exercises engine startup, move search and cancellation on both hosts using separately obtained engine files.

The [rules diagnostic](docs/decisions/0004-standard-chess-rules.md#verification) plays a complete scripted local game on both hosts.

## Project documents

- [Vision](docs/Vision.md), [requirements](docs/Requirements.md) and [UX](docs/UX.md)
- [Architecture](docs/Architecture.md) and [decisions](docs/decisions/README.md)
- [Engine strategy](docs/EngineStrategy.md) and [rating system](docs/RatingSystem.md)
- [Roadmap and verification](docs/Roadmap.md), [backlog](docs/Backlog.md) and [licensing](docs/Licensing.md)

Repository coding guidance lives in [AGENTS.md](AGENTS.md) and the [coding guide](docs/development/CODING_STYLE.md).
