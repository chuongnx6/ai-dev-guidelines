using MyApp.Wpf.MVVM;

namespace MyApp.Tabs.Home {
    public sealed class HomeViewModel : ViewModelBase {
        private readonly MainViewModel _main;
        private readonly Func<SampleDialogViewModel, bool> _showOptions;
        private string _name = string.Empty;
        private string? _error;
        private int _repeatCount = 1;

        /// <param name="showOptions">Opens the options dialog; returns <see langword="true"/> on OK.</param>
        public HomeViewModel(MainViewModel main, Func<SampleDialogViewModel, bool> showOptions) {
            _main = main;
            _showOptions = showOptions;
            RunCommand = new AsyncRelayCommand(RunAsync, () => !string.IsNullOrWhiteSpace(Name), ReportError);
            OpenOptionsCommand = new RelayCommand(OpenOptions);
        }

        public string Name {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string? Error {
            get => _error;
            private set => SetProperty(ref _error, value);
        }

        public AsyncRelayCommand RunCommand { get; }
        public RelayCommand OpenOptionsCommand { get; }

        private async Task RunAsync() {
            Error = null;
            _main.Status = "Running...";
            // CPU-bound work goes to Task.Run. Work that a thread-affine API (CAD, CSI, Excel COM)
            // must do stays on the UI thread: keep it short, or split it.
            string result = await Task.Run(() => string.Concat(Enumerable.Repeat(Name.Trim(), _repeatCount)));
            _main.Status = $"Done: {result}";
        }

        private void OpenOptions() {
            var options = new SampleDialogViewModel { RepeatCount = _repeatCount };
            if (_showOptions(options)) {
                _repeatCount = options.RepeatCount;
                _main.Status = $"Repeat count set to {_repeatCount}.";
            }
        }

        private void ReportError(Exception ex) {
            // TODO: log ex with the project's logger.
            Error = ex.Message;
            _main.Status = "Failed.";
        }
    }
}
