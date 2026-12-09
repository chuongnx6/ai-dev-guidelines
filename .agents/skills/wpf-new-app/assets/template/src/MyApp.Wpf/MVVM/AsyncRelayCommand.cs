using System.Windows.Input;

namespace MyApp.Wpf.MVVM {
    /// <summary>
    /// Command for asynchronous actions. Disabled while running, so a double click does not start it twice.
    /// </summary>
    public class AsyncRelayCommand : ICommand {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;
        private readonly Action<Exception>? _onError;
        private bool _isExecuting;

        /// <param name="onError">
        /// Reports an exception from <paramref name="execute"/>. Without it the exception reaches
        /// <c>Application.DispatcherUnhandledException</c>.
        /// </param>
        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null, Action<Exception>? onError = null) {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
            _onError = onError;
        }

        public event EventHandler? CanExecuteChanged {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool IsExecuting => _isExecuting;

        public bool CanExecute(object? parameter) {
            return !_isExecuting && (_canExecute == null || _canExecute());
        }

        // async void is acceptable only here: ICommand.Execute is an event-like entry point.
        public async void Execute(object? parameter) {
            if (!CanExecute(parameter)) {
                return;
            }

            _isExecuting = true;
            CommandManager.InvalidateRequerySuggested();
            try {
                await _execute();
            } catch (Exception ex) when (_onError != null) {
                _onError(ex);
            } finally {
                _isExecuting = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
}
