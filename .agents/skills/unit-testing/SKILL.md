---
name: unit-testing
description: "Use whenever you write, fix, review, or plan tests: unit tests, integration tests, a new test project, a failing or flaky test, 'add tests for this', test coverage, or making code testable. Covers what to test, structure and naming, xUnit/NUnit/MSTest usage, separating pure logic from code that calls external programs, integration tests that need a running host, and manual checks. Combine with csharp-coding and, for code that calls AutoCAD, ETABS/SAFE/SAP2000, or Excel, with that domain skill's Testing section."
---

# Unit Testing

Tests that catch real regressions, run fast, and do not need AutoCAD, ETABS, or Excel unless they are deliberately integration tests. Project rules (AGENTS.md) override this skill; the project favours no DI and few interfaces, so testability comes from structure, not from mocking frameworks.

## First, check what the solution already has

- Test project(s), framework (xUnit, NUnit, MSTest), assertion style, folder layout (usually mirrors `src/`), and naming. Follow them. Do not add a framework, mocking library, or assertion library without asking.
- Target framework of the test project vs. the code under test. A net10 test project does not prove the net48 build; say so when it matters.
- How tests are run: Visual Studio Test Explorer (the user's usual way), `dotnet test`, filters/categories. Tests you add must show up and pass in Test Explorer too (test SDK and adapter packages referenced).

## What to test

Test the code where mistakes are likely and cheap to catch:

- Calculations, unit conversion, tolerance and geometry comparisons, parsing and formatting (with `CultureInfo.InvariantCulture`), mapping between host data and DTOs, validation rules, naming/sanitizing rules, table and array shaping, ViewModel state and command `CanExecute` logic.
- Every bug fix: first a test that fails for the bug, then the fix (see `bug-fixing`).
- Boundaries and failure paths: empty, null, one item, the tolerance edge (just inside, exactly on, just outside), invalid input, duplicates, order.

Do not test: auto-properties, the framework itself, private methods directly (test them through the public behavior), or the host program's own behavior.

## Make code testable without DI

Split each feature into two parts:

1. **Pure logic** (static methods or small classes) that takes and returns plain data: coordinates, DTOs, arrays, strings, numbers. No host API types, no UI, no file system, no `DateTime.Now`. This is where most tests go.
2. **A thin adapter** that reads from the host, calls the pure logic, and writes back. Keep it so simple that reading it is enough; cover it with an integration test or a manual check.

When logic needs something external (time, a file, a host call), pass it in: a parameter, a `Func<...>` / `Action<...>` delegate, or a constructor argument. Introduce an interface only when there is a real second implementation, per the project rules. Never add a mocking framework just to fake a COM type.

## Structure and naming

- Name: `MethodOrBehavior_Condition_ExpectedResult` (or the project's pattern), e.g. `Find_PointOnToleranceEdge_Matches`.
- Arrange-Act-Assert, separated by a blank line. One behavior per test; several asserts are fine when they check one outcome.
- Use data-driven tests (`[Theory]` + `[InlineData]`, `[TestCase]`, `[DataRow]`) for tables of inputs, especially units and tolerances.
- Compare doubles with a precision or tolerance (`Assert.Equal(expected, actual, precision)`), never exact `==` on computed values.
- Test data is small and written in the test. Larger fixtures (a sample table, a DWG, an EDB) live in a `TestData` folder copied to the output.
- No logic in tests (loops that compute the expected value, `if` branches); a test that needs a comment to follow is too complex.

## Isolation

- Tests must not depend on order or on each other.
- Static or global state (loggers, caches, environment variables, culture): save and restore it in the test or a fixture, and disable parallel runs for that group (xUnit: `[Collection]` with `DisableParallelization = true`).
- Temporary files go in a fresh temp folder that the test deletes.
- Set the culture explicitly in tests that parse or format numbers, and add a case with a comma-decimal culture (e.g. `vi-VN`) for parsing code.

## Tests that need an external program

Integration tests talk to a real AutoCAD, ETABS/SAFE/SAP2000, or Excel. They are slow, need the program installed (and often running), and can change the user's open model. Rules:

- Keep them in a separate project or mark them with a category/trait (e.g. `[Trait("Category", "Integration")]`), and leave them out of the default run (`dotnet test --filter "Category!=Integration"`; in Test Explorer group or filter by Traits).
- Skip with a clear reason when the program is not available instead of failing.
- Work on a copy of a small sample model or drawing, never on the user's open file; leave units, selection, and lock state as they were.
- **STA tests** (COM such as Excel and CSI, WPF windows): xUnit v2 runs a plain `[Fact]` on an MTA thread. Use `Xunit.StaFact` (`[StaFact]`, or `[WpfFact]` for WPF objects): version 1.x for xUnit v2, 4.x only for xUnit v3, because 4.x brings `xunit.v3.core` and clashes with xUnit v2. Without that package, run the body on a thread with `SetApartmentState(ApartmentState.STA)`, `Join` it, and rethrow its exception with `ExceptionDispatchInfo.Capture(ex).Throw()`. Verified on 2026-12-10 with xUnit 2.9.3 and Xunit.StaFact 1.2.69, net48 and net8.0-windows.
- Host-specific setup (threads, how to start or attach, what cannot run outside the host) is in the `Testing` section of `autocad-api`, `csi-api`, and `excel-automation`.

When no automated test is practical, write the manual check in the report or the PR: steps, input model/drawing, expected result. Report it as not run until the user runs it.

## Running and reporting

- Run the tests you wrote or touched, then the related project. Fix the code, not the test, unless the test is wrong; never delete or skip a failing test to get green.
- Check that a new test can fail: break the condition it covers once (or run it before the fix) and see it go red.
- Report what was run and the result (passed/failed counts), which target framework, and what still needs a manual or integration check.

## Red flags

- A test that passes before the fix it is meant to prove.
- Tests that need AutoCAD/ETABS/Excel running but are in the default run.
- Mocking a COM or host API type instead of extracting the logic.
- `Thread.Sleep` to wait for something; wait for the condition or redesign.
- Asserting on a whole log message or UI string when only one value matters.
