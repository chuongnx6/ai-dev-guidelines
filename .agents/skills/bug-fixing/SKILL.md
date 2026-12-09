---
name: bug-fixing
description: "Use whenever something does not work as expected: a bug report, an exception or stack trace, a crash, a failing test or build, wrong results, a feature that 'stopped working', or a previous fix that did not help. Use it before proposing any fix, even when the cause looks obvious. Finds the root cause first, then makes one minimal fix and proves it. Combine with the language and domain skills (csharp-coding, wpf-coding, autocad-api, csi-api, excel-automation)."
---

# Bug Fixing

Find the root cause before changing code. A fix for a symptom moves the bug somewhere else and costs another round with the user. Adapted from obra/superpowers `systematic-debugging`, trimmed for desktop apps that talk to host programs (CAD, CSI, Office), where the agent often cannot run the program itself.

**Rule:** no fix without a stated root cause backed by evidence. If you cannot find one, say so and gather evidence instead of guessing.

## 1. Understand the failure

- Read the whole error: message, exception type, inner exception, HResult, stack trace with file and line. Errors often name the cause.
- Pin down expected vs. actual behavior, in the user's terms.
- Get the exact steps, data, and environment: program and version, target framework (net48 vs. net8), 32/64-bit, user's units and culture, admin or not. "Works on my machine" bugs live here.
- Check what changed: `git log` / `git diff` since it last worked, package updates, a newly installed program version (a CSI or AutoCAD update can re-register COM libraries).

## 2. Reproduce, or collect evidence

- If you can run it (unit test, console, build): reproduce it reliably first. Write the smallest failing test or script when the code allows it.
- If it needs a host program you cannot run: do not guess. Ask the user for the log or stack trace, or add targeted logging at each boundary (UI → service → adapter → host API: values in, values out, return codes, thread apartment) and give the user exact steps to run once. One run with good logs beats three guessed fixes.
- Intermittent? Look for timing, threads, events firing twice, cached state, COM objects used after release, or reload cooldowns.

## 3. Trace to the source

- Follow the bad value backwards through the call stack until you find where it is first wrong. Fix there, not where it finally throws.
- Find similar code in the solution that works and list every difference, however small (units, culture, thread, open mode, ref array init, order of calls).
- Check the domain skill's checklist: most host-API bugs are a known pitfall (thread affinity, missing document lock, unit scope, unchecked return code, culture parsing, type library mismatch).

## 4. Hypothesis

- State one hypothesis: "X is the root cause because Y (evidence)."
- Test it with the smallest change or one extra log line. One variable at a time.
- Wrong? Drop it, form a new one. Do not stack a second change on the first.
- Do not know? Say "I don't understand X yet" and get more evidence.

## 5. Fix and prove

- Write a failing test first when the code is testable; otherwise write down the manual check that failed before and must pass after.
- Make one minimal fix at the root cause. No unrelated refactoring, renames, or "while I'm here" changes. Keep existing behavior everywhere else.
- Verify: the failing check now passes, related tests still pass, the build is clean for every target framework. If the fix needs the host program, give the user the exact steps and say it is not yet verified there.
- Look for the same bug elsewhere (same pattern, copied code) and list it; fix those only if the user agrees.

## Three failed fixes: stop

If three fixes have not solved it, or each fix shows a new problem somewhere else, stop fixing. The design is likely wrong (shared state, wrong thread model, wrong API approach). Summarize what you tried and learned, and propose a redesign or a different approach for the user to decide (use the `intent-first-design` skill's Advise mode).

## Report

Keep it short:

1. **Cause:** one or two sentences, with the evidence (log line, stack frame, failing test).
2. **Fix:** what changed and why it is the root cause, with file:line.
3. **Verified:** what was actually run and the result; what still needs the user to check (e.g. inside AutoCAD/ETABS).
4. **Same pattern elsewhere:** if any.

## Red flags

Stop and go back to step 1 when you notice:

- "Let me just try changing X and see."
- Proposing a fix before reading the full stack trace or log.
- Several changes in one attempt.
- Wrapping the failure in `try/catch` to hide it, adding a retry, `Thread.Sleep`, or a null check without knowing why the value is null.
- "One more attempt" after two failed fixes.
- Claiming it is fixed without having run anything.

When investigation shows the cause is truly external (host program bug, environment, timing), document what you checked, handle it clearly (message that tells the user what to do, retry with a limit, logging), and say so.
