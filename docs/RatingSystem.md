# Rating system

## Local pilot

BlunderKind keeps separate Blitz, Rapid, and Classical Elo ratings for each profile. Each starts at 1200 and appears in Progress after the first eligible game in that pool. The first nine results in each pool are provisional. The pilot uses the standard Elo expected score `1 / (1 + 10^((opponent - player) / 400))` and adds `32 × (actual score - expected score)` per game. It retains the fractional rating and rounds for display. Built-in opponent estimates are working reference values pending calibration against human results in each pool.

Choose **Rated** in New Game for standard chess against a built-in Stockfish personality. Rated clocks are symmetric, and the selected preset determines the local pool.

| Pool | Eligible presets |
| --- | --- |
| Blitz | 3+2 and 5+3 |
| Rapid | 10+0, 10+5, 15+10, and 15 minutes with a 5-second delay |
| Classical | 30+0 and Classical Tournament |

Existing rated 10+5 games stay in Rapid. Chess Coach, legal-move markers, takebacks, and side swaps are disabled in Rated. Bullet, untimed, custom clocks, custom opponents, custom Elo, other engines, variants, Practice, and Unassisted are outside the pilot. A finished game counts once both players have moved. Unfinished games never change the rating. Each eligible result is recorded once in the same database transaction as the game save, with the opponent reference, rating pool, and pilot version. Profile backups carry the ordered result history.

Home recommends the lowest roster entry at least 50 Elo above the displayed rating in the most recently played rated pool. When the top entry is closer, Home suggests it if it is still stronger. The card opens Rated setup with that opponent and a preset for the same pool selected. The whole roster is available. The recommendation is hidden if there is no player rating or no stronger opponent in that pool.

New Game shows projected Elo changes for a win, draw, and loss against the selected opponent. The projections use the current rating in the selected pool, or 1200 for a pool with no previous results. The result and Performance History name the pool and show the rating before the game, the rating after it, and the difference between the displayed figures. The app reads these values in the order the results were recorded, so later games and saves leave earlier changes intact.

Evaluate Glicko-2 after calibration to represent rating deviation and volatility. An optional position assessment can inform the prior and opponent recommendation. Calibrated thresholds may support a rounded uncertainty range.

## Eligibility and inputs

- Count completed, unassisted standard games against fixed, calibrated computer opponents. Record win, draw or loss, opponent calibration version, time control and game identity.
- Hints, takebacks, evaluation, suggested moves and other material assistance make a game unrated. Persist the eligibility change through saves and restarts. Confirm the treatment of basic board cues and opening names during rating UX validation.
- Keep adaptive games unrated initially. Consider a fixed calibrated opponent selected before the game as a separate, eligible configuration after validation. Exclude local two-player, computer-vs-computer, abandoned games and imports from the initial estimate.
- Apply each result once even if completion is retried. Keep puzzle, lesson, opening and endgame skill metrics separate from playing strength. Revisit separate time-control pools when data supports them.

## Calibration and display

Use match results across opponent versions and playing strengths to check ordering, expected score and uncertainty. Compare simulated data and human playtests. Validate implementation against the published Glicko-2 worked example and test boundaries, inactivity, versioning and retries. Decide priors, rating periods, provisional thresholds and inactivity parameters using measured data.

### External reference range

Recruit consenting players with an established, recent FIDE rating in the discipline being modeled. Match their FIDE rating date and discipline to the playtest protocol. Collect unassisted BlunderKind results against fixed, versioned opponents. Keep player identities out of calibration artifacts and split the results by participant when fitting and validating the mapping.

Compare the calibrated estimates with the declared reference ratings on held-out players. Report error and interval coverage by skill band, and establish in advance how accurate the mapping must be before it can appear in the app. Display a dated estimate only within the range supported by the data. Cached engine settings, engine ratings, and model Elo labels are inputs to calibration. A FIDE rating comes from the relevant FIDE-rated competition. [FIDE rating regulations](https://handbook.fide.com/chapter/B022024)

### Time-control pools

Use one fixed clock and one documented opponent clock policy for each calibration study. Keep the exact initial time, increment or delay, opponent calibration version, and outcome reason in each game record used by the pilot. The pools and presets are local BlunderKind categories.

To assess another pool, gather paired results from the same players under both clocks. Compare a shared estimate with separate estimates on held-out players and record missing data, time forfeits, and uncertainty. Add a pool when it materially improves calibration and enough games are available to provide a useful uncertainty range. Otherwise keep that control unrated and avoid splitting a small sample.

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
