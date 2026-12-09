using System.Windows;
using System.Windows.Interop;
using MyApp.Wpf.MVVM;

namespace MyApp.Wpf.Dialogs {
    /// <summary>Opens windows for view models without the view model knowing about windows.</summary>
    public static class DialogService {
        /// <summary>Shows a modal dialog and returns <see langword="true"/> when the view model closed it with OK.</summary>
        /// <param name="owner">Owner window; <see langword="null"/> uses the application's main window.</param>
        /// <param name="ownerHandle">Owner window handle for a host program (CAD, Office); used when <paramref name="owner"/> is null.</param>
        public static bool ShowDialog<TWindow>(IDialogViewModel viewModel, Window? owner = null, IntPtr ownerHandle = default)
            where TWindow : Window, new() {
            var window = new TWindow { DataContext = viewModel };
            SetOwner(window, owner, ownerHandle);

            void OnRequestClose(bool isOk) {
                // Setting DialogResult closes a modal window.
                window.DialogResult = isOk;
            }

            viewModel.RequestClose += OnRequestClose;
            try {
                return window.ShowDialog() == true;
            } finally {
                viewModel.RequestClose -= OnRequestClose;
            }
        }

        /// <summary>
        /// Shows a modeless window. The task completes when it closes, with <see langword="true"/> when the view
        /// model closed it with OK.
        /// </summary>
        public static Task<bool> ShowAsync<TWindow>(IDialogViewModel? viewModel, Window? owner = null, IntPtr ownerHandle = default)
            where TWindow : Window, new() {
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var window = new TWindow { DataContext = viewModel };
            SetOwner(window, owner, ownerHandle);
            bool accepted = false;

            void OnRequestClose(bool isOk) {
                accepted = isOk;
                window.Close();
            }

            void OnClosed(object? sender, EventArgs e) {
                if (viewModel != null) {
                    viewModel.RequestClose -= OnRequestClose;
                }
                window.Closed -= OnClosed;
                result.TrySetResult(accepted);
            }

            if (viewModel != null) {
                viewModel.RequestClose += OnRequestClose;
            }
            window.Closed += OnClosed;
            window.Show();
            return result.Task;
        }

        private static void SetOwner(Window window, Window? owner, IntPtr ownerHandle) {
            if (owner != null) {
                window.Owner = owner;
            } else if (ownerHandle != IntPtr.Zero) {
                new WindowInteropHelper(window).Owner = ownerHandle;
            } else if (Application.Current?.MainWindow is { IsLoaded: true } mainWindow && mainWindow != window) {
                window.Owner = mainWindow;
            }
        }
    }
}
