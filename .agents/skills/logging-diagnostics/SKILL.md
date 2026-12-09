---
name: logging-diagnostics
description: "Use whenever code adds or changes logging, error handling at a boundary (command, button, event handler, plugin entry, IPC request), unhandled-exception handlers, user-facing error messages, or support diagnostics (log files, debug level, exporting logs, version info), and when a bug can only be investigated from a user's machine. Covers log levels, what to log and not log, logging exceptions once, trace scopes, and collecting evidence from AutoCAD/ETABS/Excel sessions. Combine with csharp-coding, bug-fixing, and the domain skills."
---

# Logging and Diagnostics

Logs exist so that a problem on the user's machine, often inside AutoCAD or ETABS where nobody can attach a debugger, can be understood from one log file. Items marked **(verified)** come from a working static logger in a multi-target solution (netstandard2.0, no DI).

## Use what the solution has

- Use the solution's existing logging library and read its README (project rule). Do not add Serilog, NLog, `Microsoft.Extensions.Logging`, or a second logger without asking.
- No logger yet: propose a small one (see "Minimal logger" below) and ask. Until then, do not scatter `Console.WriteLine` or `Debug.WriteLine` as a substitute.

## Levels

| Level | Use for |
| --- | --- |
| Debug | Details for investigating: inputs, counts, chosen branches, timings. Off by default in release. |
| Information | User actions started/finished, connections made, files written, summaries ("Read 1 240 frames"). |
| Warning | Something unexpected that the code handled: skipped items, fallbacks, retries, data repaired. |
| Error | The action failed; the user saw an error. Include the exception. |
| Fatal | The app or plugin cannot continue (startup failure, unhandled exception). |

A canceled prompt or `OperationCanceledException` from the user is Information, not Error **(verified)**. Validation failures the user can fix are Warning or Information.

## What to log

- **At boundaries, not everywhere:** the start and end of each user action (command, button, IPC request), each call into a host program that fails (with the call text and return code), and each external file or table read/written. Wrap a user action in a scope that gives all its entries one trace id **(verified: `using (LogContext.BeginAction("Name")) { }` on `AsyncLocal`)**.
- **Environment once per session:** app version and target framework, 64/32-bit, OS, host program and version (AutoCAD release, CSI program and API version), culture, units in use. Most "works on my machine" bugs show up here.
- **Summaries, not floods:** in loops, log counts and the first few problem items, not one line per object. Use Debug for per-item detail.
- **Messages in English**, one sentence, with the values that matter (`$"Frame '{name}' has no section; skipped."`). Use invariant culture for numbers you may want to parse later.

Never log: passwords, tokens, license keys, connection strings, full personal data. File paths and model names are fine unless the project says otherwise.

## Exceptions

- **Log once, where it is handled.** Inner layers throw (with context in the message or a wrapping exception) and do not log-and-rethrow. The boundary catches, logs with the full exception (`ex.ToString()`: type, message, stack, inner exceptions), and shows the user a short message.
- **The user message** says what failed and what to do ("ETABS is not responding. Close dialogs in ETABS and try again."), not a stack trace. If details help support, say where the log is.
- **Never swallow:** an empty `catch` or a catch that only logs at Debug hides bugs. If you really ignore an exception, comment why and log at Warning.
- **Logging must never throw** **(verified):** file, config, and retention failures in the logger are reported through `System.Diagnostics.Trace` and swallowed, so a full disk cannot crash AutoCAD.
- `Dispose`/cleanup failures are logged, not thrown, so they do not hide the original exception **(verified pattern in CSI unit scope and table cancel)**.

### Unhandled exceptions

- Standalone WPF app: handle `Application.DispatcherUnhandledException`, `AppDomain.CurrentDomain.UnhandledException`, and `TaskScheduler.UnobservedTaskException`: log Fatal or Error, show one message, decide whether to keep running.
- Plugin inside a host (AutoCAD, CSI): do not install app-wide handlers in the host's process. Catch everything at each entry point (command method, `IExtensionApplication.Initialize`, event handlers, IPC callbacks), log, and report; an exception escaping a command can crash the host with the user's unsaved work.
- `async void` handlers: wrap the body in try/catch; nothing else will.

## UI and threads

- Log events raised to the UI (a status bar showing the last entry) are raised on the logging thread; marshal to the dispatcher and never throw from the handler **(verified)**.
- Logging is synchronous file I/O in the simple design; keep messages short and avoid logging inside tight loops on the UI thread.

## Diagnostics on the user's machine

Make support possible without a debugger **(verified pattern)**:

- Log folder in `%LocalAppData%\<Product>\Logs`, one file per process and day, with retention (e.g. keep the last N files).
- A settings file there with the minimum level. Debug can be enabled for a limited time (an expiry date) so it does not stay on and fill the disk.
- An in-memory history of recent entries that a "Export log" command writes to JSON or text for the user to send.
- When asking the user for evidence (see `bug-fixing`): ask for the log file of that day and process, the exact steps, the program versions, and, for host programs, a copy of a small model or drawing that reproduces it.

## Minimal logger (when the solution has none, after asking)

A static `Logger` with `Debug/Information/Warning/Error(string, Exception?)`, a minimum level, daily file under `%LocalAppData%`, a lock around the file write, `[CallerMemberName]` for the source, try/catch around all I/O reporting to `Trace`, and an optional `AsyncLocal` scope for trace ids. Keep it in a shared netstandard2.0 project so the app, adapters, and plugins use the same one.

## Review checklist

- [ ] Each user action logs start/end or failure once, in a scope.
- [ ] Host API failures include the call and return code.
- [ ] Exceptions logged once with `ex.ToString()`, at the boundary.
- [ ] No secrets; no per-item Information logs in large loops.
- [ ] Cancel is not logged as Error.
- [ ] Plugin entry points cannot let an exception escape into the host.
