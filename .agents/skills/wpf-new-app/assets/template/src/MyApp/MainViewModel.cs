using MyApp.Wpf.MVVM;

namespace MyApp {
    /// <summary>State shared by the whole window, such as the status line.</summary>
    public sealed class MainViewModel : ViewModelBase {
        private string _status = "Ready.";

        public string Status {
            get => _status;
            set => SetProperty(ref _status, value);
        }
    }
}
