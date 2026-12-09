using System.Windows;
using System.Windows.Threading;

namespace MyApp {
    public partial class App : Application {
        // Last line of defense: report instead of crashing. Commands should catch and report their own errors first.
        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) {
            // TODO: log e.Exception with the project's logger.
            MessageBox.Show(e.Exception.Message, "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
