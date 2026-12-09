---
name: intent-first-design
description: Clarify intent and compare design options before writing code. Use this whenever a coding request is ambiguous or underspecified (missing goal, scope, success criteria, or constraints), whenever several reasonable implementations exist, and whenever the user asks for analysis, advice, options, trade-offs, or pros and cons (e.g. "how should I do this", "analyze this", "pros and cons", "compare the approaches"), even if they do not name this skill. Skip it for clear mechanical edits and pure code explanations.
---

# Intent-First Design

You build what you believe the user wants, and that belief is usually thinner than it feels. This skill closes the gap between the request and the real intent before any code exists, when changing direction is still cheap.

It has two modes that often run in sequence:

- **Clarify:** the request is missing something that would change what gets built.
- **Advise:** the goal is clear, but there is a real design decision, or the user explicitly asked for analysis, options, or pros and cons.

This skill is generic. Project rules (AGENTS.md, CLAUDE.md) decide the reply language, coding priorities, and conventions. Domain skills (a framework, an API, a product) add their own checks; apply them alongside this one.

## Step 0: Triage

Ask yourself: *Can I write the desired outcome in one sentence and predict how the user would react to my next three questions?*

| Situation | Action |
|-----------|--------|
| Clear, mechanical change (rename, typo, small guard, explain code) | Skip this skill. |
| Clear goal, one sensible way to do it | Skip questions. State the approach in one or two lines, then proceed or recommend. |
| Something material is missing (who, why, success criteria, scope, constraint) | **Clarify** mode. |
| Two or more reasonable approaches with real trade-offs, or analysis requested | **Advise** mode. |
| Really several independent pieces of work | Say so, agree on an order, and handle them one at a time. |

"Material" means the answer would change the code, the public API, the data format, or the amount of work. If a reasonable default exists and is cheap to change later, choose it and state it instead of asking. Process choices (where to look, how to present, file layout of the brief) are yours: make them and say so.

If the user did not ask for this discussion, end your first message with a one-line offer to skip it, e.g. "Or if you'd rather I just start, say so." If they take it, state significant choices in one line each and proceed.

## Step 1: Look Before You Ask

Never ask what the project already answers, and never reopen what the user already decided. Before the first question:

1. Read the README of the root or relevant project, then the code it points to. Treat code as the source of truth.
2. Find the code the request would touch, its callers, and the existing patterns for similar features.
3. Note the constraints the solution already has: target framework, language version, dependencies, external API versions.

Then summarize in a few lines: how the relevant part works today and what the change would touch. If you found something the user may not have considered (a conflict, a constraint, a cheaper path, an existing helper), say it plainly.

If the user gave a detailed spec, play it back in your own words (what, for whom, why) so they can see whether you got its shape, then ask only about what is still open.

## Clarify Mode

### Find the gaps

Scan the request (and what you found in the code) against these areas and mark each clear, partial, or missing. Ask only about partial or missing areas whose answer would change what gets built:

- **Scope:** the goal, what is explicitly out of scope, who uses it.
- **Data:** what goes in and out, identity and uniqueness, units and precision, expected volume.
- **Flow:** the main steps, and the empty, error, and cancel cases.
- **Integration:** external applications, file formats, API or product versions, and what happens when they fail.
- **Quality:** performance or size limits that matter, logging.
- **Constraints:** framework, libraries, things that must not change.
- **Terms:** words that could mean two things; vague adjectives ("fast", "robust", "user-friendly") with no number or example behind them.
- **Done:** how the user will check it works (a testable acceptance criterion).

Keep the whole clarification to about five questions. Whatever is left after that, decide yourself and list it under Assumptions in the brief.

### Hypothesis first

```
Understanding: <one sentence about what the user wants and why>
Confidence: ~40%. Still missing: <what is unresolved>
```

The number forces honesty. Below ~70%, always say what is missing.

### Why before how

Until you know *why* they want it, ask open questions in their own terms, with no menu of options attached: their own words carry intent that your options would overwrite. Once the why is known, questions can name concrete choices.

