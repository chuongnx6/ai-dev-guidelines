using System.Windows.Input;

namespace MyApp.Wpf.MVVM {
    /// <summary>Command for synchronous actions. WPF re-queries <c>CanExecute</c> on user input.</summary>
    public class RelayCommand : ICommand {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null) {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) {
            return _canExecute == null || _canExecute();
        }

        public void Execute(object? parameter) {
            _execute();
        }

        /// <summary>Re-queries every command; call after state changes that no user input triggers.</summary>
        public static void RaiseCanExecuteChanged() {
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
