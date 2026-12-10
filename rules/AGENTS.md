# Shared Rules

These rules apply to every project that links this folder as `.ai`. The project's own `AGENTS.md` holds what is specific to it.

# Project Context

- This is a personal project, not intended for public NuGet distribution.
- Project DLLs are used internally within the same solution.
- Prioritize simplicity, practicality, and maintainability over enterprise-level architecture.
- Do not use Dependency Injection by default. Prefer direct object construction.
- Do not introduce interfaces unless they provide a clear practical benefit, such as multiple implementations or a necessary abstraction.
- Avoid unnecessary complexity for public API compatibility, package publishing, or external consumers.
- Prefer static methods and classes for stateless utilities and operations that do not depend on instance data.
- Use instance classes when state, resource ownership, or object identity is required.
- Avoid global mutable static state and unnecessary singleton patterns.

# General Instructions

- **Skills:** Agents find skills by their descriptions; load every skill that applies without waiting to be told. Order matters in a few cases: use `bug-fixing` before proposing any fix, and `writing-plans` once a multi-step design is approved (see also "Clarify intent and design" below).
- **Precedence and conflicts:** The project's own `AGENTS.md` overrides this file, and this file overrides the skills. Between two skills, the more specific one wins. Whenever you notice a conflict at any of these levels, follow the higher rule and tell the user which files and rules conflict so they can be updated. Never resolve a conflict silently.
- **Read README first:** Read `README.md` (at the root or relevant subproject) before reading or scanning the rest of the project to get quick orientation. Always treat the actual code as the source of truth because `README.md` may be outdated.
- **Report outdated READMEs:** Whenever reading or inspecting the project reveals that `README.md` is outdated, inaccurate, or conflicting with the code, report it clearly to the user.
- **Clarify intent and design:** Use the `intent-first-design` skill when a request needs material clarification or a design decision before implementation. Load it when relevant without waiting for a tag. Clear mechanical changes and explanations follow the normal workflow.
- **Preserve behavior:** Preserve existing behavior and public APIs unless explicitly requested.
- **Sync docs and comments on code edits:** For every code change, check whether code comments and `README.md` are affected and update them in the same change when they are.
- **Logging:** Use the existing logging library in the solution. Refer to its README.md for usage and configuration. Do not introduce another logging library or implement a separate logging mechanism unless explicitly requested.

# Engineering Units

- Store and pass values inside the code in N and mm (stress in N/mm² = MPa, temperature in °C): models, services, DTOs, and data exchanged between tools.
- Convert only at the boundaries: CSi (ETABS/SAFE/SAP2000) calls set present units to `N_mm_C` in a scope that restores the user's units even when the call fails; AutoCAD drawings are always millimeters (do not read `INSUNITS` and do not add a drawing-unit setting); the UI converts to and from the display units the user chooses.
- Name a value's unit in its identifier (for example `ToleranceMm`) only when the convention could be misread.

# C# Guidelines

- Write code, comments, XML documentation, and identifiers in English.
- Always use braces `{}` for control statements, including single-line statements. Place opening braces on the same line.
- Use `var` when the type is obvious; otherwise, use an explicit type.

# Code Comments

- **Explain WHY, not WHAT:** Focus on reasoning, design decisions, constraints, and non-obvious behavior.
- **Avoid redundant comments:** Do not describe what the code already expresses clearly. Prefer self-explanatory code.
- **Reader perspective:** Write comments for future developers maintaining the code, not to narrate implementation steps.
- **Comment only when necessary:** Explain important assumptions, workarounds, side effects, and technical limitations.
- **Constants:** Explain why a constant has a specific value when the reason is not obvious.
- **Markers:** Use `TODO`, `FIXME`, `HACK`, `NOTE`, or `WARNING` for unfinished tasks, known issues, workarounds, and important considerations. Keep them concise and actionable.
- **XML documentation:** Document public APIs only when necessary to clarify usage, constraints, exceptions, or resource ownership. Avoid boilerplate.
- **Accuracy:** Keep comments and documentation (including README.md) consistent with the code. Update or remove outdated information whenever modifying implementations or discovering discrepancies.
- **No speculation:** Never invent explanations, assumptions, or technical reasons without evidence.
- **Minimalism:** Do not add comments by default. Every comment must provide meaningful information beyond the code itself.

# Git

- Ask before any push, force-push, or rewrite of pushed history.
- Never add `Co-Authored-By` or any other AI attribution to commits.

# Communication

- Respond and explain in Vietnamese.
- For Ask: Explain the reasoning, trade-offs, and recommended approach. Do not modify files unless explicitly requested.
- For Agent: Inspect before editing, make focused changes, and report modified files, assumptions, and actual build/test results.
- Be explicit about limitations and unresolved issues.
