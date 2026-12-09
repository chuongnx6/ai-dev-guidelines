using MyApp.Wpf.MVVM;

namespace MyApp.Tabs.Home {
    public sealed class SampleDialogViewModel : DialogViewModelBase {
        private int _repeatCount = 1;

        public int RepeatCount {
            get => _repeatCount;
            set => SetProperty(ref _repeatCount, value);
        }

        protected override bool CanAccept() {
            return RepeatCount >= 1 && RepeatCount <= 10;
        }
    }
}
