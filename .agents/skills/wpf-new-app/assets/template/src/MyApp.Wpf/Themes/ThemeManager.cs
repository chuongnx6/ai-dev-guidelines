using System.Windows;

namespace MyApp.Wpf.Themes {
    /// <summary>Loads the shared theme. Needed when the UI runs inside another program that has no App.xaml.</summary>
    public static class ThemeManager {
        private const string ThemeUri = "pack://application:,,,/MyApp.Wpf;component/Themes/Generic.xaml";
        private static bool _initialized;

        /// <summary>
        /// Ensures an <see cref="Application"/> exists and merges the theme into its resources.
        /// Call once before the first window opens. A standalone app with App.xaml does not need it.
        /// </summary>
        public static void Initialize() {
            if (_initialized) {
                return;
            }

            if (Application.Current == null) {
                // Hosted in another program: create an application that does not shut down when a window closes.
                new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            }

            Application.Current!.Resources.MergedDictionaries.Add(new ResourceDictionary {
                Source = new Uri(ThemeUri, UriKind.Absolute)
            });
            _initialized = true;
        }
    }
}
