# User experience

The interface is warm, elegant and contemporary. Give the board visual priority. Use original, stylized illustrations to distinguish opponents, and keep the BlunderKind companion separate from the opponents. Its voice is patient, concise and optionally witty. Offer one carefully polished board and piece set first, with a few alternatives as assets become available.

| Destination | Primary task |
| --- | --- |
| Home | Resume a recent game, start playing or choose a suggested exercise |
| Play | Select mode, opponent, color, clock and optional assistance |
| Learn | Find the guided introduction, lessons, tactical puzzles and endgames |
| Analyze | Open the library, review a game or study an editable position |
| Progress | See rating, uncertainty, skills and deeper statistics |

Settings sit outside the five core areas. Keep ordinary controls close to the board and put technical engine options in Advanced.

## First use and return

Welcome the player and create or select a local profile. Offer the guided introduction and skill assessment, each with a visible skip action. Recommend a computer opponent and make starting the match easy. Afterward, offer a concise review and one relevant follow-up exercise or game. Returning players can resume directly from Home and browse all unfinished games.

## Board artwork and startup

The default play screen pairs the flat Classic 2D pieces with maple and walnut textures. In Settings, choose the board and piece set independently, preview the combination and select Save appearance. The choice applies to all local profiles on the device. Shared piece artwork appears on the board, while dragging, in the turn badge and in the promotion picker. Squares keep their accessible names, focus outlines and move and check indicators.

The wizard is visible for a minimum of 2.5 seconds from startup. It remains visible if restoring local data takes longer. Opening Settings pauses the current clock and any engine search. Returning to play resumes the game if it was running before Settings opened.

The built-in image generator produced the bundled wizard portrait and maple and walnut grain. The portrait prompt called for an older, warmhearted chess wizard with a twinkle in his eye, askew brass spectacles, a crooked hat and a toppled ivory pawn. Forest green, walnut and candlelit amber carry the warm visual identity into the opening screen. The texture prompt called for two flat, softly lit material samples with fine grain and no board markings. The assets are in `src/BlunderKind.UI/Assets/Startup` and `src/BlunderKind.UI/Assets/Board`.

<details>
<summary>Generation prompts</summary>

> Use case: illustration-story. Asset type: original square startup portrait for the offline chess app BlunderKind. Create one endearing fictional chess wizard who personifies a blunder with good humor. An older man with lively eyes, a definite subtle magical gold twinkle in one eye, round brass spectacles slightly askew, a crooked soft pointed hat and a short silver beard, holding his own temple as he realizes he just toppled his own ivory pawn. A wry knowing half smile, visibly warm and humble, a single fallen pawn within the bottom third, and a tiny restrained ember of amber magic near the pawn. Rich painterly editorial storybook art for discerning adults, polished contemporary fantasy book cover quality with clean silhouettes and restrained detail. Cozy chess study, deep forest green and petrol cloth, warm walnut, soft candlelit amber, warm ivory. One main character, centered three-quarter or waist-up portrait that crops safely in a square. Face comfortably in the center with readable expression at app startup scale. Keep visual storytelling quiet and instantly legible, warm instead of grand or sinister. No modern interface, no typography, no logos, no watermark, no resemblance to any known fantasy character, no complete chess position needed.

> Use case: photorealistic-natural. Asset type: chessboard surface textures, two separate photographic wood veneers in one SQUARE 1:1 material contact sheet divided exactly at horizontal center into equal upper and lower bands. Upper half: pale warm natural maple, soft beige/honey, very subtle tight horizontal grain. Lower half: medium warm walnut, muted cognac brown, very subtle fine horizontal grain, lighter than dark chocolate so ebony pieces remain visible. Full-bleed each band to all edges with a hard straight horizontal split at center, no margins, no labels, no border, no lighting falloff. True orthographic flat texture scan, matte oil finish, subtle elegant grain, no knots or repeating stripes, no perspective, no chessboard or pieces, no objects, no shadows, no watermarks. Intended to be cropped into two low-contrast game-board material textures.

</details>

## Board and review

The current play screen offers click, tap, or drag input and a resizable board, with the move history beside it on wider screens and beneath it on phones. The history uses standard algebraic notation. The player can choose all four promotion pieces and claim an eligible draw from the current position. The board shows legal destinations, the previous move, and the king in check. On Windows, arrow keys navigate the board, Enter or Space selects a square, and Escape cancels the selection or closes a prompt.

The new-game prompt offers preset and custom clocks, and shows the Stockfish option when a local engine is available. Against Stockfish, players can choose White, Black, or Random. The board initially faces the chosen side, and Stockfish opens when the player takes Black. Computer-vs-computer setup offers an available engine for each color. Spectators can pause and resume both play and the clocks. A manually paused match stays paused when reopened. A timed game shows both clocks above the board. The Profile button shows the active player and opens the local profile picker. The saved games list shows the type, time control, and progress of that player's unfinished games. Switching profiles saves the current game and resumes the incoming player's most recent unfinished game, or opens a fresh board.

- Windows uses a resizable board, collapsible analysis or move-list panels, shortcuts and full-screen play. Support mouse or touch drag and select-then-select movement.
- Phone portrait uses a nearly full-width board and compact controls. Landscape and tablets can show adaptive side panels. Validate touch targets in each layout.
- Use restrained move and capture animation, last-move and check cues, optional coordinates and legal-move markers. Keep sounds and haptics configurable.
- Include readable contrast, visible focus and basic keyboard operability. Convey important state with more than color. Give accessible names to controls and coordinate or piece cues to board interaction as it is developed.
- Show review as a move timeline with evaluations, continuations and explanations one level deeper. Mark rating eligibility in setup and when assistance changes it. Keep post-game review separate from live assistance.
