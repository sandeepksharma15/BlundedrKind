# Backlog

## Profiles and board preferences

| Feature | Planned scope |
| --- | --- |
| Profile avatars | Let each local profile choose a built-in illustrated avatar or import its own image. Preview both choices and crop imported images. Persist the selection locally and show it in player information and beside the player's name and clock on the match board. |
| Force a computer move in Practice | Let the player choose one legal move for the computer to play on its next turn so they can steer into a variation. Return control to the selected engine after the forced move. Keep the action out of Unassisted play. |
| Piece movement settings | Build on the existing input controls. Let players configure drag-and-drop and click or tap selection, with a piece-slide animation toggle. Review how the reference's Quick Entry option fits the current input behavior. |
| Gameplay sounds | Use the WAV files in [`sounds/`](../sounds/) for live play on Windows and Android. Play `wmove.wav` or `bmove.wav` for an ordinary move and the matching `capture.wav`, `castle.wav`, `promo.wav`, `check.wav`, `mate.wav`, or `draw.wav` for special moves, check, and game outcomes. Play one cue when events coincide, with mate and draw taking precedence. Verify playback for player and engine moves, and let players mute gameplay sounds in Settings. |
| Board coordinates and turn cue | Make file letters and rank numbers more prominent across themes and phone layouts. Add a small light or dark turn marker at the board corner nearest the side to move, with a contrasting outline for Black. Keep the existing turn text and update the marker and coordinates when the board flips. |

## Learn

Add these tracks alongside the guided introduction, assessment, and practice from saved mistakes. Use the screenshots as curriculum references for original BlunderKind lessons, quizzes, and positions.

| Track | Planned content |
| --- | --- |
| First chess lessons | Board orientation and coordinates, movement and captures for the king, queen, rook, bishop, knight, and pawn, a piece recap, and check and checkmate. Include short quizzes throughout. |
| Rules and fundamentals | Castling, en passant, promotion, piece values, defense, pins, forks, discovered attacks, stalemate, opening basics, algebraic notation, and tournament play. Include topic quizzes and multiple examples for tactics such as forks. |
| Beginning strategy | Making a plan, opening principles, pawn structure, developing rooks, bishops, knights, and the queen, and choosing plans based on the pawn structure. Pair lessons with short quizzes. |
| Tactical drills | Capture an undefended piece, find a fork, give check, pin a piece, move to safety, and find mate in one. Offer drills by moving piece where applicable, including queen, rook, bishop, and knight. |
| Mating and visualization drills | Practice king-and-queen mate, king-and-rook mate, and mating positions with a king and two pawns. Add exercises to memorize a position with 4–6 pieces and follow a sequence of 3–5 moves. |
| Custom mate puzzles | Use the board editor to set up a legal position and choose the side to move. Ask for a forced mate within a specified number of moves or the shortest forced mate against best defense. Show the solution line and distinguish a completed search with no mate in the requested range from an incomplete search. |

## Other planned and deferred work

| Status | Work |
| --- | --- |
| Next | Chess960, material odds games, opening-position games and FEN challenges |
| Next | Custom-position games. Use the same board editor to set up a legal starting position and choose ranked or practice play. Practice games are unrated. Define eligible starting positions and rating rules for ranked custom games before enabling them. |
| Next | Additional compatible UCI engines and an iOS host |
| Later | Opening explorer, repertoire building and spaced-repetition training |
| Later | Larger licensed puzzle packs, expanded endgame content and additional visual themes and piece sets |
| Later | Optional backup and cross-device sync, advanced accessibility and further localization |
| Research | Approximate FIDE range after calibration, human-trained engine models and additional time-control rating pools |
| Under consideration | More variants and a 3D board |
| Outside current plan | Online multiplayer, remote AI coaching, mandatory accounts and subscriptions |

PGN/FEN interchange and an editable analysis board are part of the main product plan. Dedicated games and challenges using those inputs are later scope.

## Completed

- Last-move indicator. Settings offers colored origin and destination squares, a directional arrow, faded circles, or the original squares-and-arrow display.
