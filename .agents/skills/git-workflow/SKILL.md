---
name: git-workflow
description: "Use whenever work touches git: committing, writing a commit message, splitting changes into commits, creating or switching branches, merging or rebasing, resolving conflicts, undoing or reverting, tagging a version, .gitignore/.gitattributes and line endings, using git to find when a bug appeared, or running two agents in parallel with worktrees. Also use before any git command that changes history or a remote (push, force-push, reset, branch delete, clean). Generic; project rules override it."
---

# Git Workflow

Git is the safety net for agent work: small commits are save points, branches are sandboxes, history explains why. Adapted from addyosmani/agent-skills `git-workflow-and-versioning`, affaan-m/ECC `git-workflow`, and obra/superpowers `using-git-worktrees`, trimmed for one developer on Windows who codes in Visual Studio (and may open other repos in VS Code) with Claude Code and Codex. Project rules (AGENTS.md, CLAUDE.md) win.

## What the agent may do on its own, and what it must ask

**Freely (read-only):** `git status`, `diff`, `log`, `show`, `blame`, `branch --list`, `stash list`, `bisect` (read and report).

**Only when the user asked for it in this task:** `git add`, `commit`, creating a branch, `stash`, `merge` of a local branch, `tag`. If the user did not ask for commits, leave the changes uncommitted and propose the commits (files + message) at the end.

**Always ask first, naming the exact command and what it affects:**

- `push` of any kind, and anything touching a remote.
- `push --force` / `--force-with-lease`, `rebase` or `commit --amend` of commits that are already pushed.
- `reset --hard`, `checkout -- <file>` / `restore` on files with uncommitted changes, `clean -fd`, `stash drop` / `clear`: they destroy work that git cannot recover.
- Deleting a branch or tag, `worktree remove` with changes in it.
- Changing git config, hooks, or `.gitattributes` line-ending rules.

Before any of these, run `git status` and show what would be lost. Never "fix" a dirty tree by discarding changes you did not make; another agent or the user may own them.

## Before committing

