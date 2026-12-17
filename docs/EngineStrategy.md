# Engine strategy

Stockfish is the default computer opponent on Windows and Android and the first engine for analysis. Berserk is available alongside Stockfish for computer-vs-computer matches in engine-enabled packages. Use a UCI boundary so the game session understands chess positions and engine results while the host owns platform packaging and execution.

On iOS, the built-in BlunderKind opponent runs in the app process. It replays move history through the shared chess rules and searches up to three plies using material and central activity. A cancellation token and a short search budget limit each turn. The game session adjudicates the actual match and persists the engine ID.

## Integration and validation

- The M0 diagnostic verified a separate UCI process on Windows x64 and in an Android x64 debug APK. Its asynchronous session handles startup, position commands, depth-limited search and cancellation. It drains the cancelled search's `bestmove` before allowing the next search. See [Stockfish smoke test and packaging blockers](StockfishSmoke.md).
- Expand the session for game integration. Validate recovery after engine failure, app lifecycle handling and release packaging on supported Android hardware.
- Keep play and analysis settings independent. Allow configurable CPU and memory limits, separate budgets, and MultiPV where supported. Use conservative mobile defaults and benchmark battery impact.
- Exercise first launch, handshake, move search, MultiPV parsing, cancellation, background/resume and recovery on both platforms. Validate target ABIs and the exact engine release and packaging obligations before shipment.

## Opponents and coach

Start calibration with Stockfish's skill and strength options and measure actual results. Then evaluate candidate moves using style and skill traits such as line preference, tactical awareness, risk, positional play, endgames and thinking time. Make lower-level errors plausible for the position. Keep a fixed configuration for eligible rated games. Research human-trained engines such as Maia after the first approach is benchmarked.

The offline coach should ground claims in board patterns or searched variations. Start with hanging pieces, forks, pins, missed mates and clear development or king-safety errors. Show supporting lines when appropriate. If evidence is weak, offer the evaluation or line without a speculative explanation.

[Stockfish UCI commands](https://official-stockfish.github.io/docs/stockfish-wiki/UCI-%26-Commands.html)
