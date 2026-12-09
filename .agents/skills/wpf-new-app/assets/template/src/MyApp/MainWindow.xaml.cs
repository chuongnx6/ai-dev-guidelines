using System.Windows;
using MyApp.Tabs.Home;
using MyApp.Wpf.Dialogs;

namespace MyApp {
    /// <summary>
    /// Composition root: creates the view models and hands each one what it needs (no DI container).
    /// </summary>
    public partial class MainWindow : Window {
        public MainWindow() {
            InitializeComponent();

            var main = new MainViewModel();
            DataContext = main;

            // View models get delegates for UI actions, so they never reference windows.
            ((HomeView)HomeTab.Content).DataContext = new HomeViewModel(
                main,
                viewModel => DialogService.ShowDialog<SampleDialog>(viewModel, this));
        }
    }
}
