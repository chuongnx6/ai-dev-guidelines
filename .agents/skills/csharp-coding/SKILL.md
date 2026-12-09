---
name: csharp-coding
description: "Use whenever you write, modify, or review C# code (.cs, .csproj), together with coding-principles and the project rules. Covers language-version limits, nullability, async/await, exceptions, IDisposable, collections and LINQ, culture-safe parsing, floating-point comparison, static vs instance, and naming."
---

# C# Coding

C#-specific guidance on top of `coding-principles`. Project rules (AGENTS.md, CLAUDE.md, .editorconfig) override this skill where they differ, for example on dependency injection, interfaces, or brace style.

## First, check what the project allows

Read the `.csproj` (and `Directory.Build.props` if present) before writing code:

- **Target framework.** .NET Framework 4.x and modern .NET (6, 8, ...) have different APIs. Do not use an API the target does not have (e.g. `ArgumentNullException.ThrowIfNull` needs .NET 6+).
- **LangVersion.** Projects targeting .NET Framework default to C# 7.3 unless `LangVersion` is set. Then records, `init`, file-scoped namespaces, switch expressions, and nullable annotations are not available.
- **Nullable** setting, **analyzers**, and `.editorconfig`: follow them and do not add new warnings.
- **Existing packages**: use the libraries already referenced (logging, JSON, Excel, MVVM) instead of adding new ones.

## Types

- `class` for things with identity, lifecycle, or owned resources.
- `record` (where available) or an immutable class for value-like data: results, DTOs, settings snapshots. `struct` only for small, immutable values.
- `sealed` for classes not designed for inheritance.
- Stateless operations: `static` methods in a static class. State, resource ownership, or identity: an instance class. Avoid mutable static fields.
- Interfaces only at real boundaries or with more than one implementation; follow the project rules on DI.
- Avoid `dynamic` and `object` in business logic; prefer generics or explicit types. Use properties, not public fields.

## Nullability

- With nullable enabled: declare non-nullable by default, check for null at entry points, and trust the annotations inside.
- Use `is null` / `is not null`. Avoid the `!` operator except where you can state why the value cannot be null.
- Prefer returning an empty collection over `null`.

## Async and threading

- Async all the way: do not block on tasks with `.Result` or `.Wait()`; it can deadlock on a UI or host thread.
- `async void` only for event handlers; wrap their body in try/catch, since exceptions there crash the process.
- Pass a `CancellationToken` through long-running operations and honor it.
- `ConfigureAwait(false)` is for library code that never touches UI or a host application's API after the await. Code that must continue on the UI or host thread must not use it.
- Long CPU work goes off the UI thread (`Task.Run`), but calls into thread-affine APIs (UI, many host application APIs, COM) stay on their thread.

## Exceptions

- Throw specific exception types with a message that states the bad value and the expectation. `ArgumentException` family for invalid arguments, `InvalidOperationException` for wrong object state.
- Rethrow with `throw;`, never `throw ex;` (it loses the stack trace).
- No empty `catch` blocks. Catch broad `Exception` only at boundaries (command entry, event handler) to log and show a message.
- Do not use exceptions for expected outcomes (e.g. "not found"); return a result such as `bool TryX(out ...)`, a nullable, or a small result type.

## Resources and interop

- Use a `using (...) { }` block for every `IDisposable` you create and own, rather than a `using var` declaration: the braces show exactly where the resource is released, which matters for transactions, locks, and COM objects. Follow a different convention only where the existing file does. Do not dispose objects you did not create unless the API says you own them.
- Implement `IDisposable` only when the class owns disposable resources.
- COM objects: release what you acquire, in a `finally`, and keep their lifetime short.

## Collections and LINQ

- Expose `IReadOnlyList<T>` / `IReadOnlyCollection<T>` from APIs; accept the least specific type you need (`IEnumerable<T>`) for inputs.
- Do not enumerate an `IEnumerable<T>` more than once; materialize with `ToList()` when you need multiple passes or a count.
- LINQ for clarity; a plain loop in hot paths or when it reads better.
- `Dictionary.TryGetValue` instead of `ContainsKey` followed by the indexer.

## Strings, numbers, and culture

- Parse and format numbers and dates in files, config, and data exchange with `CultureInfo.InvariantCulture`; user-facing display uses the current culture. A machine with a comma decimal separator (e.g. vi-VN) silently breaks culture-default `double.Parse` and `ToString`.
- Compare strings with an explicit `StringComparison` (`Ordinal` / `OrdinalIgnoreCase` for identifiers, names, keys).
- `StringBuilder` for string building in loops; interpolation otherwise.
- Compare `double` values with a tolerance, never with `==`. Define the tolerance as a named constant with its unit.
- `decimal` for money; `double` for measurements and geometry.

## Naming

- PascalCase for types, methods, properties, constants; camelCase for locals and parameters; `_camelCase` for private fields unless the codebase does otherwise; `I` prefix for interfaces; `Async` suffix for async methods.
- `nameof(...)` instead of string literals for member names.

## Tests

- Use the test framework and assertion style already in the solution.
- Test names describe behavior (`Method_ExpectedResult_WhenCondition`).
- Keep logic that can be tested (calculations, parsing, mapping) separate from code that needs a UI or host application, so it can be unit tested.

## Verify

- Build the affected projects and check that no new warnings appeared. The user builds in Visual Studio; from the command line `dotnet build` works for SDK-style projects, but use Visual Studio's MSBuild (Developer Command Prompt, `msbuild`) for old-style `.csproj` files, `COMReference` items, or anything that fails only under `dotnet build`. Build every target framework.
- If you cannot build (no SDK, not on the user's machine), say so and give the user the exact project and configuration to build in Visual Studio.
- Run the related tests if any exist; report the actual result.
