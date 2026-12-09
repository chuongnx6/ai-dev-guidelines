---
name: code-review
description: "Use whenever you are asked to review code: a diff, a commit, a branch, a pull request, pasted code, or code another agent or person wrote, and before calling your own larger change finished. Reviews correctness, readability, design, security, and performance, verifies each finding, and labels it by severity. Combine with coding-principles and the language and domain skills (csharp-coding, wpf-coding, autocad-api, csi-api, excel-automation)."
---

# Code Review

Find the problems that matter, prove they are real, and say how to fix them. Adapted from addyosmani/agent-skills `code-review-and-quality`, trimmed for a personal C# solution.

**Standard:** approve a change that clearly improves the code and follows the project rules, even if you would have written it differently. Do not invent findings; "no issues found" is a valid result.

## 1. Context first

- What is the change meant to do? Read the request, brief, plan, or commit message. Without the intent you cannot judge correctness.
- Know exactly what you review: the diff and its base (`git diff <base>...HEAD` or the pasted code). Check `git status` so uncommitted edits do not mix in.
- Read the project rules (AGENTS.md) and the skills for the languages and host APIs the change touches.

## 2. Tests and verification

- Are there tests or written manual checks for the new behavior and its failure paths? Would they fail if the change were wrong? When you can run them, invert one new condition and see whether a test catches it; if none does, name the missing test.
- What did the author actually run (build per target framework, tests, a run inside AutoCAD/ETABS)? Note what is still unverified.

## 3. Five axes

Go through each changed file:

1. **Correctness:** matches the intent; null/empty/boundary values; error paths, not just the happy path; off-by-one; state left half-changed after a failure.
2. **Readability and simplicity:** clear names, flat control flow, no clever tricks, no dead code or leftover debug output, no abstraction without a second use.
3. **Design:** follows existing patterns; logic in the layer that owns it; reuses the existing helper instead of a near-duplicate; does a refactor remove complexity or only move it?
4. **Security:** input from users, files, and external programs validated at the boundary; no secrets in code or logs; parameterized queries and safe paths.
5. **Performance:** per-item calls where a bulk call exists, repeated full reads in loops, work on the UI thread that blocks it, large allocations in hot paths.

### Checklist for this kind of codebase

Mention only what applies:

- Host APIs called on the right thread (UI/STA or AutoCAD main thread); no host calls from `Task.Run` or background handlers.
- Every return code or `PromptStatus` checked; cancel handled as a normal outcome.
- COM objects released; transactions committed or aborted; documents locked when outside a command.
- Units and tolerance explicit; `CultureInfo.InvariantCulture` for parsing and formatting data.
- `async void` only for event-like entry points, with exceptions caught.
- `IDisposable` in `using (...) { }` blocks; event handlers unsubscribed.
- net48 builds: no API or language feature the TFM lacks.

## 4. Verify every finding

Before reporting a finding, check the callers, guards, and tests that reach the code. Drop it if they rule it out. Mark problems that already existed before this change as **pre-existing**, separate from regressions the change introduces.

## 5. Report

Lead with what matters: correctness and security first, then design problems, then the rest. A few well-founded findings beat a long list.

Label each finding:

| Label | Meaning |
| --- | --- |
| **Critical** | Broken behavior, data loss, crash, security hole: must fix |
| *(no label)* | Should fix before the change is done |
| **Consider** | Worth doing, optional |
| **Nit** | Style or taste, optional |
| **Pre-existing** | Not caused by this change; fix separately if wanted |

For each finding give: `file:line`, what is wrong, why (the evidence), and the fix. For a structural problem name the move, not just the smell: replace a chain of conditionals with a lookup or a type, collapse duplicate branches, separate orchestration from calculation, move feature logic out of a shared module, reuse the existing helper, delete a pass-through wrapper, split a large file.

End with one line: what was verified (built, tests run, read only) and what was not.

## When the change is too big to review

Around 300 changed lines is still one sitting; near 1000 lines or several unrelated changes in one diff, say so and suggest splitting (refactor separate from behavior change, one feature slice at a time). Review the riskiest part first.

## Do not

- Rewrite the code yourself unless asked; review means findings and fixes.
- Block on personal style the project rules do not require.
- Delete code you think is dead without asking; list it instead.
