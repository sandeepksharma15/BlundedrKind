# Product requirements

This baseline defines the intended Windows and Android product. [Roadmap](Roadmap.md) assigns delivery milestones and [Backlog](Backlog.md) records later work.

| Area | Requirement | Acceptance |
| --- | --- | --- |
| Local profiles | Multiple local players with separate games, ratings, settings and training history. | Switching profiles restores the selected player's data. First use and returning use work offline. |
| Onboarding | Offer a guided introduction and optional initial assessment. Recommend an opponent and let players skip either activity. | Players can reach an ordinary game after skipping both activities. |
| Play modes | Standard chess against the computer, local two-player and computer-vs-computer. | All three modes use one legality and result model. The player can choose color in applicable modes. |
| Chess correctness | Enforce legal moves, including castling, promotion and en passant. Support resignation, clock expiry, checkmate, stalemate, dead positions, agreed draws, claimable repetition and move-count draws, and their automatic counterparts. | Verify published perft positions, claim versus automatic draw rules, and clock outcomes including the possibility of checkmate. |
| Clock | Offer untimed play, classical, rapid, blitz, bullet and custom controls, with Fischer increment and Bronstein delay. Give bullet less prominence. | Both clocks update consistently, including across a saved and resumed game. Test increment and delay independently. |
| Opponents | Offer direct difficulty selection, illustrated named opponents with actual style differences, and an optional adaptive opponent. | Comparable-strength opponents exhibit measurable differences. Adaptive difficulty is normally unrated. |
| Assistance | Options include takeback, hint, threatened pieces, legal moves, evaluation, best move, opening identification and coach comments. Opening assistance can show when play leaves known theory. | Clearly show rating eligibility and record assistance used. [Rating policy](RatingSystem.md) governs which results count. |
| Saved games | Automatically persist each committed move, with clocks and session state. Support multiple unfinished games and quick resume. | Restart or background the app after a committed move and recover the latest saved position and clocks. |
| Game library | Store played and imported games locally. Search by opponent, date, opening, result, rating or accuracy where available. | Library filters use stored metadata. Import and export PGN and FEN with useful errors for invalid data. |
| Review and analysis | Provide a move timeline, evaluations, candidate continuations, annotations and saved analysis. Support setting a position on the analysis board. | Players can navigate the game and explore branches without changing the original. Natural-language feedback follows demonstrable evidence. |
| Learn and practice | Include guided lessons, tactics, endgame practice and exercises derived from the player's own games. Present solutions on demand. | Essential content works offline after install. Optional packs can be installed and used offline once acquired. |
| Progress | Show playing strength and uncertainty, separate skill areas, rating history, and win/draw/loss. Place deeper stats behind the overview. | Show meaningful provisional states. Breakdowns can cover colors, openings, phases, time management, recurring mistakes and opponent strength as data permits. |

## Quality targets

- Keep all essential functionality offline. Use local storage and avoid mandatory telemetry, logins or subscriptions.
- Keep engine work asynchronous, cancellable and bounded. Benchmark cold startup under three seconds and 60 FPS animation on reference hardware chosen during platform validation.
- Provide visible focus, keyboard navigation and readable contrast. Avoid color-only state cues and allow reduced motion. Start with English and externalizable text.
- Use versioned database migrations and preserve existing profiles, games and progress through updates. Exercise interruption and recovery on both platforms.
- Use a responsive 2D board with mouse, keyboard and touch as applicable. Validate phone portrait, landscape and tablet layouts as well as resizable Windows windows.
