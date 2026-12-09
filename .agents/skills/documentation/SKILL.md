---
name: documentation
description: "Use whenever you create, update, or review a README (solution root or per project), or write or review doc comments (C# XML docs such as /// summary, param, returns, exception, inheritdoc; docstrings; JSDoc) and code comments in any language, including after a code change that may have made them outdated. Covers what a README contains, keeping docs true to the code, when doc comments are worth writing and how, and C# GenerateDocumentationFile settings. Combine with coding-principles and the language and domain skills."
---

# Documentation

READMEs and doc comments that a developer (or an agent) can trust. The rules in `AGENTS.md` (Code Comments, Read README first, Report outdated READMEs, Sync docs on code edits) override this skill; this skill says how to follow them.

## Principles

- **The code is the source of truth.** Every statement in a README or doc comment must match the code as it is now: names, signatures, defaults, units, file paths, commands, target frameworks. Check each one in the code before writing it. A fact you could not check gets the "(unverified)" tag, or stays out.
- **Write for the next maintainer:** what it is for, how to use it, what is not obvious (threads, units, host requirements, resource ownership, side effects). Not a narration of the implementation.
- **Short and current beats long and stale.** Do not document what the code or a name already says. Remove text that no longer holds instead of adding a correction next to it.
- **Same change:** when code changes what a README or doc comment says, update it in the same change (see `AGENTS.md`). When you find a stale README or comment you are not changing, report it to the user.
- English, Markdown not hard-wrapped (one line per paragraph or list item), as the project's other docs.

## README

### Where

- **Solution root:** what the solution is, a table of its projects, requirements, build, and the main usage path.
- **One per project** that someone uses or changes on its own (libraries, adapters, plugins, apps). Tiny internal projects can be a row in the root table instead.
- Link between them with relative links (`[Logging](src/Shared/X.Logging/README.md)`) rather than repeating content.

### Sections (keep the ones that apply, in this order)

| Section | Content |
| --- | --- |
| Title + one or two sentences | Project name; what it does and for whom. For an internal library: "Internal library for ...". |
| Projects (root only) | Table: project (linked), target, status (`Implemented`, `Partial`, `Empty`/planned), purpose in one line. |
| Requirements | OS, SDK, target frameworks, host programs and versions (AutoCAD, ETABS, Excel), thread rules (STA, UI thread). |
| Integration | How another project uses it: project reference, entry type, what it accepts and returns. |
| Usage | Short, compilable examples of the main paths, then the rules a caller must know (units, nulls, disposal, threads). Subsections per scenario. |
| API / Configuration | Only what a caller sets or calls and cannot learn from IntelliSense: settings files, environment, defaults, log locations. |
| Build | The exact command from the repository root, and where the output goes. |
| Deployment / Release | If it ships on its own; see `release-packaging`. |

Status words and "Planned" rows must match the code: a project with no code is `Empty`, not `Implemented`.

### Writing a new README

1. Read the project: `.csproj` (target frameworks, references, output type), public types, entry points, config files, existing tests.
2. Write the sections above from what you read. Every example must use real type and member names; build it or copy it from working code or a test.
3. Run the Build command you wrote. If you cannot, say so in your report, not in the README.
4. Add the project to the root README's table.

### Updating a README

- After a code change: search the READMEs for the names you changed (types, members, settings, commands, paths) and fix each hit.
- When asked to review or refresh: check each statement against the code, list what was wrong in the report, and fix it. Do not restructure a README that is correct just to match the section list.
- Keep the user's own wording and order where it is still true.

## Doc comments (any language)

Doc comments are the comments tools show to callers: XML docs in C#, docstrings in Python, JSDoc/TSDoc, Javadoc. The same rules hold for all of them.

### When

Following `AGENTS.md`: document public APIs only when the comment adds something the signature does not say. Worth a comment:

- What the member does when the name alone is ambiguous, and what it returns in edge cases (null, empty, `false` and why).
- Units, coordinate systems, tolerances, valid ranges.
- Thread or host requirements (STA thread, AutoCAD document lock, UI thread).
- Errors or exceptions a caller is expected to handle.
- Resource ownership: who disposes or closes, what stays open.
- Side effects: writes to the model, saves files, changes host state or units.

Not worth a comment: a summary that repeats the name ("Gets the name." on `Name`), constructors that only assign, private members (use a normal comment for a non-obvious reason), and overrides or implementations that behave as the base says (inherit the base docs with the language's mechanism when the project already does, instead of copying the text).

### How

- Summary: one or two sentences, starting with a verb for functions ("Returns ...", "Restores ...") and a noun phrase for types and properties. Say what and when, not how.
- Parameters only when their meaning, unit, or allowed values are not obvious; once one parameter of a function is documented, document all of them.
- Return value when it has cases (null, false, empty) worth knowing.
- Errors the function raises on purpose and a caller should handle or avoid; not every error that might pass through.
- Longer constraints (threading, host behavior, performance) in a separate remarks part, not in the summary.
- Refer to code with the language's link syntax so renames are checked by tools.
- Follow the language's own doc format; the language skill (e.g. `csharp-coding`) or the section below gives the details.
- Keep the text true after every change to the member; a wrong doc comment is worse than none.

## C# XML documentation

- Tags: `<summary>`; `<param>`; `<returns>`; `<exception cref="...">`; `<remarks>`; `<inheritdoc/>` for overrides and implementations when the project uses it. Refer to code with `<see cref="Type.Member"/>`, `<paramref name="x"/>`, and `<see langword="null"/>` / `true` / `false`.

```csharp
/// <summary>
/// Restores the main window of the process if minimized and makes it the foreground window.
/// </summary>
/// <returns>
/// <see langword="false"/> when the process has exited, has no main window, or Windows refuses the
/// foreground change (allowed only while the calling process owns the foreground).
/// </returns>
public static bool BringToFront(int processId) {
```
### Build settings (C#)

- To get IntelliSense docs from a library in other projects of the solution, set `GenerateDocumentationFile` for libraries, and suppress the missing-comment warning so the "only when necessary" rule does not produce hundreds of warnings. A working solution does this once in `Directory.Build.targets`:

  ```xml
  <PropertyGroup Condition="'$(OutputType)' == 'Library'">
    <GenerateDocumentationFile Condition="'$(GenerateDocumentationFile)' == ''">true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);CS1591</NoWarn>
  </PropertyGroup>
  ```

- With the file generated, the compiler checks the docs: CS1572 (`<param>` for a parameter that does not exist), CS1573 (a parameter without `<param>` while others have one), CS1574 (`cref` not found), CS1734 (`paramref` not found). Treat them as bugs in the docs and fix them. Verified on 2026-12-10 (SDK 11, net8.0 and net48): these four appear and CS1591 stays silent with the settings above.

## Code comments

The rules are in `AGENTS.md` (Code Comments): explain why, not what; comment only when necessary; `TODO`/`FIXME`/`HACK`/`NOTE`/`WARNING` markers; no speculation. When reviewing, remove comments that narrate the code or no longer hold, and flag reasons that look invented.

## Verify

- Every name, command, path, and default in what you wrote was checked in the code; examples compile or come from working code.
- C#: build after changing XML docs with `GenerateDocumentationFile` on; no new CS1572, CS1573, CS1574, or CS1734 warnings.
- Links in READMEs point to files that exist (relative paths, correct case).
- Report what you changed, what you found stale but did not change, and anything tagged unverified.
