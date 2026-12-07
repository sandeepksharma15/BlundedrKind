# 0003 — Engine packaging, licensing and calibration

**Status** Open, 2026-12-07

- Windows x64 and Android x64 emulator UCI process execution are verified for local development. Review final distribution obligations and validate production Android packaging on physical ARM64 and 16 KB systems. Define iOS constraints when its host is scheduled. [Stockfish smoke test](../StockfishSmoke.md)
- Standard chess rules are covered by [decision 0004](0004-standard-chess-rules.md).
- Select the app license after reviewing exact distribution and packaging. Confirm the release app ID and supported OS/ABI matrix.
- Benchmark human-like move selection and fixed opponent calibration. Choose rating parameters and external calibration criteria using observed results.

See [Engine strategy](../EngineStrategy.md), [Licensing](../Licensing.md) and [Rating system](../RatingSystem.md).
