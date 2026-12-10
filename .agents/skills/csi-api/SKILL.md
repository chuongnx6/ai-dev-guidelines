---
name: csi-api
description: "Use whenever C# code drives ETABS, SAFE, or SAP2000 through the CSI API (CSiAPIv1 / OAPI: cHelper, cOAPI, cSapModel, DatabaseTables), connecting to a running program, reading or changing models, tables, loads, selection, analysis or design results, or when designing, debugging, or reviewing such a feature (crashes on connect, AccessViolationException, wrong units, locked model). Use together with csharp-coding and any planning or design skill."
---

# CSI API (ETABS, SAFE, SAP2000)

What goes wrong when C# talks to CSI programs, and the patterns that work. Items marked **(verified)** come from a working multi-product adapter (ETABS 18/22, SAFE 22, SAP2000 24; net48, net8, net10). The rest is guidance: check it against the code and the API help at hand.

For code to copy (return-code helper, unit scope, table save, version checks), read `references/patterns.md`.

## Verify before you name

- Find out which programs and versions the solution supports, and which interop DLL it references: the product-neutral `CSiAPIv1.dll` or an old product-specific one (`ETABSv1.dll`, `SAP2000v1.dll`).
- Search the solution for a member before using it. Working code beats memory.
- A class, method, enum, parameter order, or behavior you did not see in the code or the documentation during this task gets the tag **(unverified)**.

Sources, in order of authority: working code in the solution and the referenced DLL (object browser); the CSI API help (`.chm`) installed with the program; CSI samples and staff answers. Blogs, forums, and memory are leads to verify.

## Connecting

- **One DLL for all programs (verified).** `CSiAPIv1.dll` from ETABS 22 (API 2.0, netstandard2.0) works with ETABS, SAFE, and SAP2000. CSI states that clients referencing the latest library work with older programs, and that .NET clients referencing a library older than 2.0 no longer work with v22 programs. Reference it through an overridable MSBuild property used as `HintPath`.
- **Attach to a running program (verified):** `new Helper().GetObject(progId)` with `CSI.ETABS.API.ETABSObject`, `CSI.SAFE.API.ETABSObject` (SAFE reuses the ETABS name), or `CSI.SAP2000.API.SapObject`; then `api.SapModel`.
- **STA thread (verified).** Connect and call from an STA thread (the WPF UI thread is one). Check `Thread.CurrentThread.GetApartmentState()` and fail with a clear message instead of an obscure COM error.
- **When `GetObject` returns null:** tell the user to open a model and, in ETABS 22 / SAFE 22 / SAP2000 v24.1 and later, choose *Tools > Active Instance for API* in that window, and to run both programs at the same privilege level (both as administrator or neither).
- **Plugin vs. external app.** A plugin receives `cSapModel` from the host; an external app attaches as above. Let both build the same model wrapper.
- Do not close the user's model or exit the program unless that is the command's purpose.

## API version: the crash you must prevent

Call `api.GetOAPIVersionNumber()` right after connecting. Reported values (verified): ETABS 18 = 1.007, ETABS 22.0 = 2.000, SAFE 22.5 = 2.007, SAP2000 24 = 1.021.

| Program API | Transport | net48 client | net8 / net10 client |
| --- | --- | --- | --- |
| 1.x | .NET Remoting, members by name | works | refuse: no Remoting; the COM fallback crashes |
| 2.x | out-of-process COM, members by index | works if the type library matches | works if the type library matches |

- **Type library mismatch (verified).** API 2.x calls are marshalled with the `CSiAPIv1` type library registered on the machine (`HKCR\TypeLib\{F896D55D-8BDF-4232-B9AB-4B210897A81D}\1.0\0\win64`). The last CSI program installed or registered wins. If it belongs to another major API version, calls hit the wrong member and end in an `AccessViolationException` that kills the process; no `catch` saves you. Before the first typed call, compare the major version of the `CSiAPIv1.dll` beside the registered `.tlb` with the program's API version. If they differ, refuse and tell the user to run `RegisterETABS.exe` / `RegisterSAFE.exe` / `RegisterSAP2000.exe` as administrator from that program's folder.
- **Newer function on an older program (verified).** The library throws a catchable `System.Exception` (HResult `0x80131500`) before the call. Recognize it by `ex.TargetSite` being `CSiAPIv1.cWrapper<T>.CheckVersion`; the method name in the message is the .NET caller, not the API function. The "Added in vX" numbers in the help do not use the scale the program reports, so do not version-check yourself; let the library do it.
- In a multi-step write, call the newest function first, so an older program fails before the model is half-changed.

## Calling conventions

- **Return codes (verified):** most calls return `int`, 0 = success. Wrap every call: `CSiCall.Check(api.X(...))` throws with the call's source text via `[CallerArgumentExpression]` (C# 10+; on net48 raise LangVersion and add the attribute polyfill, e.g. PolySharp).
- **`ref` arrays (verified):** declare them `null`, pass by `ref`, and loop to the returned `count`, not the array length.
- **Units (verified):** never assume the user's units. Use a scope that reads `GetPresentUnits()`, calls `SetPresentUnits(units)` only when different, and restores the old units in `Dispose` (log, do not throw, if restoring fails). Wrap every read or write of unit-sensitive values. Use the units the project rules name (the shared rules use `N_mm_C`, so values need no conversion before going to AutoCAD); map any other unit presets to `eUnits` explicitly (`tonf_*` is `Ton_*`).
- **Lock (verified):** check `SapModel.GetModelIsLocked()` before edits and throw a clear "model is locked" error. Unlocking deletes analysis results: never unlock silently; let the user decide.
- **Tolerance:** compare coordinates with a named tolerance in the scope's length unit (mm under `N_mm_C`), never `==`.
- **Threading:** the model object is not thread-safe. Use one thread, the one that connected. Long loops report progress and allow cancel.

