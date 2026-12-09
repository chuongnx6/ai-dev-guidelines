# Adding a view, dialog, or window to an existing app

Recipes for the three usual additions to a WPF app that already exists. They use the base classes, styles, and `DialogService` of the `wpf-new-app` template (`ViewModelBase`, `RelayCommand`, `DialogViewModelBase`, `WindowStyle`, `PrimaryButton`, ...). If the project uses something else, keep the shape and swap the names: for CommunityToolkit.Mvvm, `ViewModelBase` -> `ObservableObject`, `SetProperty` stays, `RelayCommand` -> its `RelayCommand` or `[RelayCommand]`. Follow how the project already opens windows if that differs.

`MyApp` stands for the app's namespace and `Report` for the feature. Each file states its WPF `using` lines, because `ImplicitUsings` does not add WPF namespaces.

Pick the kind:

| Need | Make |
| --- | --- |
| A screen or panel inside a window (a tab, a section of a page) | **View**: `UserControl` + view model |
| Ask the user something and wait for OK/Cancel | **Modal dialog**: `Window` + `DialogViewModelBase` |
| A window that stays open while the user keeps working | **Modeless window**: `Window` + view model, single instance |

## View (UserControl + view model)

Files: `Tabs/Report/ReportView.xaml`, `ReportView.xaml.cs`, `ReportViewModel.cs`.

```xml
<UserControl x:Class="MyApp.Tabs.Report.ReportView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
             xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
             xmlns:local="clr-namespace:MyApp.Tabs.Report"
             mc:Ignorable="d"
             d:DataContext="{d:DesignInstance Type=local:ReportViewModel}">
    <ScrollViewer Style="{StaticResource PageScroll}">
        <StackPanel>
            <GroupBox Header="Report" Style="{StaticResource TaskGroup}">
                <StackPanel>
                    <TextBlock Text="{Binding Title}" Style="{StaticResource BodyText}" />
                    <StackPanel Orientation="Horizontal">
                        <Button Content="Rename..." Command="{Binding RenameCommand}" Style="{StaticResource PrimaryButton}" Margin="0,0,6,0" />
                        <Button Content="Preview" Command="{Binding ShowPreviewCommand}" Style="{StaticResource SecondaryButton}" />
                    </StackPanel>
                </StackPanel>
            </GroupBox>
        </StackPanel>
    </ScrollViewer>
</UserControl>
```

```csharp
using System.Windows.Controls;

namespace MyApp.Tabs.Report {
    public partial class ReportView : UserControl {
        public ReportView() {
            InitializeComponent();
        }
    }
}
```

```csharp
using MyApp.Wpf.MVVM;

namespace MyApp.Tabs.Report {
    public sealed class ReportViewModel : ViewModelBase {
        private readonly MainViewModel _main;
        private readonly Func<RenameDialogViewModel, bool> _showRename;
        private string _title = "Untitled";

        /// <param name="showRename">Opens the rename dialog; returns <see langword="true"/> on OK.</param>
        /// <param name="showPreview">Opens or activates the preview window.</param>
        public ReportViewModel(MainViewModel main, Func<RenameDialogViewModel, bool> showRename, Action showPreview) {
            _main = main;
            _showRename = showRename;
            RenameCommand = new RelayCommand(Rename);
            ShowPreviewCommand = new RelayCommand(showPreview);
        }

        public string Title {
            get => _title;
            private set => SetProperty(ref _title, value);
        }

        public RelayCommand RenameCommand { get; }
        public RelayCommand ShowPreviewCommand { get; }

        private void Rename() {
            var dialog = new RenameDialogViewModel { NewName = Title };
            if (_showRename(dialog)) {
                Title = dialog.NewName.Trim();
                _main.Status = $"Renamed to {Title}.";
            }
        }
    }
}
```

Wire it up:

- **As a tab:** add `xmlns:report="clr-namespace:MyApp.Tabs.Report"` and `<TabItem x:Name="ReportTab" Header="Report"><report:ReportView /></TabItem>` to `MainWindow.xaml`, and build the view model in the composition root (`MainWindow` constructor), as the template does for Home: `((ReportView)ReportTab.Content).DataContext = new ReportViewModel(main, ..., ...);`
- **As a part of another view:** the parent view model owns the child as a property (`public ReportViewModel Report { get; }`), and the parent view binds it: `<report:ReportView DataContext="{Binding Report}" />`.

A view never sets its own `DataContext` in XAML or code-behind; whoever creates the view model sets it, so the view model can take arguments.

## Modal dialog (Window + DialogViewModelBase)

Files next to the feature that opens it: `RenameDialog.xaml`, `RenameDialog.xaml.cs`, `RenameDialogViewModel.cs`.

```xml
<Window x:Class="MyApp.Tabs.Report.RenameDialog"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:local="clr-namespace:MyApp.Tabs.Report"
        mc:Ignorable="d"
        d:DataContext="{d:DesignInstance Type=local:RenameDialogViewModel}"
        Style="{StaticResource WindowStyle}" Title="Rename"
        SizeToContent="WidthAndHeight" ResizeMode="NoResize"
        WindowStartupLocation="CenterOwner" ShowInTaskbar="False"
        FocusManager.FocusedElement="{Binding ElementName=NameBox}">
    <StackPanel Margin="12" MinWidth="260">
        <TextBlock Text="New name" Style="{StaticResource BodyText}" />
        <TextBox x:Name="NameBox" Text="{Binding NewName, UpdateSourceTrigger=PropertyChanged}" Style="{StaticResource InputTextBox}" />
        <StackPanel Style="{StaticResource DialogButtonRow}">
            <Button Content="OK" IsDefault="True" Command="{Binding OkCommand}" Style="{StaticResource PrimaryButton}" Margin="0,0,6,0" />
            <Button Content="Cancel" IsCancel="True" Style="{StaticResource SecondaryButton}" />
        </StackPanel>
    </StackPanel>
</Window>
```

