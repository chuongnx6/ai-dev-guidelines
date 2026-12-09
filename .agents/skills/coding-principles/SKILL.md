---
name: coding-principles
description: "Use whenever you write, modify, or review code in any language, together with the language skill (e.g. csharp-coding) and the project rules. Covers simplicity, naming, function and file size, error handling, input validation, side effects, security basics, testing, and a done-checklist."
---

# Coding Principles

General rules for any language. Language skills add idioms on top; project rules (AGENTS.md, CLAUDE.md, .editorconfig) override both when they differ.

## Before writing

- Read the surrounding code first and match its conventions: naming, file layout, error handling, logging, test style. Consistency with the codebase beats a "better" style applied to one file.
- Find what already exists before adding something: a helper, an extension method, a similar feature to copy the shape of.
- Change only what the task needs. No drive-by refactors, renames, or reformatting of untouched code; they hide the real change in the diff.

## Simplicity

- **KISS:** the simplest solution that actually works. Clarity over cleverness.
- **YAGNI:** no feature, option, or abstraction before it is needed. No interface extracted from a single implementation, no factory for one product, no setting for a value that never varies, unless it is a deliberate boundary (e.g. isolating an external system you must fake).
- **DRY when the repetition is real:** extract shared logic once the same rule appears in two or three places and would change together. Two pieces of code that merely look alike but change for different reasons stay separate.
- No premature optimization: measure first, then optimize the measured hot spot.

## Names and structure

- A name says what the thing holds or does without a comment. Booleans read as claims (`isValid`, `hasResults`). Avoid abbreviations except well-known ones.
- Functions do one thing. Prefer under ~50 lines; split when a function needs section comments to be followed.
- Early returns over deep nesting; more than three or four levels is a smell.
- Named constants for meaningful numbers and strings (limits, tolerances, keys), with the reason for the value when it is not obvious.
- Files are cohesive: one main type or concept. Organize by feature rather than by technical kind when the codebase allows. Around 400 lines is typical; past ~800 lines, look for a split.

## Data and side effects

- Do not mutate inputs the caller still owns; return a new value or make the mutation obvious from the method name and signature.
- Keep side effects (I/O, UI, external API calls, global state) at the edges; keep calculations pure where practical so they are easy to test.
- Whoever creates a resource (file, connection, transaction, COM object) owns its release. Make ownership clear and release deterministically.
- Avoid global mutable state. Shared state across threads needs an explicit synchronization strategy.

## Errors and validation

- Never swallow errors silently. Either handle them (recover, retry, fall back) or let them propagate with context.
- Catch at the level that can act: usually the boundary (command entry point, event handler, request handler), where you log details and show the user a clear, non-technical message.
- Validate at system boundaries: user input, files, external APIs and applications. Fail fast with a message that says what was wrong and what was expected. Inside the boundary, trust validated data instead of re-checking everywhere.
- When fixing a bug, find the cause, not the symptom. If the fix belongs in a shared function, fix it there once instead of guarding every caller; check the other callers.

## Refactoring and simplifying

Cleaning up, restructuring, or simplifying code that already works: use the `refactoring` skill. The short version: behavior stays identical, one step at a time, and never mixed with a feature or a fix.

## Security basics

- No secrets (keys, passwords, connection strings) in source code or committed config.
- Parameterized queries; never build SQL, shell commands, or paths by concatenating untrusted input.
- Validate and normalize file paths from users or external data.
- Do not log secrets or personal data.

## Testing and verification

Writing or fixing tests in depth: use the `unit-testing` skill.

- Test behavior, not implementation details. Name tests after the behavior: `ReturnsEmptyList_WhenNoBeamsSelected`.
- Arrange-Act-Assert structure; one reason to fail per test where practical.
- Cover the failure paths and edge cases (empty, null, boundary values, invalid input), not only the happy path.
- Fix the code, not the test, unless the test is wrong.
- Where automated tests are not practical (UI, code that only runs inside a host application), write down the manual check: steps, input, expected result. Report what was actually run; never claim a check that was not run.

## Comments and documentation

- READMEs, doc comments (C# XML docs, docstrings, JSDoc), and code comments, in any language: use the `documentation` skill.

## Done checklist

Before calling the change complete:

- [ ] It builds with no new warnings, and the relevant checks were run.
- [ ] Names are clear; no function or file grew past the limits above without reason.
- [ ] Errors are handled or propagated, never swallowed.
- [ ] Inputs from outside are validated at the boundary.
- [ ] No debug leftovers, commented-out code, or unused usings/imports.
- [ ] Comments, doc comments, and READMEs touched by the change are still accurate (see `documentation`).
- [ ] The diff contains only what the task needed.
