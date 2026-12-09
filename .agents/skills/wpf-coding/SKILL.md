---
name: wpf-coding
description: "Use whenever you write, modify, or review XAML, ViewModels, or WPF windows and user controls, together with csharp-coding. Covers pragmatic MVVM, bindings, commands, ObservableCollection and the UI thread, responsive UI, resources and styles, validation, performance, memory leaks, and WPF windows hosted inside another application (plugins)."
---

# WPF Coding

WPF guidance on top of `csharp-coding` and `coding-principles`. Project rules override this skill where they differ.

## First, check what the project already uses

- The MVVM approach: CommunityToolkit.Mvvm (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`), another library, or the project's own `ViewModelBase` / `RelayCommand`. Use it. Do not add an MVVM library without asking.
- Where styles and resources live, and how existing windows are opened.
- Whether the WPF UI runs as a standalone app or inside a host application (see the last section).
- Starting a new app or project with no base classes yet: use the `wpf-new-app` skill and its template instead of writing boilerplate.
- Adding a view (`UserControl`), a modal dialog, or a modeless window to an existing app: follow `references/new-view.md` (files, XAML, view model, and how the composition root wires and opens it).

## Pragmatic MVVM

- Logic and state that matter go in the ViewModel: data, commands, validation, enable/disable rules. The ViewModel has no reference to controls or `Window`, which keeps it testable.
- Code-behind is fine for pure view concerns: focus, scrolling, animations, drag visuals, `PasswordBox`, wiring a window's `Owner`.
- Do not introduce a framework or layers the screen does not need: a small dialog can have a small ViewModel.
- Dialogs and message boxes: keep them out of the ViewModel. Raise an event, call a delegate passed in by the view, or keep the call in the view; choose whatever the project already does.

## Properties and bindings

- Raise `PropertyChanged` for every bound property that changes, using `[CallerMemberName]` or `nameof`, never a hand-typed string. Raise it for dependent computed properties too.
- Choose binding `Mode` and `UpdateSourceTrigger` deliberately (`PropertyChanged` for live input, default `LostFocus` otherwise).
- Binding errors fail silently: in Visual Studio check the XAML Binding Failures window or the Debug Output window while debugging (or enable binding trace) when something does not show.
- Set `d:DataContext` with `d:DesignInstance` so the designer and IntelliSense know the binding types.
- Converters stay small and stateless; logic beyond formatting belongs in the ViewModel.

## Commands

- Buttons and menu items bind to `ICommand`, not click handlers with logic.
- Keep `CanExecute` cheap and refresh it when its inputs change (`NotifyCanExecuteChanged` or `CommandManager.InvalidateRequerySuggested`).
- Async commands: disable while running, catch and report exceptions, and support cancellation for long work. An `async void Execute` that does not catch sends the exception to `DispatcherUnhandledException` or crashes the host; give the command an error callback that shows the message.

## Collections and the UI thread

- `ObservableCollection<T>` for lists the UI must follow; modify it only on the UI thread.
- For large updates, build a new list and replace the collection (or property) once, instead of adding thousands of items one by one.
- Any UI-bound change from a background thread goes through the `Dispatcher`.

## Responsive UI

- Never block the UI thread with long work or `.Result`/`.Wait()`. Use `async`/`await`; move CPU work to `Task.Run`.
- Show progress for operations over about a second, and offer cancel for long ones.
- Exception: work that must run on the UI thread because a thread-affine API requires it cannot be moved; keep it short or split it.

## Resources and styles

- Shared styles, brushes, and templates in a `ResourceDictionary`, merged where needed. `StaticResource` by default; `DynamicResource` only for values that change at runtime (themes).
- Avoid hard-coded sizes and colors scattered in XAML; use styles and named resources.
- Layout with `Grid`/`DockPanel`/`StackPanel` and star sizing, not absolute positions, so windows resize and scale with DPI.

## Validation

- Use `INotifyDataErrorInfo` (or the project's mechanism) so errors show next to the field; validate again in the command before acting.

## Performance and memory

- Keep virtualization on for long lists (`VirtualizingPanel.IsVirtualizing`, `VirtualizationMode="Recycling"`); do not put an `ItemsControl` with many items inside a `ScrollViewer` that measures it at full height.
- Freeze brushes and geometries created in code when they do not change.
- Unsubscribe from events on long-lived objects (services, static events, the host application) when the window closes; otherwise the window leaks. Weak events or `Unloaded`/`Closed` handlers are the usual fix.

## WPF hosted inside another application (plugins)

When the window lives in a host process (CAD, BIM, Office add-ins):

- `Application.Current` may be null or belong to the host. Do not rely on `App.xaml` resources. Either merge resource dictionaries in each window or control, or (seen in working code) create `new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }` once when `Application.Current` is null and merge the theme into it. Always use a full pack URI that names the assembly (`pack://application:,,,/MyAssembly;component/Themes/Generic.xaml`).
- Open windows with the host's own API for modal or modeless windows when it has one, or set the owner to the host main window (`new WindowInteropHelper(window).Owner = hostHwnd`), so focus and minimize behave correctly.
- An external app that talks to a host program (CSI over COM, AutoCAD through a plugin) is not hosted: it keeps its own `App.xaml`, but calls into the host from the UI (STA) thread and should reload host state when its window is activated, because the user may have changed the model.
- Modeless windows must not call the host API from a background thread and may need the host's document locking; check the host's rules (see the domain skill, e.g. `autocad-api` or `csi-api`).
- Keep a single instance of a modeless window where that makes sense, and clean up subscriptions to host events when it closes.

## Verify

- Build, open the window, exercise the changed flow, and check the Output window for binding errors. Report what was actually run.
