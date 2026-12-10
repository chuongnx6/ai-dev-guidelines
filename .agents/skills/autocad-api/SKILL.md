---
name: autocad-api
description: "Use whenever C# code reads or changes AutoCAD drawings through the AutoCAD .NET API (Document, Database, Transaction, Editor prompts, layers, blocks, entities, XData, commands, palettes), builds or loads an AutoCAD plugin (NETLOAD, IExtensionApplication, multi-target net48/net8), lets an external app or modeless window drive AutoCAD, or when designing, debugging, or reviewing such a feature. Use together with csharp-coding and any planning or design skill."
---

# AutoCAD .NET API

What goes wrong when code talks to AutoCAD, and the patterns that work. Items marked **(verified)** come from a working plugin that targets net48, net8, and net10 and is driven by an external WPF app. The rest is guidance: check it against the code and the docs at hand.

For code to copy (main-thread invoker, transaction helper, prompts, csproj), read `references/patterns.md`.

## Verify before you name

The API has many similar members that change between releases, and a wrong name costs a build-load-test cycle inside AutoCAD.

- Check which AutoCAD releases the solution targets and how it references the API (NuGet `AutoCAD.NET` / `AutoCAD.NET.Core` + `.Model`, or DLLs from the ObjectARX SDK) before relying on a member.
- Search the solution for a member before using it.
- A class, method, property, or behavior you did not see in the code or the documentation during this task gets the tag **(unverified)**.

Sources, in order of authority: working code and the referenced assemblies (object browser); Autodesk's .NET reference and developer guide for that release; official samples and Autodesk staff answers. Blogs, forums, and memory are leads to verify. If docs and code disagree, say so.

## Targets and loading

- **Runtime per release:** AutoCAD 2025–2026 run on .NET 8 and releases before 2025 on .NET Framework 4.8. The working plugin builds net10 against AutoCAD 2027 packages (R26) **(unverified in AutoCAD 2027)**. Multi-target the plugin and load the output that matches the installed AutoCAD with `NETLOAD`.
- **Packages (verified):** reference AutoCAD packages per target framework with `ExcludeAssets="runtime"`, because AutoCAD supplies those DLLs. Set `CopyLocalLockFileAssemblies` so your own NuGet dependencies land beside the plugin. Deploy one target's whole output folder; never mix targets.
- **`Application` alias (verified):** on net48 use `Autodesk.AutoCAD.ApplicationServices.Application`; on .NET 8+ the core package has `Autodesk.AutoCAD.ApplicationServices.Core.Application`. Use an `#if NET48` alias. Avoid ambiguity with `System.Windows.Application` and `System.Exception` vs. `Autodesk.AutoCAD.Runtime.Exception`.
- **Entry point (verified):** `[assembly: ExtensionApplication(typeof(X))]` with `IExtensionApplication.Initialize/Terminate`. Catch everything in `Initialize` and write a short message to the command line; an exception there gives the user nothing useful.
- A command-line build proves only that it compiles. Verify prompts, cancel, selection, and drawing inside AutoCAD.

## Threads and context

- **Main thread only (verified).** Call the API only on AutoCAD's main thread: never from `Task.Run`, timers, pipe/socket handlers, or other background threads. A document lock does not marshal threads.
- **Getting back to the main thread (verified):** capture `SynchronizationContext.Current` in `Initialize` (fall back to `new WindowsFormsSynchronizationContext()`, because startup loading can come before AutoCAD installs its context), then `Post` work to it and complete a `TaskCompletionSource` created with `RunContinuationsAsynchronously`.
- **Application context (verified):** code not started by a command (modeless window, palette, IPC request) must wrap edits in `using (doc.LockDocument()) { }`.
- **Busy AutoCAD (verified):** before starting external work, refuse when `Editor.IsQuiescent` is false (a command is running) and when no document is open. Allow one request at a time.
- An external app can drive AutoCAD by talking to a plugin (named pipe, per AutoCAD process id, current user only) instead of COM automation; the plugin then runs everything on the main thread.

## Transactions and objects

- **Pattern (verified):** `LockDocument` (if application context) → `StartTransaction` → work → `Commit`. On failure `Abort` and rethrow. Treat `OperationCanceledException` from a canceled prompt as a normal outcome: abort, rethrow, no error log. A read-only helper aborts at the end.
- One user action = one transaction, so cancel or failure rolls everything back and the user gets one undo step.
- Do not return or keep DB-resident objects (`Entity`, `LayerTableRecord`, ...) after the transaction ends; return plain data or `ObjectId`s.
- Open for read by default; `UpgradeOpen()` only what you change. Call `tr.AddNewlyCreatedDBObject(obj, true)` for every object you add. Dispose objects you create but do not add.
- Take `Document`/`Database` explicitly where possible; when using `MdiActiveDocument`, handle `null` (no drawing open).
- **Target space (verified):** model space via `bt[BlockTableRecord.ModelSpace]`, current space via `db.CurrentSpaceId`, a layout via `db.LayoutDictionaryId` / `LayoutManager.Current.CreateLayout`. Create missing layers, blocks, and layouts rather than failing.
- **Symbol names (verified):** sanitize user-supplied layer and block names: trim, replace `\ / : * ? " < > | , = ;` backtick and spaces. Skip erased records; decide whether xref-dependent (`xref|name`) records belong.