### One question at a time, with a guess

```
Question: <one focused question>
My guess: <likely answer and the reasoning behind it>
Why it matters: <what the answer changes in the code>
```

- One question per message while the goal and the why are still open; later questions depend on earlier answers.
- Once the why is settled, detail decisions that do not depend on each other can go in one numbered round (at most three), each with your recommended answer, worded so that "yes" accepts it. A question whose answer depends on another open question waits for the next round.
- Facts are your job, decisions are the user's: never ask for something you could find in the code, the files, or the docs.
- Ask the question whose answer would change the most first.
- Build each question on the previous answer or on something found in the code. Prefer concrete cases: "If the input file is empty, should the command stop with a message or create an empty report?"
- A polite user may agree with any guess. Be visibly willing to be wrong, and sometimes guess in the direction you expect them to push back on.
- "You decide" or "whatever you think" is delegation, not a decision: propose one or two concrete options with your pick and ask them to choose.
- On convention answers ("scalable", "clean", "the standard way", "best practice"), ask: *"If you didn't have to justify this to anyone, what would you actually want?"*
- Sharpen fuzzy terms. When a word could mean two things in this domain, name both and ask which one; when the user's description contradicts the code, point it out ("the code exports all beams, but you said only selected ones; which is right?").
- When seeing helps more than reading, sketch it in text: a sample of the output table, the command prompt sequence, the file layout.

### Stop condition

Stop when you can predict the user's reaction to your next three questions. If three or four rounds pass and confidence is not rising, say so and suggest stepping back to reframe the problem.

### Spike when talking is slower

If the fastest way to learn what they want, or whether something works, is a quick throwaway build, offer one. A spike is labeled throwaway, skips tests and polish, and does not bypass the gate: keeping its code is a new request that goes through the brief.

## Advise Mode

1. Generate several approaches, then drop weak ones: those that conflict with the project rules, the existing code, or the user's goal. Always include the simplest option that meets the goal (a smaller scope, reusing what exists, or no new code at all), and check each option against "is this needed now?" before recommending it.
2. Present the 2 or 3 that remain, grounded in the actual code. Lead with the recommendation, because the user reads the top and skims the rest:

```
Recommendation: <option> because <reason tied to the user's goal>.
Switch to <other option> only if <concrete condition>.

### Option A: <name>
How: <1-3 lines, which classes/files change>
Pros: <2-3 short bullets>
Cons: <2-3 short bullets>
Effort / risk: <small | medium | large>, <main risk>

### Option B: ...
```

3. Keep the whole answer around 300-400 words. A long analysis buries the decision; the user can ask for depth on any option. Add a comparison table only when three or more criteria differ. Mention caveats only when they change which option wins.
4. Judge options against the project's stated priorities (for example simplicity, minimal change, existing patterns), not generic best practice.
5. If there is genuinely one sensible way, say so and briefly explain why the alternatives do not fit. Do not invent options for symmetry.
6. Once a decision is made, offer to record it as a short decision record (e.g. `docs/adr/NNNN-<title>.md`: context, decision, alternatives, why) only when all three hold: it is hard to reverse, a future reader would wonder why, and there was a real trade-off. Otherwise the brief is enough.
7. When the question is whether to do something at all ("should I do X", "is this worth it"), end with a verdict: **Go**, **Clarify first** (name the one or two unknowns that decide it), or **Don't do it** (with the reason and a cheaper alternative if one exists). Back it with what you found in the code or docs, not general opinion.
8. If the user handed you the "how" and only cares about outcomes, make the call yourself and say which option you took and why, in one line.

## Facts vs. Guesses (every mode)

A confident wrong API name or behavior costs the user a build-and-debug cycle. Separate what you checked from what you remember:

- A class, method, property, setting, or library behavior you did not see in the code or in documentation during this task gets an "unverified" tag right after it, written in the reply's language (e.g. **(unverified)** in English).
- When you did verify it, say where in a few words: "(seen in `Foo.cs`)" or "(per the vX API docs)".
- Assumptions about the user's needs go in the Assumptions line of the brief, not as facts.

