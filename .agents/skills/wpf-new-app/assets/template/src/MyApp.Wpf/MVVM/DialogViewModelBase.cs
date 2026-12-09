using System.Windows.Input;

namespace MyApp.Wpf.MVVM {
    public abstract class DialogViewModelBase : ViewModelBase, IDialogViewModel {
        protected DialogViewModelBase() {
            OkCommand = new RelayCommand(() => CloseDialog(true), CanAccept);
            CancelCommand = new RelayCommand(() => CloseDialog(false));
        }

        public event Action<bool>? RequestClose;

        public ICommand OkCommand { get; }
        public ICommand CancelCommand { get; }

        /// <summary>Override to disable OK while the input is invalid.</summary>
        protected virtual bool CanAccept() {
            return true;
        }

        protected void CloseDialog(bool result) {
            RequestClose?.Invoke(result);
        }
    }
}