## Database tables

Fast for bulk work and covers data the object API lacks (verified):

- Read definitions with `DatabaseTables.GetTableForEditingArray(key, group, ref version, ref fields, ref count, ref data)`. `data` is a flat row-major string array. `GetAvailableTables` lists the keys.
- `GetTableForDisplayArray` reads results, but needs `SetLoadPatterns/Cases/CombinationsSelectedForDisplay` first, which changes the selection in the user's UI. Say so.
- Write: `SetTableForEditingArray` for each table, then one `ApplyEditedTables(true, ref fatal, ref errors, ref warnings, ref infos, ref log)`. Treat a non-zero return, `fatal > 0`, or `errors > 0` as failure: call `CancelTableEditing()` and surface `log`. Rows already applied may remain; tell the user. Log warnings.
- Tables applied together must share units. Pass back the `version` you read.
- Parse and format cells with `CultureInfo.InvariantCulture`.
- Never apply in `Dispose`: an exception inside the `using` block would still write partial data. Apply only on an explicit call.

## Objects, names, and selection

- **Bulk reads (verified):** ETABS and SAFE have `FrameObj.GetAllFrames` and `AreaObj.GetAllAreas` (many `ref` arrays, coordinate system `"Global"`). SAP2000 24 needs a per-object fallback: `GetNameList`, then `GetPoints`, `GetSection`, `GetLocalAxes` for each name. Read joints once and index them by name for frames and areas.
- **Names vs. labels (verified):** API calls take the unique name; the user sees story + label. `GetLabelNameList` returns unique names, labels, and stories. A frame and an area can share a unique name, so keep the object type with every id.
- **Lookups (verified):** a "get by name" helper that reads every object costs a full read per call. Read all once and build a dictionary.
- **Selection (verified):** `SelectObj.GetSelected(ref count, ref types, ref names)`, type codes 1 = point, 2 = frame, 5 = area (skip or map the others explicitly). To select: `SelectObj.ClearSelection()`, then `PointObj/FrameObj/AreaObj.SetSelected(name, true, eItemType.Objects)`, then `View.RefreshView(0, false)` so the user sees it.
- Do not pre-validate names by reading whole name lists; let the call fail with its return code.

## Results and design

- Analysis results need a run analysis, and design results need the design run too. Decide whether the command runs them or stops with a clear message **(unverified: the design calls differ per product and code)**.
- Select load cases and combinations for output explicitly (`Results.Setup.DeselectAllCasesAndCombosForOutput`, then `SetCaseSelectedForOutput` / `SetComboSelectedForOutput`) **(unverified)**.

## UI integration

- Keep one session object in the UI: `Connect`, `Reload`, `IsConnected`, `IsBusy`, last error, and a `ModelReloaded` event. Reload when the window is activated, because the user may have switched models.
- After `IsBusy` changes, call `CommandManager.InvalidateRequerySuggested()` so buttons update.
- Catch connection errors at the command and show the message as is; it already tells the user what to do.

## Testing

General rules are in `unit-testing`; this is what is specific to CSI.

- **Unit tests without ETABS (verified pattern):** keep unit conversion, coordinate/tolerance comparison, table shaping (flat array <-> rows, field lookup, invariant parsing), label/id mapping, and classification as plain code on plain data, and test that. The working solution tests only such shared code and none of the adapter.
- `CSiAPIv1` types need the program to do anything; do not fake `cSapModel`. Feed the logic with arrays shaped like the API output (e.g. a flat table array plus field keys) built in the test.
- **Integration tests** need the program running with *Active Instance for API* set and an STA test thread (xUnit runs `[Fact]` on MTA; use `[StaFact]` or an STA thread helper as in `unit-testing`, verified; the working solution has no integration tests, so no helper of its own). Open a small sample model copy, run the call, assert, and do not save. Mark them Integration and keep them out of the default run.
- Test against each program and API generation the user supports (API 1.x only from the net48 build).

## Deployment

- An external app ships the `CSiAPIv1.dll` it was built against beside the exe (the reference project copies it from `CSiApiPath`) and states the supported programs and versions. Remind users of *Active Instance for API* and same privilege level.
- A plugin run by the CSI program implements the program's plugin class (`cPlugin` with `Main(ref cSapModel, ref cPluginCallback)`), is added in the program's plugin menu, and must call `Finish` on the callback when done **(unverified: names and registration per product and version)**. See `release-packaging` for versions and release notes.

## Verify

- A build proves only that it compiles. Test against each program and version the user supports, with the net48 and the modern .NET build if both ship.
- For writes, check the model afterwards (re-read the table or look in the UI), and test a failing case (locked model, bad name) to see the message.