```csharp
using System.Windows;

namespace MyApp.Tabs.Report {
    public partial class RenameDialog : Window {
        public RenameDialog() {
            InitializeComponent();
        }
    }
}
```

```csharp
using MyApp.Wpf.MVVM;

namespace MyApp.Tabs.Report {
    public sealed class RenameDialogViewModel : DialogViewModelBase {
        private string _newName = string.Empty;

        public string NewName {
            get => _newName;
            set => SetProperty(ref _newName, value);
        }

        protected override bool CanAccept() {
            return !string.IsNullOrWhiteSpace(NewName);
        }
    }
}
```

Rules:

- The view model that needs the answer gets a `Func<RenameDialogViewModel, bool>`; the composition root passes `vm => DialogService.ShowDialog<RenameDialog>(vm, this)`. The calling view model fills the dialog view model, calls the delegate, and reads the values only when it returns `true`.
- OK binds `OkCommand` (closes through `RequestClose`), Cancel only sets `IsCancel` (WPF closes a modal window with `DialogResult = false`). `CanAccept` disables OK while the input is invalid. WPF re-checks it on user input (`CommandManager`); after a change made only in code, call `RelayCommand.RaiseCanExecuteChanged()`.
- No `DialogResult`, `Close()`, or owner logic in the dialog's code-behind.

## Modeless window (single instance)

Files: `PreviewWindow.xaml`, `PreviewWindow.xaml.cs`, `PreviewViewModel.cs`.

```xml
<Window x:Class="MyApp.Tabs.Report.PreviewWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        xmlns:local="clr-namespace:MyApp.Tabs.Report"
        mc:Ignorable="d"
        d:DataContext="{d:DesignInstance Type=local:PreviewViewModel}"
        Style="{StaticResource WindowStyle}" Title="Preview"
        Width="360" Height="240" MinWidth="240" MinHeight="160"
        WindowStartupLocation="CenterOwner">
    <DockPanel Margin="12">
        <StackPanel DockPanel.Dock="Bottom" Style="{StaticResource DialogButtonRow}">
            <Button Content="Close" Click="OnCloseClick" Style="{StaticResource SecondaryButton}" />
        </StackPanel>
        <TextBlock Text="{Binding Text}" Style="{StaticResource BodyText}" />
    </DockPanel>
</Window>
```

```csharp
using System.Windows;

namespace MyApp.Tabs.Report {
    public partial class PreviewWindow : Window {
        public PreviewWindow() {
            InitializeComponent();
        }

        // Closing a modeless window is a pure view concern; IsCancel only closes modal windows.
        private void OnCloseClick(object sender, RoutedEventArgs e) {
            Close();
        }
    }
}
```

```csharp
using MyApp.Wpf.MVVM;

namespace MyApp.Tabs.Report {
    public sealed class PreviewViewModel : ViewModelBase {
        private string _text = string.Empty;

        public string Text {
            get => _text;
            set => SetProperty(ref _text, value);
        }
    }
}
```

The composition root keeps the single instance and passes `ShowPreview` as the `Action`:

```csharp
private PreviewWindow? _preview;

private void ShowPreview() {
    if (_preview != null) {
        _preview.Activate();
        return;
    }

    var viewModel = new PreviewViewModel { Text = "..." };
    _preview = new PreviewWindow { DataContext = viewModel, Owner = this };
    // Unsubscribe here from anything long-lived the view model listens to, or the window leaks.
    _preview.Closed += (sender, e) => _preview = null;
    _preview.Show();
}
```

- Setting `Owner` keeps the window above its owner and closes it with the owner. To get a result when the window closes, derive the view model from `DialogViewModelBase` and use `await DialogService.ShowAsync<PreviewWindow>(vm, this)`.
- A modeless window must not call a thread-affine host API from a background thread, and may need the host's document lock (see the domain skill).

## Hosted in another program (plugin)

The same files work in a plugin that references only `MyApp.Wpf`. Call `ThemeManager.Initialize()` once before the first window, then `DialogService.ShowDialog<RenameDialog>(vm, ownerHandle: hostMainWindowHandle)`, or the host's own window API when it has one (see the domain skill). Without `App.xaml`, `StaticResource` keys resolve from the application resources that `ThemeManager` fills, so call it before `InitializeComponent` of any window.

These recipes were built into an app generated from the `wpf-new-app` template and run for `net48` and `net8.0-windows` on 2026-12-10 (tab shows, OK disabled for a blank name, OK and Cancel, one preview window after two clicks, reopen after Close). The hosted variant was not run.

## Checklist

- [ ] Files in the feature folder; namespace matches the folder.
- [ ] `d:DataContext` set; the creator, not the view, sets `DataContext`.
- [ ] Windows use `WindowStyle`; dialogs `CenterOwner`, `ShowInTaskbar="False"`, OK `IsDefault`, Cancel `IsCancel`.
- [ ] View models get delegates, never windows.
- [ ] Built for every target framework, opened once, Binding Failures window checked.
