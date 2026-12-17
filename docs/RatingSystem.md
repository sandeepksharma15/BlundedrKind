# Rating system

Maintain an internal estimate per local player. Evaluate Glicko-2 as the initial model so the app can represent rating, deviation and volatility. Start with a documented prior when a player skips assessment. An optional position assessment can inform the prior and opponent recommendation, then completed eligible games refine the estimate. Display a provisional indicator and a rounded uncertainty range based on calibrated thresholds.

## Eligibility and inputs

- Count completed, unassisted standard games against fixed, calibrated computer opponents. Record win, draw or loss, opponent calibration version, time control and game identity.
- Hints, takebacks, evaluation, suggested moves and other material assistance make a game unrated. Persist the eligibility change through saves and restarts. Confirm the treatment of basic board cues and opening names during rating UX validation.
- Keep adaptive games unrated initially. Consider a fixed calibrated opponent selected before the game as a separate, eligible configuration after validation. Exclude local two-player, computer-vs-computer, abandoned games and imports from the initial estimate.
- Apply each result once even if completion is retried. Keep puzzle, lesson, opening and endgame skill metrics separate from playing strength. Revisit separate time-control pools when data supports them.

## Calibration and display

Use match results across opponent versions and playing strengths to check ordering, expected score and uncertainty. Compare simulated data and human playtests. Validate implementation against the published Glicko-2 worked example and test boundaries, inactivity, versioning and retries. Decide priors, rating periods, provisional thresholds and inactivity parameters using measured data.

An approximate FIDE-equivalent range is a future display gated on empirical calibration against relevant rated human players. Treat the engine's configured strength as an input to internal calibration.

[Mark Glickman's Glicko-2 worked example](https://glicko.net/glicko/glicko2.pdf)

## Ranked custom positions

The app currently offers custom FEN starts under Practice and Unassisted. It stores the starting FEN and match settings with the game. The first custom-position rating experiment depends on a working, calibrated standard-game rating because that estimate gives a baseline for measuring position effects. A separate provisional custom-position estimate would keep results from the experiment out of the standard pool.

An edited board can be legal and still guarantee an outcome. For example, Stockfish 17.1 at depth 8 found mate in one with White to move from `7k/5K2/6Q1/8/8/8/8/8 w - - 0 1`. With Black to move, the same layout is already stalemate. Positional advantage, who moves first, and the player’s assigned color all affect the result.

### Eligibility for a pilot

- Start with a reviewed, versioned catalog of standard-chess positions with known provenance. Require a legal, reachable position with both sides able to play and verify that the position carries the intended castling, en passant, and draw-counter state. Reject terminal positions, known short forced wins, and positions with little variation in measured outcomes. Exact FEN validation alone cannot establish those properties.
- Choose the position at random from the eligible catalog and assign the human each color equally often. Use a fixed opponent calibration and one time control. Avoid presenting the exact position or allowing a redraw before the match is committed. Count completed unassisted games only. Track abandoned starts separately so selective quitting is visible.
- Persist the catalog version and position ID, initial FEN, human color, opponent calibration, time control, eligibility, and final result with the game ID. Apply at most one update per game. Keep imports and arbitrary edited starts eligible for practice. Before supporting player-authored positions in a rated pool, require them to pass the same review and held-out calibration and enter the random assignment pool.

### Calibration and release criteria

Collect paired games from the same positions with the human assigned White and Black in separate matches. Spread measurements across opponent levels and human skill bands. Use engine games to identify forced or highly uneven starts and human playtests to estimate the effect on actual scores.

Compare expected scores from the standard-game model with a model that also accounts for position, player color, and skill band. Fit on a subset of participants and positions. Hold out both players and related positions when checking generalization. Report prediction error, observed and expected scores by side and skill band, and the average rating change for paired results. Before collecting pilot results, agree on acceptable error, uncertainty and rating drift, and how much evidence a position needs. Keep a position unrated when its estimate is too uncertain or predictions remain biased for either color.
