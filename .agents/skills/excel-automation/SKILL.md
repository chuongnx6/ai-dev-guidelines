---
name: excel-automation
description: "Use whenever C# code reads or writes Excel workbooks, whether by automating Excel (Microsoft.Office.Interop.Excel / COM) or through a file library (ClosedXML, EPPlus, NPOI, Open XML SDK), or when designing or reviewing an import or export to Excel. Use together with csharp-coding."
---

# Excel Automation from C#

Two different ways to work with Excel, with different pitfalls. Find out which one the solution already uses before writing code, and do not add a second library without asking.

## Choose or confirm the approach

| | Excel Interop (COM) | File library (ClosedXML, EPPlus, NPOI, Open XML SDK) |
|---|---|---|
| Needs Excel installed | Yes | No |
| Works with the open workbook the user sees | Yes | No, files only |
| Speed on large data | Slow per cell, fine with bulk ranges | Fast |
| Typical use | Interact with a workbook the user has open | Generate or read files |

Check the license of a file library before adding it (some versions of EPPlus need a commercial license).

## Common to both

- **Culture:** write numbers as numbers, not formatted strings. When text must be parsed, use `CultureInfo.InvariantCulture`; a comma decimal separator (e.g. vi-VN) breaks culture-default parsing.
- **Units:** put units in the header or a note; never write unlabelled numbers.
- **Indexes:** rows and columns are 1-based in Excel and in most libraries. Convert once at the boundary and say which base an API returns.
- **Headers and layout:** keep column order and header text in one place (a constant list or small mapping), so import and export stay in sync.
- **Reading input:** validate headers first, then each row; report the sheet, row, and column of bad data instead of failing on the first exception.
- **Number formats** for display (decimals, thousands) are set on the cell style, not by rounding the value.
- **File in use:** handle a file that is open in Excel (locked) with a clear message.

## Excel Interop (COM)

Items marked **(verified)** come from a working adapter (net48, net8, net10, `ExcelDna.Interop` for the COM types).

- **Interop types (verified):** on modern .NET, `ExcelDna.Interop` supplies `Microsoft.Office.Interop.Excel` types for every target; alias it as `using Excel = Microsoft.Office.Interop.Excel;` to avoid name clashes.
- **STA thread (verified):** call Excel from an STA thread (the WPF UI thread is one), and open, read, and dispose a session on that same thread.
- **Bulk ranges (verified):** write and read through `Range.Value2` with a 2-D array, never cell by cell. `Value2` returns a 1-based `object[,]`, or a bare value for a single cell; normalize to a zero-based `object?[,]` (1 x 1 for one cell) at the boundary so callers see one shape. Reject multi-area ranges (`range.Areas.Count != 1`).
- **Release every COM object (verified):** keep each one in a local (`Workbooks`, `Workbook`, `Worksheet`, `Range`, `Areas`, `Rows`, ...), release it in `finally` through one helper (`Marshal.ReleaseComObject` guarded for null), and avoid chained calls like `app.Workbooks.Open(...).Sheets[1]`; otherwise `EXCEL.EXE` stays running.
- **Your own instance (verified):** for a temporary workbook, create `new Excel.Application()`, add the workbook, make it visible. On dispose, close it without saving and call `Quit()` only if no other workbooks remain (the user may have opened their own). Never quit an instance you attached to.
- **User closed Excel (verified):** `COMException` with HResult `0x80010108` (RPC_E_DISCONNECTED) or `0x800706BA` (RPC server unavailable) means Excel is gone; treat it as closed during cleanup, not as an error.
- **Edit in Excel, then import (verified):** export a table, keep the session in the ViewModel until Import or Cancel, re-check that the header row is unchanged before reading, and keep the session open after a validation failure so the user can fix and retry.
- Turn off `ScreenUpdating`, set calculation to manual during large writes, and restore both in `finally`.
- Attaching to the user's running Excel (`Marshal.GetActiveObject` on net48; not in .NET Core/5+, which needs a P/Invoke replacement) **(unverified)**: prefer explicit workbook or worksheet parameters when several instances may be open.

## Testing

General rules are in `unit-testing`; this is what is specific to Excel.

- Unit test the shaping code on plain data: `object?[,]` normalization (1-based to 0-based, single cell), header validation, row/column mapping, invariant parsing of cell values. Build the arrays in the test, including `null` cells and numbers stored as text.
- File libraries (ClosedXML, Open XML SDK) can be tested without Excel: write to a temp file, read it back, assert.
- COM interop tests need Excel installed and an STA thread (`[StaFact]` or the STA helper in `unit-testing`); mark them Integration, use a new `Excel.Application`, never the user's instance, and make sure `EXCEL.EXE` is gone after the test (release and quit in `finally`).

## File libraries

- Dispose the workbook or package in a `using (...) { }` block.
- Stream large files where the library supports it instead of loading all rows into memory.
- Formulas written by a library are usually not calculated until Excel opens the file; write values when the reader needs them immediately.
