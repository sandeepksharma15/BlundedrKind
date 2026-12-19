# Offline puzzle packs

**Learn → Puzzle packs** contains 40 mate-in-one puzzles, 40 mate-in-two puzzles, and 40 tactical combinations. The app plays each recorded opponent reply and asks for the next move. For the mating packs, any legal move that gives the final checkmate counts.

## Source and license

The positions, moves, source identifiers, and ratings come from the Lichess Open Database puzzle export. Lichess releases its database exports under Creative Commons CC0 1.0 Universal, which permits redistribution and modification. The app includes the chess data only. [Lichess database source and license statement](https://github.com/lichess-org/database/blob/400f124a43200857be9f78ca781ebbbba01b4ced/web/index.html.tpl#L27-L32) · [CC0 1.0 legal code](https://creativecommons.org/publicdomain/zero/1.0/legalcode)

The input was the 10,000-row CSV mirror at revision `94e65c36af8358a04d3c835984435845fc638fe3`. Its SHA-256 is `9216f3af0f56b5f8b9e6a0a4a0fbb6c0dd63c6762aa9f7f3e78db10fc93c2564`. [Pinned mirror](https://github.com/Ali-Raza764/chess_puzzles_api/blob/94e65c36af8358a04d3c835984435845fc638fe3/puzzles_10000.csv)

## Selection and packaging

Rows with popularity of at least 80 were sorted by popularity, play count, and puzzle ID. Each pack takes ten positions in each of four rating bands. The mate-in-one bands are 800–999, 1000–1199, 1200–1399, and 1400–2400. The other packs use 800–1199, 1200–1499, 1500–1799, and 1800–2400. The tactics pack selects two-move, non-mating lines tagged with forks, pins, skewers, discovered attacks, or hanging pieces.

The stored FEN follows the first move of the CSV row, as specified by Lichess. Each included line was legally replayed, and the mate-in-two pack was checked for a unique first move that forces mate in two. Duplicate starting positions were excluded and SAN notation was generated from the recorded moves. The embedded TSV contains the pack, source ID, rating, starting FEN, solution in UCI, and the solution in SAN. Its SHA-256 is `4d59e4ebb35c465b6b06c6a43f8f617a8615db11892f941fb16178112eff542a`. [Export format](https://github.com/lichess-org/database/blob/400f124a43200857be9f78ca781ebbbba01b4ced/web/index.html.tpl#L153-L173) · [Pack data](../src/BlunderKind.Training/Puzzles/Lichess.tsv)
