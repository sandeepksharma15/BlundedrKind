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
