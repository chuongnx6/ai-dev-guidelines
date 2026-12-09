# CSI API patterns (from working code)

Copy and adapt. Names (`CSiModel`, `Logger`, exception types) are placeholders for whatever the solution uses. Code style: braces on the same line, `using (...) { }` blocks.

## Contents

1. Return-code helper
2. Unit scope
3. Connect with version checks
4. Recognize "function too new for this program"
5. Save database tables
6. Read a flat table array

## 1. Return-code helper

```csharp
public static class CSiCall {
    // Pass the API call directly so the message contains its source text.
    public static void Check(int returnCode, [CallerArgumentExpression(nameof(returnCode))] string? call = null) {
        if (returnCode != 0) {
            throw new CSiApiException(call, returnCode);
        }
    }
}

// Usage
CSiCall.Check(sapModel.FrameObj.GetPoints(name, ref start, ref end));
```

## 2. Unit scope

```csharp
public sealed class UnitScope : IDisposable {
    private readonly cSapModel _sapModel;
    private readonly eUnits _previousUnits;
    private bool _disposed;

    public UnitScope(cSapModel sapModel, eUnits units) {
        _sapModel = sapModel;
        _previousUnits = _sapModel.GetPresentUnits();
        if (units != _previousUnits) {
            CSiCall.Check(_sapModel.SetPresentUnits(units));
        }
    }

    public void Dispose() {
        if (_disposed) {
            return;
        }
        _disposed = true;
        try {
            if (_sapModel.GetPresentUnits() != _previousUnits) {
                CSiCall.Check(_sapModel.SetPresentUnits(_previousUnits));
            }
        } catch (Exception ex) {
            // Throwing from Dispose would hide the exception that ended the scope.
            Logger.Error($"Failed to restore CSi present units to {_previousUnits}.", ex);
        }
    }
}

// Usage
using (new UnitScope(sapModel, eUnits.kN_m_C)) {
    CSiCall.Check(sapModel.FrameObj.GetAllFrames(/* ... */));
}
```

## 3. Connect with version checks

```csharp
private const string TypeLibKey = @"TypeLib\{F896D55D-8BDF-4232-B9AB-4B210897A81D}\1.0\0";

public static (cOAPI Api, cSapModel Model, double ApiVersion) Connect(string progId, string name) {
    if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA) {
        throw new InvalidOperationException($"Connecting to {name} requires an STA thread.");
    }

    cHelper helper = new Helper();
    cOAPI api = helper.GetObject(progId) ?? throw new InvalidOperationException(
        $"No {name} instance is active for the API. Open a model; in v22 and later also choose " +
        "Tools > Active Instance for API. Run both programs at the same privilege level.");

    double apiVersion = api.GetOAPIVersionNumber();
    EnsureSupported(name, apiVersion);
    return (api, api.SapModel, apiVersion);
}

private static void EnsureSupported(string name, double apiVersion) {
    if (apiVersion < 2) {
#if NET48
        return;   // API 1.x uses .NET Remoting: works on .NET Framework only.
#else
        throw new InvalidOperationException($"{name} uses API {apiVersion:0.000}, which needs the net48 build.");
#endif
    }

    // API 2.x marshals by member index through the registered type library.
    string platform = Environment.Is64BitProcess ? "win64" : "win32";
    using (RegistryKey? key = Registry.ClassesRoot.OpenSubKey($@"{TypeLibKey}\{platform}")) {
        if (key?.GetValue(null) is not string tlbPath) {
            return;
        }
        string? dir = Path.GetDirectoryName(tlbPath);
        string dll = dir is null ? string.Empty : Path.Combine(dir, "CSiAPIv1.dll");
        if (!File.Exists(dll)) {
            return;
        }
        int registeredMajor = FileVersionInfo.GetVersionInfo(dll).FileMajorPart;
        if (registeredMajor != (int)apiVersion) {
            throw new InvalidOperationException(
                $"{name} uses API {apiVersion:0.000}, but the registered CSiAPIv1 type library is {registeredMajor}.x " +
                $"({tlbPath}). Run Register{name}.exe as administrator from the {name} folder, then connect again.");
        }
    }
}
```

## 4. Recognize "function too new for this program"

```csharp
static bool IsApiVersionTooOld(Exception ex) {
    MethodBase? site = ex.TargetSite;
    return site?.Name == "CheckVersion"
        && site.DeclaringType?.FullName?.StartsWith("CSiAPIv1.cWrapper", StringComparison.Ordinal) == true;
}
```

The exact `DeclaringType` name of the generic wrapper is (unverified); log `ex.TargetSite` once on the user's machine and adjust.

## 5. Save database tables

```csharp
public void Save(IReadOnlyList<Table> tables) {
    EnsureUnlocked();
    cDatabaseTables db = sapModel.DatabaseTables;
    int returnCode;
    int fatal = 0, errors = 0, warnings = 0, infos = 0;
    string? log = null;

    try {
        using (new UnitScope(sapModel, tables[0].Units)) {
            foreach (Table table in tables) {
                int version = table.Version;
                string[] fields = table.CopyFields();
                string[] data = table.ToFlatArray();
                CSiCall.Check(db.SetTableForEditingArray(table.Key, ref version, ref fields, table.RowCount, ref data));
            }
            returnCode = db.ApplyEditedTables(true, ref fatal, ref errors, ref warnings, ref infos, ref log);
        }
    } catch {
        CancelEditing();
        throw;
    }

    if (returnCode != 0 || fatal > 0 || errors > 0) {
        CancelEditing();
        // Rows already applied may remain in the model.
        throw new TableImportException(fatal, errors, log);
    }
    if (warnings > 0) {
        Logger.Warning($"CSi applied tables with {warnings} warning(s).{Environment.NewLine}{log}");
    }
}

private void CancelEditing() {
    try {
        CSiCall.Check(sapModel.DatabaseTables.CancelTableEditing());
    } catch (Exception ex) {
        // Called on failure paths; keep the original exception.
        Logger.Error("Failed to cancel CSi table editing.", ex);
    }
}
```

## 6. Read a flat table array

```csharp
int version = 0, recordCount = 0;
string[]? fields = null, data = null;
using (new UnitScope(sapModel, units)) {
    CSiCall.Check(sapModel.DatabaseTables.GetTableForEditingArray(
        tableKey, "All", ref version, ref fields, ref recordCount, ref data));
}

int columnCount = fields!.Length;
for (int row = 0; row < recordCount; row++) {
    for (int col = 0; col < columnCount; col++) {
        string cell = data![row * columnCount + col];
        // double.Parse(cell, CultureInfo.InvariantCulture) for numbers
    }
}
```
