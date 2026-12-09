# AutoCAD .NET patterns (from working code)

Copy and adapt. `Logger` and the names are placeholders. Code style: braces on the same line, `using (...) { }` blocks.

## Contents

1. Multi-target csproj
2. Application alias and entry point
3. Main-thread invoker
4. Transaction helpers
5. Prompts: point and selection

## 1. Multi-target csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net8.0-windows;net48</TargetFrameworks>
    <UseWindowsForms>true</UseWindowsForms>
    <!-- AutoCAD loads the plugin from its folder, so NuGet dependencies must be copied there. -->
    <CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>
  </PropertyGroup>

  <ItemGroup>
    <!-- Keep WinForms out of implicit usings; it clashes with AutoCAD and WPF names. -->
    <Using Remove="System.Windows.Forms" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'net48'">
    <PackageReference Include="AutoCAD.NET" Version="20.0.0" ExcludeAssets="runtime" />
    <Reference Include="System.Windows.Forms" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0-windows'">
    <PackageReference Include="AutoCAD.NET.Core" Version="25.0.0" ExcludeAssets="runtime" />
    <PackageReference Include="AutoCAD.NET.Model" Version="25.0.0" ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

Package versions: use the ones the solution already pins (central package management). `AutoCAD.NET` 20.0.0 is the AutoCAD 2015+ (R20) API surface for net48 in the working plugin.

## 2. Application alias and entry point

```csharp
#if NET48
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Application;
#else
using AcadApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;
#endif

[assembly: ExtensionApplication(typeof(MyPlugin.PluginEntry))]
namespace MyPlugin {
    public sealed class PluginEntry : IExtensionApplication {
        public void Initialize() {
            try {
                // Startup loading may precede installation of AutoCAD's synchronization context.
                var mainThreadContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
                // ... create services, start listeners
                WriteToCommandLine("\n[MyPlugin] Loaded.\n");
            } catch (System.Exception ex) {
                WriteToCommandLine($"\n[MyPlugin] Failed to load: {ex.Message}\n");
                Logger.Error("Plugin initialization failed", ex);
            }
        }

        public void Terminate() {
            // stop listeners
        }

        private static void WriteToCommandLine(string message) {
            AcadApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(message);
        }
    }
}
```

## 3. Main-thread invoker

```csharp
internal sealed class MainThreadInvoker {
    private readonly SynchronizationContext _context;

    public MainThreadInvoker(SynchronizationContext context) {
        _context = context;
    }

    public Task<T> InvokeAsync<T>(Func<T> func, CancellationToken cancellationToken = default) {
        // Keep awaiting continuations from running inline on the AutoCAD thread.
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (cancellationToken.IsCancellationRequested) {
            completion.TrySetCanceled(cancellationToken);
            return completion.Task;
        }

        CancellationTokenRegistration registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        _context.Post(_ => {
            try {
                // Cancellation may arrive while the callback is queued.
                if (cancellationToken.IsCancellationRequested) {
                    completion.TrySetCanceled(cancellationToken);
                    return;
                }
                completion.TrySetResult(func());
            } catch (Exception ex) {
                completion.TrySetException(ex);
            } finally {
                registration.Dispose();
            }
        }, null);
        return completion.Task;
    }
}
```

A prompt that is already running cannot be interrupted by cancellation, and a client-side timeout does not cancel the AutoCAD work.

## 4. Transaction helpers

```csharp
// Call on the AutoCAD thread; a document lock does not marshal threads.
internal static void Write(Action<Database, Transaction> action) {
    Document doc = AcadApp.DocumentManager.MdiActiveDocument
        ?? throw new InvalidOperationException("No drawing is open in AutoCAD.");

    // Code outside a document command needs an explicit write lock.
    using (doc.LockDocument()) {
        Database db = doc.Database;
        using (Transaction tr = db.TransactionManager.StartTransaction()) {
            try {
                action(db, tr);
                tr.Commit();
            } catch (OperationCanceledException) {
                // A canceled prompt is a normal outcome; no error log.
                tr.Abort();
                throw;
            } catch (Exception ex) {
                tr.Abort();
                Logger.Error($"Transaction aborted in {doc.Name}", ex);
                throw;
            }
        }
    }
}

internal static T Read<T>(Func<Database, Transaction, T> read) {
    Document doc = AcadApp.DocumentManager.MdiActiveDocument
        ?? throw new InvalidOperationException("No drawing is open in AutoCAD.");
    using (Transaction tr = doc.Database.TransactionManager.StartTransaction()) {
        T result = read(doc.Database, tr);
        tr.Abort();   // read-only: nothing to commit
        return result;
    }
}

// Adding an entity to model space
Write((db, tr) => {
    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    var space = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
    var line = new Line(new Point3d(0, 0, 0), new Point3d(1000, 0, 0));
    space.AppendEntity(line);
    tr.AddNewlyCreatedDBObject(line, true);
});
```

## 5. Prompts: point and selection

```csharp
Editor editor = doc.Editor;

PromptPointResult point = editor.GetPoint(new PromptPointOptions("\nPick a point: "));
if (point.Status != PromptStatus.OK) {
    throw new OperationCanceledException($"Prompt ended with status {point.Status}.");
}
// The picked point is in the current UCS; store WCS.
Point3d wcs = point.Value.TransformBy(editor.CurrentUserCoordinateSystem);

// A DXF type filter
var filter = new SelectionFilter(new[] {
    new TypedValue((int)DxfCode.Start, "LINE,LWPOLYLINE"),
    new TypedValue((int)DxfCode.LayerName, "S-BEAM")
});

PromptSelectionResult selection = editor.GetSelection(new PromptSelectionOptions {
    MessageForAdding = "\nSelect objects: "
}, filter);
switch (selection.Status) {
    case PromptStatus.OK:
        ObjectId[] ids = selection.Value.GetObjectIds();
        break;
    case PromptStatus.Cancel:
        throw new OperationCanceledException("Selection canceled.");
    case PromptStatus.Error:
        // Enter with nothing selected (or the filter rejected every pick): valid empty result.
        break;
    default:
        throw new InvalidOperationException($"Selection ended with status {selection.Status}.");
}

```
