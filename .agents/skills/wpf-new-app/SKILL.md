---
name: wpf-new-app
description: "Use whenever the user wants to start a new WPF application, tool, or window project from scratch (new solution, new desktop tool, new plugin UI, scaffolding), or to add the standard MVVM base classes, dialog service, and theme to a project that has none. Creates the solution from a ready template instead of writing boilerplate. Not for adding a window, dialog, or user control to an existing app: that is wpf-coding (references/new-view.md). Use together with wpf-coding and csharp-coding."
---

# New WPF app from the template

Start new WPF work from `assets/template` instead of writing boilerplate by hand. The template follows `wpf-coding` and `csharp-coding`: pragmatic MVVM, no DI container, braces on the same line, `using (...) { }` blocks.

## What the template contains

```
Directory.Build.props        LangVersion, Nullable, ImplicitUsings, WindowsTargetFrameworks (net8.0-windows;net48)
src/MyApp.Wpf/               shared WPF library (also usable from a plugin hosted in CAD/CSI/Office)
  MVVM/ViewModelBase.cs      INotifyPropertyChanged + SetProperty
  MVVM/RelayCommand.cs       sync command, CommandManager requery
  MVVM/AsyncRelayCommand.cs  async command: disabled while running, optional onError
  MVVM/IDialogViewModel.cs, DialogViewModelBase.cs   RequestClose(bool), OK/Cancel commands, CanAccept
  Dialogs/DialogService.cs   ShowDialog<TWindow> (modal) and ShowAsync<TWindow> (modeless); owner Window or host HWND
  Themes/ThemeManager.cs     creates an Application when hosted, merges the theme
  Themes/Generic.xaml, Brushes.xaml, Styles.xaml     style keys listed below
src/MyApp/                   WinExe
  App.xaml(.cs)              merges the theme, last-resort DispatcherUnhandledException
  MainWindow.xaml(.cs)       composition root: builds view models, passes delegates for dialogs
  MainViewModel.cs           window-wide state (Status)
  Tabs/Home/                 HomeView + HomeViewModel (async command, error text) and SampleDialog + view model
```

Style keys: `WindowStyle`, `PageScroll`, `TaskGroup`, `BodyText`, `MutedText`, `ErrorText` (collapses when empty), `InputTextBox`, `InputComboBox`, `PrimaryButton`, `SecondaryButton`, `DialogButtonRow`, converter `BooleanToVisibility`. Colors live only in `Brushes.xaml`.

## Steps

1. **Confirm the basics** (ask only what you cannot infer): solution name (a C# namespace such as `Contoso.BeamTool`), destination folder, and target frameworks. Default: `net8.0-windows;net48`. Use net48 only if a host program or users need .NET Framework; check the host's runtime with the domain skill (`autocad-api`, `csi-api`).
2. **Generate.** On Windows, run `scripts/New-WpfApp.ps1 -Name <Name> -Destination <folder>`. It copies the template, replaces the `MyApp` token in paths and contents, and creates the solution with the dotnet CLI if present. Without PowerShell, copy `assets/template` yourself and replace `MyApp` everywhere (file names, folder names, namespaces, pack URIs, `x:Class`).
3. **Adjust** `WindowsTargetFrameworks` and `LangVersion` in `Directory.Build.props`. If the solution will hold more projects (adapters, services), keep them in `src/` and give them the same `TargetFrameworks` property.
4. **Replace the sample.** Rename `Tabs/Home` to the first real feature, or keep Home and add `Tabs/<Feature>/{XView.xaml, XView.xaml.cs, XViewModel.cs}` plus a `TabItem` in `MainWindow.xaml`. Delete `SampleDialog` when no dialog is needed. Fill the `TODO: log` lines with the project's logger. Further views, dialogs, and modeless windows follow `wpf-coding/references/new-view.md`.
5. **Build and run.** Open the generated solution (`.slnx` with a .NET 10 SDK, `.sln` with older ones; Visual Studio 2022 17.13+ opens both) in Visual Studio, set the app project as startup project, and run each target framework (the framework dropdown next to the Run button). Or `dotnet build` from the command line. Open every window once and check the XAML Binding Failures window. Report what was actually run.

## Rules the template encodes

- View models never reference windows. The composition root (`MainWindow`) passes delegates such as `Func<SampleDialogViewModel, bool>` that open dialogs through `DialogService`.
- Commands that do I/O are `AsyncRelayCommand` with `onError`, which shows the message in the view (`Error` + `ErrorText`). `DispatcherUnhandledException` is only a last resort.
- Work that a thread-affine API needs (AutoCAD, CSI, Excel COM) stays on the UI thread; only CPU-bound work moves to `Task.Run`.
- Every window sets `Style="{StaticResource WindowStyle}"`; dialogs add `WindowStartupLocation="CenterOwner"`, `ShowInTaskbar="False"`, OK with `IsDefault`, Cancel with `IsCancel`.
- Resource dictionaries use full pack URIs naming the assembly (`pack://application:,,,/<Name>.Wpf;component/...`), so they also resolve inside a host program.

## UI hosted in another program (plugin)

Reference only `<Name>.Wpf` from the plugin project. Before the first window opens, call `ThemeManager.Initialize()`; open windows with `DialogService.ShowDialog<T>(vm, ownerHandle: hostMainWindowHandle)` so the host window owns them. Thread and document-lock rules come from the host's domain skill.

## Not included on purpose

No DI container, no MVVM library, no logging framework, no custom window chrome. Add them only when the user asks; if the project already uses CommunityToolkit.Mvvm or another library, use that instead of the template's MVVM folder.

## Status of the template

Verified on 2026-12-10: generated with `New-WpfApp.ps1`, built for `net8.0-windows` and `net48` with `dotnet build` (SDK 11.0.100) and with Visual Studio 18 MSBuild, and both builds run (Run command, Options dialog OK, status updates). Not tried: .NET 8/9 SDKs and the `.sln` format.

Two things the build taught:

- `ImplicitUsings` does not add WPF namespaces. Every file states `using System.Windows;`, `System.Windows.Controls`, or `System.Windows.Input` itself; keep doing that in new files.
- .NET 10+ SDKs add referenced projects in `dotnet sln add`, so the script adds one project per call and skips projects already listed.

When you change the template, generate it into a temporary folder, build all targets, and fix the template itself.