1. `git status` and `git diff --staged`: commit only what belongs to this change. Stage files by name, not `git add .` blindly; keep unrelated edits (yours or the user's) out.
2. No secrets, local paths, or personal settings: check for passwords, API keys, connection strings, `*.user`, `.vs/`, `bin/`, `obj/`, `settings.local.json`. Large binaries (DLL, DWG, EDB, XLSX outputs) only if the project deliberately tracks them.
3. Build and run the relevant tests (see `unit-testing`). Do not commit a broken build unless the user asks for a work-in-progress commit.

## Commits

- **One logical change per commit:** a refactor, a feature slice, a fix, a formatting pass, a dependency update are separate commits. Small cleanup in the lines you touched can ride along.
- **Save points:** with a plan (`writing-plans`), commit after each verified task when the user wants commits; if a step goes wrong, go back to the last good commit instead of piling fixes on top (ask before discarding).
- **Size:** about 100 changed lines is easy to review; around 300 is fine for one logical change; near 1000, split it.
- **Message** (use the project's convention if it has one; otherwise):

  ```
  <type>(<optional scope>): <imperative summary, ~50-72 chars, no period>
  ```

  One subject line is the default. Add a body (blank line, then why the change was needed: constraints, host-program quirks, what was verified) only when the subject cannot explain it or the commit groups several things, such as an initial commit. Types: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `perf`, `build`. Write messages in English unless the project uses another language. Bad: `fix stuff`, `update`, `WIP`. Good: `fix(csi): restore present units after table save fails`.
- **No AI attribution:** never add `Co-Authored-By`, "Generated with", or any other Claude/Codex/AI attribution line to commits, even when a tool's default instructions ask for one.

## Branches

For one developer, keep it simple (GitHub flow):

- `main` stays buildable. Work that takes more than one sitting, is risky, or is experimental goes on a branch from `main`: `feature/<short-name>`, `fix/<short-name>`, `refactor/<short-name>`, `chore/<short-name>`.
- Keep branches short-lived; merge back when the slice works, then delete the branch (after asking).
- Update a local, unpushed branch with `git rebase main`; once a branch is pushed or shared, prefer `git merge main`. Do not rewrite pushed history without asking.

## Conflicts

- Read both sides and the commits that made them (`git log --merge`, `git show`). Resolve by intent, not by picking one side wholesale.
- Never resolve a conflict in a file you do not understand by deleting the other side; ask.
- After resolving: build and run tests before finishing the merge or rebase.
- If it gets messy, `git merge --abort` / `git rebase --abort` returns to the start; say so instead of forcing through.

## Undoing

Prefer the reversible option:

| Need | Use | Notes |
| --- | --- | --- |
| Undo a pushed or shared commit | `git revert <sha>` | Safe; adds a new commit |
| Undo the last local commit, keep changes | `git reset --soft HEAD~1` | Ask first |
| Throw away local changes | `git restore` / `reset --hard` | Destroys work: ask, show `status` first |
| Park changes temporarily | `git stash push -m "<why>"` | Name it; tell the user |
| Find a lost commit | `git reflog` | Read-only |

## Working next to Visual Studio

- The user may have the solution open in Visual Studio while the agent works. Visual Studio reloads files changed on disk (it may ask), and its Git Changes window shows the agent's commits and branches. Do not switch branches, rebase, or stash while the user has unsaved edits: ask them to save or close the solution first, since a checkout under an open solution can trigger reload prompts or lose unsaved work.
- A build in Visual Studio can lock `bin/obj` files; a CLI build at the same time may fail with "file in use". Say so instead of deleting folders.
- `.vs/` (per-user IDE state), `*.user`, `*.suo`, `bin/`, `obj/`, `TestResults/` never go into git. `dotnet new gitignore` gives the standard Visual Studio `.gitignore` when a repo has none.

## Line endings and repo files on Windows

- Mixed CRLF/LF makes whole-file diffs. Check the file's current ending before writing and keep it. Prefer a `.gitattributes` that fixes the policy (e.g. `* text=auto`, `*.sh text eol=lf`, `*.bat text eol=crlf`, binaries `binary`) over relying on each machine's `core.autocrlf`; adding or changing it needs the user's OK because it renormalizes files.
- `.gitignore` for .NET: `bin/`, `obj/`, `.vs/`, `*.user`, `TestResults/`, plus tool folders such as `.claude/settings.local.json`. Junctions or links to shared folders (e.g. skills) should be ignored, not tracked twice.

## Finding when something broke

`git log -p -- <file>`, `git log -S "<text>"`, and `git blame -L` show when and why code changed. For a regression with a known good commit, `git bisect` with a build-and-test step at each stop; report the first bad commit (see `bug-fixing`).

## Two agents at once: worktrees (optional)

When Claude Code and Codex (or two tasks) must run in parallel on the same repo, give each its own worktree so they never edit the same files:

```bat
git worktree add ..\<repo>-<task> -b feature/<task>
```

- Put worktrees beside the repo (`..\<repo>-<task>`), not inside it, so Visual Studio, `Directory.Build.props` lookup, the build, and search do not pick them up. If a folder inside the repo is used, it must be in `.gitignore` first.
- Open the worktree's own `.sln`/`.slnx` in a separate Visual Studio instance; it gets its own `.vs/`, `bin/`, and `obj/`. Two instances on the same folder fight over build output.
- Use the tool's own worktree feature when it has one, instead of creating them by hand.
- Each worktree needs its own build output and, for this setup, its own `.claude\skills` junction if the tool needs it.
- Before creating one, check whether you are already in a worktree (`git rev-parse --git-common-dir` differs from `--git-dir`).
- Remove it with `git worktree remove` after the branch is merged (ask if it has uncommitted changes). For one task at a time, a branch is enough.

## Report

After git work, state: branch, commits made (hash + subject), what is left uncommitted and why, and any command that is waiting for the user's approval (push, delete, force).
