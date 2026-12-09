---
name: writing-plans
description: Use when an approved design brief or spec describes a multi-step change (several files or projects, a new command or workflow, a new data format) and implementation has not started yet, or when the user asks for an implementation plan, task breakdown, or a step-by-step rollout.
---

# Writing Plans

A plan is the set of decisions the implementer cannot make alone: which files, which names and signatures, which values from the brief, and how each step is verified. Write it for a capable developer who has not seen this conversation or this codebase. They write idiomatic code once they know the exact interface; what they cannot know is what was decided.

Usually this follows `intent-first-design`: the brief says *what* and *why*, the plan says *how, in which order, and how we know each step works*. If no approved brief exists and the request is unclear, clarify first.

Project rules (AGENTS.md, CLAUDE.md) decide the language, conventions, build commands, and how much testing is possible. Domain skills add their own checks.

## When to skip

- Small changes (one or two files, obvious order): the brief is enough.
- The user wants to proceed without a written plan: state the order of work in two or three lines and start.

## Scope check

If the brief covers several independent parts, propose one plan per part, each leaving the solution buildable and usable on its own.

## Steps to write the plan

1. **Map the files first.** List every file to create or modify and what each is responsible for. Follow existing patterns; do not restructure code the brief did not ask to change.
2. **Cut tasks.** A task is the smallest unit that ends in something verifiable (it builds, a test passes, a command produces the expected result). Fold setup and docs into the task that needs them.
   - Slice vertically: each task delivers one working path end to end (read input, process, output) rather than "all data classes", then "all logic", then "all UI". A vertical slice can be checked on its own.
   - Split a task that touches more than about five files or needs more than three acceptance checks to describe.
3. **Order tasks.** Dependencies first, the riskiest or most uncertain task early (fail fast), and every task leaves the solution building. For plans over three tasks, add a checkpoint every two or three tasks: build, run the main flow end to end, and show the user before going on.
4. **Write each task** with the template below.
5. **Self-review** (below), fix inline.
6. **Hand over**: show or link the plan, ask the user to confirm it before implementation, and recommend how to execute it.

## Plan template

```markdown
# <Feature> Implementation Plan

**Goal:** <one sentence>
**Brief:** <link or path to the design brief, or the brief inline if short>
**Approach:** <2-3 sentences>

## Global constraints
<Project-wide requirements copied exactly: framework, API versions, naming,
dependencies allowed. One line each.>

## Risk focus
<Up to five inputs or conditions the brief implies but no task tests yet,
most likely to bite first (empty input, missing file, wrong units, cancelled
command...). One line each with the expected behavior. Add a check for each
to the task that owns the code.>

---

### Task N: <name>

**Files:**
- Create: `path/to/NewFile.cs`
- Modify: `path/to/Existing.cs` (method `Foo`)

**Interfaces:**
- Uses: <signatures from earlier tasks>
- Provides: <exact names, parameters, return types later tasks rely on>

- [ ] Step 1: <one action with a checkable result>
- [ ] Step 2: ...
- [ ] Verify: <command to run, or manual check, and the result that means it passed>
```

## What a step contains

A step is done when the implementer can write exactly one reasonable thing from it.

- **Code step:** the exact signature, the file, and the values the brief pins. The implementer writes the body. Include a body only for an algorithm the signature does not determine.
- **Test step** (where automated tests are possible): the test name and its assertions with the exact expected values.
- **Verification step:** the command (build, test run) or the manual check (e.g. run the command in the host application on a given sample file) and what a pass looks like. Never claim a check passed unless it was run.
- **Reference to another task:** point to its Interfaces block; do not repeat its code.

Two failures to avoid: lines that decide nothing ("handle edge cases", "add validation", "TBD") and a plan longer than the code it describes, which has written the code instead of planning it.

## Self-review

1. **Coverage:** every goal and acceptance criterion in the brief maps to a task, and no task does something the brief did not ask for.
2. **Step scan:** no step is vague, and no step dictates a body the signature already determines.
3. **Name consistency:** names and signatures match across tasks.
4. **Risk focus:** each listed risk has a check in its owning task.
5. **Proportion:** the plan is shorter than the code it describes.
6. **Unverified names:** API members not seen in the code or docs are tagged unverified (in the reply's language).

## Handover

Save the plan where the user prefers; default `docs/plans/YYYY-MM-DD-<topic>.md`, and only if the user wants it saved. Then ask:

- Does the plan capture what you want?
- Execution: task by task with a check-in after each task (safer when tasks depend on each other's interfaces or a mistake is costly), or all tasks then one review at the end (faster). Recommend one in one sentence.

Implementation starts only after the user confirms the plan.

## Executing the plan

Once the plan is confirmed, work through it yourself, task by task:

- **Read the task before doing it**, even if you remember it: memory keeps a summary, the task has the exact names and values.
- **Verify every step for real.** Run the build, test, or manual check the step names and compare the actual output with the expected result. A step that "should" pass has not passed.
- **When the plan is wrong** (a step contradicts the brief, an interface does not match, a command cannot work), make the smallest change that satisfies the brief, note it as `Decision: <what> - <why> - <cost if wrong>`, and continue. Fix wrong code by finding the cause, not by bending the check.
- **Keep a progress file for long plans** (e.g. next to the plan: `<plan>.progress.md`, one line per finished task with its verification result). Conversation context can be compacted or lost; the file lets you, or another session, resume without redoing tasks.
- **Do not stop to ask "should I continue?"** between tasks if the user chose to run all tasks. Stop only for an irreversible or destructive action, a security-sensitive action, an outside side effect (push, publish, deploy), or a plan so broken that every path is a guess.
- **Converge before reporting.** Re-read the brief and the plan, check the code as it is now against every goal, acceptance criterion, and Risk focus item, and list what is missing or only partly done. Add each gap as a new task at the end of the plan (never rewrite finished tasks), implement it, and repeat until nothing is missing. This catches work that was planned but silently dropped.
- **Finish with a review of the whole change**: a fresh reviewer (subagent) if available, otherwise a separate self-review pass against the brief and the plan's Risk focus. Fix important findings, each with a check that failed before and passes after.
- **Final report**: modified files, verification actually run and its results, every `Decision:` you made, and minor issues you chose not to fix.
