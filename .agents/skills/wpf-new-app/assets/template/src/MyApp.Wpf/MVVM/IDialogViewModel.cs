namespace MyApp.Wpf.MVVM {
    /// <summary>A view model that asks its window to close; <see langword="true"/> means OK.</summary>
    public interface IDialogViewModel {
        event Action<bool>? RequestClose;
    }
}
