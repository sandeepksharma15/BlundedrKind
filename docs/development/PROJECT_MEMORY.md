# BlunderKind project memory

## Coding preference

The project owner wants code to follow the [coding guidelines](CODING_STYLE.md) and be formatted as they usually write it. Apply the root [`.editorconfig`](../../.editorconfig) and use nearby well-maintained code to resolve style choices the guide leaves open.

## Standard chess rules

The owner accepted a shared `BlunderKind.Rules` project using Gera.Chess 1.2.0 internally, with Stockfish for computer play and analysis. Consider an upstream source fork only when a specific requirement justifies it. [Decision and verification](../decisions/0004-standard-chess-rules.md)

Chess960 wraps the standard board for ordinary moves and applies its own castling rules in the rules project. Save and interchange positions with rook-file castling rights (Shredder-FEN). Encode a castle as king-to-rook in move history and enable `UCI_Chess960` before an engine replays that history.
