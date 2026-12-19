# Illustrated opponents

The roster contains 35 original personalities with suggested Elo values from 500 to 2200 in steps of 50. The table describes the six original opponents. Their IDs and move settings are unchanged. The new entries use settings between those profiles and add distinct style preferences at nearby levels. The values are difficulty estimates pending calibration.

| Opponent | Difficulty | Style | Move preferences |
| --- | --- | --- | --- |
| Mira Moss | Gentle | Blunderer | A shallow search with a wide choice of moves and a small preference for captures. |
| Pippin Thimble | Easy | Opportunist | Favors capturing valuable pieces, even when the engine prefers a quieter move. |
| Rafe Ember | Club | Gambler | Favors advancing pieces and playing for the center while accepting larger risks. |
| Calder Slate | Challenging | Solid | Favors castling and developing knights and bishops. |
| Iona Flint | Advanced | Tactician | Favors promising captures with lower-value attackers and promotions. |
| Lady Vesper | Expert | Strategist | Favors central activity and rooks on open files among close alternatives. |

The bundled Berserk 14 binary advertises no skill or Elo option. It remains available for computer-vs-computer games. The personalities use local Stockfish to evaluate several candidate moves. Each has a fixed search depth, a limit on acceptable evaluation loss and a style preference. BlunderKind assigns difficulty labels to the personalities. It preserves available forced mates and applies the normal legality check to every move. [Berserk 14 UCI implementation](https://github.com/jhonnold/berserk/blob/14/src/uci.c)

Unfinished games save the opponent ID and version. Earlier saved Mira, Calder and Vesper games retain the original skill levels 0, 10 and 20 respectively. Games without an opponent or custom target retain standard Stockfish.

## Artwork

The six original square portraits were generated with the built-in image tool and are bundled as JPEGs in src/BlunderKind.UI/Assets/Opponents. The shared direction was warm, hand-painted storybook realism with readable silhouettes, centered faces and no text or frames.

- Mira Moss is a mischievous hedge witch with freckles, a forest-green hood and rosemary.
- Calder Slate is a castle cartographer and chess tutor with a silver-streaked moustache and hair, a blue scholar coat and brass dividers.
- Lady Vesper is a chess master with braided silver hair, a plum velvet collar and a faint knowing smile against a violet backdrop.
- Pippin Thimble is a quick-eyed tinkerer in a saffron scarf and patchwork vest, against a muted amber background.
- Rafe Ember is a daring cardsharp in an auburn velvet coat with a brass flame pin, against an ember-red background.
- Iona Flint is an analytical watchmaker with braided auburn hair and a teal leather apron, against a dusky teal background.

The 29 additional portraits were generated as one atlas with the built-in image tool and extracted as local JPEG assets in the same directory. The prompt was:

> Create a game portrait atlas for BlunderKind, an original candlelit fantasy chess game. Exactly 6 equal columns by 5 equal rows (30 tiles), square individual tiles, an overall landscape 6:5 composition, absolutely edge-to-edge with no gutters, no frames, no labels or letters. Each tile is a separate entirely original stylized oil-painted head-and-shoulders portrait of a fictional adult chess opponent. Center each face fully within its individual tile with room above the head, keep all features comfortably inside the central 75% of each tile. Clear and rather realistic painted faces, a warm workshop/candle-lit library ambiance, refined painterly detail, deep greens, walnuts, russet, blue and plum fabric with varied soft-colored backgrounds. Thirty distinct faces, a balance of women and men, varied skin tones, ages, hair, eyewear, expressions and medieval-fantasy clothing. Include inventors, librarians, adventurers, courtiers, quiet scholars, and a couple of subtle wizards. No named characters from other games. This is a precisely tiled working texture atlas for a game; give priority to five rows and six columns of uniform face placement over decorative detail.

## Verification

The six profiles each returned legal moves from three opening positions with the bundled Stockfish. With a fixed test seed, Mira chose a move other than the top engine move in all three positions, while Vesper followed the top move in all three. Tests also exercise castling versus forward play, capture risk, forced mates and saved configuration versions. These checks exercise the playing styles and relative settings. Human strength estimates require calibration.

Windows x64 showed all six previews and restored Rafe Ember after a restart. Rafe played the next reply while the test process could not reach the network over HTTPS. The Android API 36 emulator restored Pippin Thimble and played the next reply in airplane mode with no active default network. The solution built and all 61 tests passed.


## Custom personalities

Select a personality and choose **Duplicate personality**. Give the copy a name, select a portrait from the built-in roster, and choose one of the playing styles. An optional suggested Elo appears alongside **Unrated**. It is a display label. The duplicate uses the original search settings with the chosen style. **Edit personality** updates the copy in the active local profile, and games already saved retain the configuration and portrait they started with. Local backups include the custom roster.

## Custom strength

In **New game → Against computer**, choose Stockfish, select **Custom Elo** and pick a **Target Elo**. BlunderKind offers 1400–3100 in 50-point steps where the local engine supports them. Stockfish applies the target using its built-in strength limit. BlunderKind uses a depth-12 search for this mode. The number is an engine setting, and these games are unrated. [Stockfish skill and Elo documentation](https://official-stockfish.github.io/docs/stockfish-wiki/Stockfish-FAQ.html)

An unfinished game stores the target and the strength configuration version. The saved target appears in the game header and is selected when opening New Game from that session.

Windows x64 restored a 1600 game and Android API 36 x86_64 restored a 1700 game. Both resumed play and Stockfish returned a new move with the network unavailable to the app. The Windows check used a per-process HTTPS proxy that refused connections, and the Android emulator was in airplane mode with no active default network.
