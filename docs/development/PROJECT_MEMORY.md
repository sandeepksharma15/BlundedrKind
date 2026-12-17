# BlunderKind project memory

## Coding preference

The project owner wants code to follow the [coding guidelines](CODING_STYLE.md) and be formatted as they usually write it. Apply the root [`.editorconfig`](../../.editorconfig) and use nearby well-maintained code to resolve style choices the guide leaves open.

## Standard chess rules

The owner accepted a shared `BlunderKind.Rules` project using Gera.Chess 1.2.0 internally, with Stockfish for computer play and analysis. Consider an upstream source fork only when a specific requirement justifies it. [Decision and verification](../decisions/0004-standard-chess-rules.md)

Chess960 wraps the standard board for ordinary moves and applies its own castling rules in the rules project. Save and interchange positions with rook-file castling rights (Shredder-FEN). Encode a castle as king-to-rook in move history and enable `UCI_Chess960` before an engine replays that history.

## UI localization

The shared UI reads the device’s UI culture through .NET resources. Add display strings to the neutral `UiText.resx` catalog and use their keys from `{local:Localized Key}` in XAML or `UiText.Translate` in code. Regional Spanish locales inherit `UiText.es.resx`. Use complete resource formats for sentences with data, and keep routes, automation IDs, artwork keys, chess notation and saved values invariant.

The authored lesson catalog keeps its English text in the training project. Update the corresponding entry in `LessonText.es.resx` whenever you change a lesson title, instruction, question, answer option, or explanation. The presentation layer falls back to the English source when a translation is missing.
