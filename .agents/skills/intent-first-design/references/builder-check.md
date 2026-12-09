# Builder Check

Use this for a large change (several files or projects, a new command or workflow, a new data format) after the design brief is written and before showing it to the user. Skip it for small changes.

Why: you wrote the brief with the whole conversation in your head, so gaps are invisible to you. A reader with only the brief and the code finds the places where a builder would have to guess.

## How

If you can start a subagent, give it the prompt below with the brief pasted in. If you cannot, reread the brief yourself as that builder, pretending you never saw the conversation.

```
You are an experienced C# developer working on a personal solution that
uses the AutoCAD and ETABS APIs. Project rules are in AGENTS.md at the
repository root; read it first. You have been handed the design brief below
and asked to implement it. You cannot talk to the person who wrote it.

<design brief>

Read the code the brief mentions. Then report only the questions you would
still need answered before implementing: places where you would have to
guess and a wrong guess would change the code, the behavior the user sees,
or the amount of work. For each, give the question and why the answer
matters. Rank them by importance.

Skip anything the brief leaves to the builder, anything you could decide
from the code or project rules, and wording nitpicks.
If nothing important is left, say "nothing important left".
```

## Sorting the answers

- **Already answered** by the conversation or the code: add it to the brief.
- **Minor**: a sensible builder could decide it without changing what gets built. Decide it, and list it under Assumptions in the brief.
- **For the user**: only the user can answer, and the answer changes what gets built. Ask these in one message, most important first.

Then show the updated brief. This is the only round of questions the check produces.