## User input

- **Check `PromptResult.Status` every time (verified).** `Cancel` → throw `OperationCanceledException` (or return a canceled result); anything else not `OK` → handle explicitly.
- **`GetSelection` + Enter with nothing selected (verified)** returns `PromptStatus.Error`, not `Cancel`. Treat it as a valid empty selection.
- **UCS (verified):** points from `GetPoint` are in the current UCS. Convert with `result.Value.TransformBy(editor.CurrentUserCoordinateSystem)` before storing or comparing as WCS.
- After a prompt started from outside a command, restore the command-line prompt so the user is not left with a stale message.
- Selection filters map types to DXF names (`LINE`, `LWPOLYLINE`, `INSERT`, `TEXT`...). Do not fall back to "no filter" when building one fails; that selects more than asked.

## Data and units

- **Linking entities to external objects (verified):** XData under a registered app name (`RegAppTable`). Store the entity's own handle as a string inside the XData: AutoCAD copies XData with the entity but does not remap a string handle, so a copy shows a handle that is not its own and can be treated as unlinked.
- **Units (verified):** keep exchange data in one unit and follow the project rules for drawing units. The shared rules treat every drawing as millimeters: no `INSUNITS` read (users often leave it wrong) and no drawing-unit setting, so exchange data in mm goes to the drawing unchanged. Compare points with a named tolerance, not `==`.
- Polylines: lightweight polylines are 2D (one elevation, bulges); use `Polyline3d` when vertices need their own Z.

## Testing

General rules are in `unit-testing`; this is what is specific to AutoCAD.

- `acdbmgd`/`accoremgd` cannot load outside an AutoCAD process, so a normal test runner cannot touch `Database`, `Entity`, or `Point3d`. Keep geometry, matching, filtering rules, name sanitizing, unit scaling, and DTO mapping on plain types (own `Coord3D`, DTOs) and unit test those.
- Convert at the edge: one small extension method per AutoCAD type (`Point3d` <-> `Coord3D`), checked by reading it, by an in-AutoCAD test, or manually.
- **In-AutoCAD tests:** a test command in a separate test plugin (NETLOAD, run the command, print pass/fail to the command line), or `accoreconsole.exe` with a script on a copy of a sample DWG for code that needs no editor or UI. Prompts, selection, and UCS need a manual check in full AutoCAD.
- **accoreconsole (verified in AutoCAD 2022 only):** `accoreconsole.exe /i <copy.dwg> /s <test.scr> /l en-US` runs the script without UI (commands, AutoLISP, `_.SAVEAS`, `_.QUIT`); its redirected output is UTF-16, so strip `\0` or read it as Unicode. `NETLOAD` of an unsigned DLL from the build folder failed with "Unable to load ... assembly" while `SECURELOAD` was 1 and `TRUSTEDPATHS` empty; loading from a folder in `TRUSTEDPATHS` was not tried, because that is a security setting for the user to change **(unverified)**. Other releases **(unverified)**.
- Manual check list for drawing features: Esc at each prompt, Enter with no selection, a rotated UCS, another command active, one undo reverts all.

## Deployment

- NETLOAD is for development. To ship, use an Autodesk bundle in `ApplicationPlugins` that picks the DLL per AutoCAD series; see `references/bundle.md` and the `release-packaging` skill.

## Verify

- Load the matching build with `NETLOAD` in each AutoCAD release you support.
- Debug from Visual Studio: SDK projects start `acad.exe` from `Properties/launchSettings.json`, one profile per release, picked in the dropdown next to Run (seen in the working plugin):

  ```json
  {
    "profiles": {
      "AutoCad2022": {
        "commandName": "Executable",
        "executablePath": "C:\\Program Files\\Autodesk\\AutoCAD 2022\\acad.exe"
      }
    }
  }
  ```

  Then `NETLOAD` the `bin\Debug\<tfm>` output that matches the release, or attach to a running `acad.exe`. AutoCAD locks a loaded DLL until it exits, so close AutoCAD before rebuilding. Starting a profile from Visual Studio was not run during verification **(unverified: per VS version)**.
- Test cancel (Esc) at every prompt, Enter with no selection, a non-world UCS, and running while another command is active.
- Check undo: one `U` should revert the whole action.
