# BlunderKind coding style

Apply this guide to production code, tests, examples, and project files. Use the root `.editorconfig` for mechanical formatting.

Match the project owner's established coding style. Use nearby well-maintained code as a reference for naming, type choices, layout, and how methods are organized. Review the formatting of changed files before handing off a change and keep unrelated formatting out of the diff.

## Layout and names

- Use four spaces, file-scoped namespaces, using directives outside namespaces, and Allman braces for block bodies. A clear single-statement guard may omit braces if its body is on the next line.
- Put one statement or declaration on each line. Use white space to separate members and logical steps. Wrap long signatures, calls, and initializers at logical boundaries.
- Use explicit local types by default. Allow `var` when the type is immediately obvious from the initializer or when an anonymous type requires it. Use target-typed `new()` when the declared type is clear.
- Use descriptive names, PascalCase for types and members, camelCase for parameters and locals, and `_camelCase` for private and protected backing and dependency fields. Prefix interfaces with `I`.
- In larger classes, use `Fields`, `Constructors`, `Properties`, and `Methods` regions in that order. Omit empty regions and group related members together.

## Implementation

- Keep each file focused. Prefer early guards and straightforward control flow. Use expression bodies for simple forwarding methods or calculations and block bodies for multi-step work.
- Keep dependencies explicit. Use modern C# features when they improve readability. Introduce abstractions to clarify responsibilities or remove meaningful duplication.
- Keep asynchronous I/O asynchronous and pass cancellation through where supported.
- Comment only when a reason, invariant, or ownership rule needs explanation. Add brief XML documentation where a public contract needs clarification.

## Analyzer-safe conventions

- Use `_camelCase` for private and protected backing and dependency fields.
- Prefer collection expressions or collection initializers for collection creation when they improve clarity and the target type is apparent.
- Place `CancellationToken` as the final parameter on methods that accept it. Preserve existing public signatures with a compatibility overload when reordering is necessary, and update all call sites.
- Mark methods and local functions `static` when they do not use instance state.
- Use direct indexing for indexable collections instead of LINQ methods such as `FirstOrDefault`, `Count`, or `Last` when direct access expresses the operation more clearly.
- Prefer a concrete internal collection type (List<T>, Dictionary<TKey,TValue>, or an array) when the implementation does not require an abstraction and the analyzer identifies a runtime benefit.
- Use primary constructors only when they reduce ceremony and make the constructor dependencies or contract clearer; otherwise use a conventional constructor.

## Validation

- When tests are added, prefer xUnit. Use behavior-oriented names such as `Method_Scenario_ExpectedBehavior` and separate Arrange, Act, and Assert with blank lines.
- Build the affected solution and exercise changed behavior. Review the diff for unintended changes and unrelated formatting.
