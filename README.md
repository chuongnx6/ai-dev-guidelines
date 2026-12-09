# ai-dev-guidelines

Rules and skills for AI coding agents (Claude Code and Codex) working on personal C# solutions: WPF tools, AutoCAD plugins, and ETABS/SAFE/SAP2000 and Excel automation. The solutions are developed in Visual Studio; this repository itself is just Markdown and can be edited in any editor.

## Layout

```
rules/AGENTS.md      Shared rules for every project; each project links this folder as .ai.
AGENTS.md            Rules for working on this repository; points to rules/AGENTS.md.
CLAUDE.md            "@rules/AGENTS.md" and "@AGENTS.md": Claude Code imports both.
.agents/skills/      The skills (read by Codex).
.claude/skills/      Junction to .agents/skills (read by Claude Code). Not tracked by git.
```

Each skill is a folder with a `SKILL.md` (YAML `name` + `description`, then instructions) and optional `references/`, `assets/`, and `scripts/`. The agent sees only the descriptions up front and loads a skill when its description fits the request, so several skills can apply at once (for example `bug-fixing` + `csi-api` + `csharp-coding`).

## Skills

| Skill | Use it when |
| --- | --- |
| `intent-first-design` | A request is unclear, has several reasonable designs, or asks for advice or pros and cons. Ends with a design brief to approve. |
| `writing-plans` | An approved brief describes a multi-step change; also covers executing the plan. |
| `coding-principles` | Writing, changing, or reviewing code in any language. |
| `csharp-coding` | C# code and `.csproj` files (TFM/LangVersion limits, async, `using (...) { }` blocks, culture). |
| `wpf-coding` | XAML, ViewModels, WPF windows, including windows hosted in other programs; adding a view, dialog, or window to an existing app. |
| `wpf-new-app` | Starting a new WPF app from the template. |
| `bug-fixing` | Something does not work: exception, crash, failing test or build, wrong result. |
| `code-review` | Reviewing a diff, branch, or pasted code. |
| `refactoring` | Restructuring, cleaning up, or simplifying working code without changing behavior. |
| `unit-testing` | Writing, fixing, or planning tests; making code testable; integration tests that need a host program. |
| `git-workflow` | Commits, branches, merges, conflicts, undoing, line endings, worktrees; what needs the user's OK (push, force, delete). |
| `logging-diagnostics` | Logging, error handling at boundaries, unhandled exceptions, collecting evidence from the user's machine. |
| `release-packaging` | Version, changelog, Release build, publishing the WPF app, AutoCAD bundle, CSI deployment, smoke test. |
| `documentation` | Creating or updating READMEs, doc comments (C# XML docs and other languages), and code comments; keeping them true to the code. |
| `autocad-api` | AutoCAD .NET API and plugins (threads, transactions, prompts, NETLOAD). |
| `csi-api` | ETABS, SAFE, SAP2000 through CSiAPIv1 (connection, API versions, units, tables). |
| `excel-automation` | Excel through COM interop or a file library. |
| `skill-creator` | Creating, testing, or improving a skill. |

Skill descriptions are in English; the trigger test (Dec 2026) showed they load just as well for requests written in Vietnamese.

## Setup on a new machine

Clone the repository, then recreate the junction for Claude Code (Command Prompt, in the repository folder):

```bat
mklink /J .claude\skills .agents\skills
```

## Use in a solution

Each solution keeps only its own rules in `AGENTS.md` and links the shared rules and skills from this repository, so one edit here reaches every solution.

1. Link the shared rules and the skills. In Command Prompt, from the solution root, set `GUIDELINES` to where you cloned this repository:

   ```bat
   set GUIDELINES=<path-to-ai-dev-guidelines>
   mklink /J .ai "%GUIDELINES%\rules"
   mkdir .agents .claude
   mklink /J .agents\skills "%GUIDELINES%\.agents\skills"
   mklink /J .claude\skills "%GUIDELINES%\.agents\skills"
   ```

   Junctions need no administrator rights. A file symlink to `AGENTS.md` would need Developer Mode or an elevated prompt, and a hard link breaks when an editor or git rewrites the file, so link the folder.
2. Keep the links out of git: add `/.ai`, `/.agents/skills`, and `/.claude/skills` to the solution's `.gitignore`, or to `.git/info/exclude` to keep them out without changing a tracked file. Copy a folder instead of linking it if the solution needs its own version.
3. Write the solution's `AGENTS.md` with only what is specific to it, starting with:

   ```markdown
   # Shared Rules

   Read `.ai/AGENTS.md` before starting: it holds the shared rules for all projects (linked from the ai-dev-guidelines repository). This file wins where the two differ; report any conflict to the user so the files can be updated.

   # Project Context

   - <target frameworks, host programs, logging library, rules that differ from the shared ones>
   ```

4. Write `CLAUDE.md` with two lines, so Claude Code loads both files at start:

   ```markdown
   @.ai/AGENTS.md
   @AGENTS.md
   ```

Codex has no import: it reads the solution's `AGENTS.md` and opens `.ai/AGENTS.md` because the first section tells it to. If Codex skips the shared rules, remind it or copy the rules you need into the solution's file.
## New WPF app from the template

In PowerShell, from the root of this repository (`<projects-folder>` is where the new solution folder is created):

```powershell
.\.agents\skills\wpf-new-app\scripts\New-WpfApp.ps1 -Name Contoso.BeamTool -Destination <projects-folder>
cd <projects-folder>\Contoso.BeamTool
dotnet build
```

Then open the generated `.slnx` (or `.sln`) in Visual Studio.

The script copies `assets/template`, replaces the `MyApp` token, and creates the solution when the dotnet CLI is installed. Or ask the agent to "create a new WPF app"; it uses the same skill. See [wpf-new-app/SKILL.md](.agents/skills/wpf-new-app/SKILL.md) for what the template contains.

The template was generated and built for `net8.0-windows` and `net48` (dotnet SDK 11 and Visual Studio 18 MSBuild) and both builds run. Adding a view (`UserControl`), a dialog, or a modeless window to an existing app is covered by [wpf-coding/references/new-view.md](.agents/skills/wpf-coding/references/new-view.md).

## Changing the rules or skills

- Rules for every project go in `rules/AGENTS.md`, rules for one solution in that solution's `AGENTS.md`, and reusable practice in a skill. A solution's `AGENTS.md` overrides `rules/AGENTS.md`, which overrides the skills. Keep skills generic; domain specifics (AutoCAD, CSI, Excel) stay in their own skills.
- Create or edit skills with `skill-creator`, write every skill in English (description and body, including tags such as "(unverified)"), and add new skills to the table above. `rules/AGENTS.md` does not list skills (agents find them by their descriptions); it holds only the order of work, precedence, and mandatory rules.
- Markdown is not hard-wrapped: one line per paragraph, list item, or table row. Code blocks keep their own line breaks.
- Facts in the domain skills marked "(verified)" come from working code or from a run on this machine (the date says when); "(unverified)" marks names or behavior not yet confirmed.
