# Backlog

## Profiles and board preferences

| Feature | Planned scope |
| --- | --- |
| Profile avatars | Let each local profile choose a built-in illustrated avatar or import its own image. Preview both choices and crop imported images. Persist the selection locally and show it in player information and beside the player's name and clock on the match board. |

## Learn

Add these tracks alongside the guided introduction, assessment, and practice from saved mistakes. Use the screenshots as curriculum references for original BlunderKind lessons, quizzes, and positions.

| Track | Planned content |
| --- | --- |
| First chess lessons | Board orientation and coordinates, movement and captures for the king, queen, rook, bishop, knight, and pawn, a piece recap, and check and checkmate. Include short quizzes throughout. |
| Rules and fundamentals | Castling, en passant, promotion, piece values, defense, pins, forks, discovered attacks, stalemate, opening basics, algebraic notation, and tournament play. Include topic quizzes and multiple examples for tactics such as forks. |
| Beginning strategy | Making a plan, opening principles, pawn structure, developing rooks, bishops, knights, and the queen, and choosing plans based on the pawn structure. Pair lessons with short quizzes. |
| Tactical drills | Capture an undefended piece, find a fork, give check, pin a piece, move to safety, and find mate in one. Offer drills by moving piece where applicable, including queen, rook, bishop, and knight. |
| Mating and visualization drills | Practice king-and-queen mate, king-and-rook mate, and mating positions with a king and two pawns. Add exercises to memorize a position with 4–6 pieces and follow a sequence of 3–5 moves. |

## Other planned and deferred work

| Status | Work |
| --- | --- |
| Next | Chess960, material odds games, opening-position games and FEN challenges |
| Research | Ranked custom-position games. Define eligible starting positions and how to calibrate the effect of the starting position and side before allowing these games to count toward a rating. |
| Research | Quick Entry. Identify the reference option's move-entry behavior and assess whether it adds a useful control beyond the existing click, tap, drag, and keyboard interactions. |
| Next | Additional compatible UCI engines and an iOS host |
| Release verification | Verify gameplay sound playback and mute on a Windows installation and an Android APK. Record the provenance and redistribution terms for the WAV clips before distributing them. |
| Later | Opening explorer, repertoire building and spaced-repetition training |
| Later | Larger licensed puzzle packs, expanded endgame content and additional visual themes and piece sets |
| Later | Optional backup and cross-device sync, advanced accessibility and further localization |
| Research | Approximate FIDE range after calibration, human-trained engine models and additional time-control rating pools |
| Under consideration | More variants and a 3D board |
| Outside current plan | Online multiplayer, remote AI coaching, mandatory accounts and subscriptions |

PGN/FEN interchange and an editable analysis board are part of the main product plan. Dedicated games and challenges using those inputs are later scope.

## Completed

- Last-move indicator. Settings offers colored origin and destination squares, a directional arrow, faded circles, or the original squares-and-arrow display.
- Board coordinates and turn cue. The live board uses high-contrast rank and file labels and a light or dark corner marker for the side to move. Both follow the board orientation.
- Choose a computer move in Practice. The player can choose one legal reply on the board or release control to the engine. The engine takes subsequent turns as usual.
- Gameplay sounds. Windows and Android use the eight supplied WAV clips and share a saved mute setting. Each move selects one cue, prioritizing mate or draw, then promotion, castling, capture, check, and the side's ordinary move.
- Custom mate puzzles. Learn opens the shared board editor and can prove the shortest forced mate within six moves or a smaller selected limit. It shows a legal mating line and reports when the search budget expires before proof.
- Unrated custom-position games. Set up a board or import FEN in the analysis board, then choose **Play this position** to start a Practice or Unassisted game. Saves, engine play, and review use the selected position.
- Piece movement settings. Choose click, tap, and drag together, click or tap only, or drag only. Keyboard input remains available in all modes. Optional piece slides animate moves entered without dragging.
