---
name: refactoring
description: "Use whenever the task is to restructure, clean up, simplify, split, rename, move, deduplicate, or modernize code that already works, without changing what it does: 'refactor this', 'clean up', 'simplify', 'this class is too big', 'split this file', 'remove duplication', 'migrate to the new pattern', 'port net48 code', or preparing code before adding a feature. Keeps behavior identical, works in small verified steps, and keeps refactors separate from feature and bug-fix changes. Combine with csharp-coding, wpf-coding, unit-testing, and the domain skills."
---

# Refactoring

Change the structure of working code without changing its behavior. The user should be able to trust that a refactor changed nothing they can observe. Partly adapted from addyosmani/agent-skills `code-simplification`. Project rules (AGENTS.md) win: no DI by default, interfaces only with a real benefit, static methods for stateless work.

## 1. Decide if and how much

- Name the goal in one sentence: what will be easier after this (reading, testing, adding feature X, removing duplication)? No goal, no refactor.
- If the scope is unclear or the change is large (several projects, a public API, a new pattern), use `intent-first-design` first and `writing-plans` for the steps. Small and clear: go ahead.
- Default scope is the code the task touches. List other candidates you notice instead of changing them.
- Do not refactor code you do not understand yet, code about to be rewritten, or hot paths where the simpler version would be slower without measuring.

## 2. Understand before changing (Chesterton's fence)

- Read the callers, the tests, the README, and `git log`/`git blame` for the code. Odd code is often a workaround: a host-API quirk, a thread rule, a COM release order, a culture fix. Keep it, or keep the reason in a comment.
- Write down the observable behavior that must stay: outputs, exceptions and messages, side effects and their order, files and logs written, what the host program sees (units restored, selection, document state).

## 3. Get a safety net

- Existing tests cover it: run them first and note the result.
- They do not: add characterization tests that pin today's behavior (even if odd) on the pure logic before moving it; see `unit-testing`.
- Code that only runs inside AutoCAD, ETABS, or Excel: write the manual check (steps, sample model or drawing, expected result) before changing anything, and keep the change mechanical.

## 4. Change in small steps

One kind of change per step, then build (every target framework) and test:

- Rename (symbol, file, namespace) with a tool, not by hand. If you edit files directly, search the whole solution including XAML, and suggest the user use Visual Studio's Rename (Ctrl+R, R) for public or widely used names.
- Extract method / extract class; inline a pass-through wrapper.
- Move logic to the layer that owns it; separate orchestration from calculation; pull pure logic out of host adapters and ViewModels.
- Replace a chain of conditionals with a lookup or a small type; collapse duplicate branches; reuse the existing helper instead of a near-copy.
- Split a large file or class by responsibility.
- Delete dead code only after confirming it is unused (search, including XAML bindings, reflection, and string-based names) and after asking.

If a step breaks the build or a test, revert that step; do not stack fixes on top. Commit or checkpoint after each green step when the user works with git. Above roughly 500 mechanical edits, use a tool (IDE refactoring, a script) instead of hand edits.

## Keep behavior: traps in this kind of code

- **Public surface:** public types, members, and names used by XAML, serialization, reflection, IPC contracts, settings files, or database table keys are behavior. Changing them needs the user's approval.
- **WPF:** renaming a property breaks `{Binding}` paths silently; search XAML and check Visual Studio's XAML Binding Failures window when debugging. Keep `PropertyChanged` names and command names in sync.
- **COM and host APIs:** keep the thread (UI/STA or AutoCAD main thread), the order of calls, transactions, document locks, unit scopes, and COM release in `finally`. Do not merge chained COM calls into one-liners.
- **Exceptions and messages:** same exception types and user-facing messages, unless changing them is the goal.
- **Async:** do not turn sync code async (or back) as part of a refactor; that changes threading and ordering.
- **Multi-target:** a newer C# or API feature must work on every target (net48 defaults to C# 7.3 unless LangVersion is raised).
- **Performance:** a cleaner loop that calls the host per item instead of in bulk is a regression.

## Do not over-simplify

- Inlining a well-named helper, merging unrelated logic, or chasing line count makes code harder to read. The test: would a new reader understand it faster?
- Do not add layers, interfaces, base classes, or patterns "for later". A refactor that adds more concepts than it removes is not a simplification.

## Keep it separate

A refactor and a behavior change are two changes, even in one session: do the refactor first, verify, then the feature or fix (or the other way round), and report them separately. Update comments and README sections the refactor makes outdated in the same change.

## Report

1. **Goal** and what changed structurally (files, types moved or renamed).
2. **Behavior preserved:** how it was checked (tests run with counts, build targets, manual checks done or still needed).
3. **Not changed:** candidates noticed but left alone, dead code found (awaiting approval), public names that would need approval.
