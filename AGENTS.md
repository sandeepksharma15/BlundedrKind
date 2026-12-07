# BlunderKind agent instructions

Before editing code, read [.editorconfig](.editorconfig), the [coding style](docs/development/CODING_STYLE.md), and the [project memory](docs/development/PROJECT_MEMORY.md). Inspect the relevant source, tests, and configuration.

- Confirm the scope of substantial changes and resolve material ambiguity before implementation.
- Write and format code in the project owner's established style. Follow the coding guide and `.editorconfig`, and use nearby well-maintained code as the model for choices the guide leaves open.
- Preserve established chess and application behavior. Prefer the smallest complete change and use existing conventions.
- Build the affected solution, run relevant tests or a smoke check for changed behavior, and review the diff. Report what was verified.
- Update project memory when an agreed decision or durable constraint would help future work.
