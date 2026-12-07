# 0002 — Module and data boundaries

**Status** Accepted, 2026-12-07

Use a modular monolith. Domain owns chess rules and is independent of the engine, UI, databases and platforms. Application owns use cases and contracts. Implement integration concerns in the engine, intelligence, training or persistence modules, with platform composition in the hosts. Use SQLite with EF Core for local storage and PGN/FEN for interchange. Delay service abstractions until concrete use cases need them. [Architecture](../Architecture.md)