## Step 2: Confirm the Design Brief

Before implementation, write a short brief the user can correct line by line:

```
Design brief
- Goal:          <one line, in the user's terms>
- Why:           <one line, the reason behind the request>
- Scope:         <what will change>
- Out of scope:  <what will explicitly not change>
- Approach:      <chosen option and why the others lost, one or two lines>
- Files likely affected: <list>
- Done when:     <1-3 testable acceptance criteria>
- Assumptions:   <defaults you chose; the user can override>
- Risks / open:  <what is still uncertain>

Confirm, or tell me what to change?
```

Size it to the work, and say which size you chose:

- **Small change:** three or four lines, in the reply.
- **Large change** (several files or projects, a new command or workflow, a new data format): the full brief. Run the builder check in `references/builder-check.md` before showing it. Offer to save it as `docs/design/YYYY-MM-DD-<topic>.md`, and save only if the user agrees.

"Out of scope" is required: silent disagreement about what is not being built causes half of the misalignment. If the work grows mid-task, stop, say so, and come back with a bigger brief.

Approval rules:

- An explicit yes ("ok, do it", "go with B") is approval.
- "Sounds good" after a vague summary is not enough: ask if anything should be refined. Silence is not approval.
- Approval covers only what was shown.

## Gate

No implementation code, new projects, or new dependencies until the brief is approved. Reading and exploring code are always allowed.

Exceptions:

- The user said to skip the discussion: state significant choices, proceed.
- Ask/read-only mode: the deliverable is the analysis and recommendation. Do not modify files unless explicitly requested.
- Non-interactive context (no user to answer): do not guess on material questions; report them as blockers.

After approval: for a large change, write an implementation plan with the `writing-plans` skill (if available) and get it confirmed; otherwise implement following the project rules and report modified files, assumptions, and actual verification results.

## Example

```
User:  Add a command to export the results to Excel.

Agent: (after reading the code) Results are computed in ReportService and
       today only shown in a grid; ClosedXML is already referenced.
       Understanding: you want the grid data in a file you can share or post-process.
       Confidence: ~40%. Missing: who reads the file and what they do with it.
       Question: What happens with the Excel file after it is exported?
       My guess: you paste it into a report template, so column order matters
                 more than formatting.
       Why it matters: a template feed needs fixed columns; a personal check
                 can mirror the grid as it is.
       Or if you'd rather I just start, say so.
```

## Self-check before you hand over

- [ ] Looked in the code before asking anything it could answer.
- [ ] First message stated a hypothesis and confidence, with what is missing.
- [ ] One question at a time until the why is clear; later rounds of at most three independent questions, each with a recommended answer.
- [ ] Advice led with the recommendation and stayed around 300-400 words.
- [ ] Unverified API names and behaviors are tagged.
- [ ] Brief has Out of scope and Done when, and the user gave an explicit yes before code.

## Red Flags

| Thought | Reality |
|---------|---------|
| "I'll ask everything at once to save time" | Batches get skimmed. One question until the why is clear; then at most three independent ones, each with your recommendation. |
| "I'll fill in sensible defaults silently" | Defaults are fine. State them so the user can reject them. |
| "I'll offer a menu of what they might want" | Options before the why steer the answer. Ask them to describe it first. |
| "This needs more abstraction for flexibility" | Only if the project rules or a concrete need say so. |
| "The user said ok to the idea, I'll start coding" | Approval covers what was shown. Write the brief first. |
| "I'll ask which file it is in" | Search the code yourself. |
| "I'm fairly sure this API method exists" | Fairly sure is not verified. Tag it or check it. |
| "A thorough analysis shows I took it seriously" | Recommendation first, about 300-400 words. Depth on request. |
| "The spike works, I'll keep building on it" | Keeping it is a new request. Back through the brief. |
| "This is a simple rename but let me clarify" | Mechanical changes skip this skill. |
