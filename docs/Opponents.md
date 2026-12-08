# Illustrated opponents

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

## Verification

The six profiles each returned legal moves from three opening positions with the bundled Stockfish. With a fixed test seed, Mira chose a move other than the top engine move in all three positions, while Vesper followed the top move in all three. Tests also exercise castling versus forward play, capture risk, forced mates and saved configuration versions. These checks exercise the playing styles and relative settings. Human strength estimates require calibration.

Windows x64 showed all six previews and restored Rafe Ember after a restart. Rafe played the next reply while the test process could not reach the network over HTTPS. The Android API 36 emulator restored Pippin Thimble and played the next reply in airplane mode with no active default network. The solution built and all 61 tests passed.

### Earlier three-opponent build

- Windows x64 restored Calder Slate and the saved moves after a full restart, then played another engine reply. The app used an unreachable per-process HTTPS proxy, and its online release check failed as expected.
- Android API 36 x86_64 restored Lady Vesper after force-stop and relaunch, then played another engine reply. Airplane mode was enabled, and Android reported no active default network.
- The bundled Stockfish 19 accepted all three skill levels and returned different sets of replies across four opening positions. This was a smoke check of the settings and their effect on play.

## Custom strength

In **New game → Play against Stockfish**, choose **Custom strength** in the opponent picker and select a **Target Elo**. The bundled Stockfish 19 offers 1400–3100 in steps of 100. BlunderKind checks the local engine and offers the targets it supports within that range. Stockfish applies the target using its built-in strength limit. BlunderKind uses a depth-12 search for this mode. The number is an engine setting, and these games are unrated. [Stockfish skill and Elo documentation](https://official-stockfish.github.io/docs/stockfish-wiki/Stockfish-FAQ.html)

An unfinished game stores the target and the strength configuration version. The saved target appears in the game header and is selected when opening New Game from that session.

Windows x64 restored a 1600 game and Android API 36 x86_64 restored a 1700 game. Both resumed play and Stockfish returned a new move with the network unavailable to the app. The Windows check used a per-process HTTPS proxy that refused connections, and the Android emulator was in airplane mode with no active default network.
