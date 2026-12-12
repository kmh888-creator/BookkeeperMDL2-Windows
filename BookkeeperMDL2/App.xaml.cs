using System;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace BookkeeperMDL2
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            UnhandledException += OnUnhandledException;
        }

        private static void OnUnhandledException(object sender, Windows.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            // 不让单个异常拖垮整个进程，保留界面存活
            e.Handled = true;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            try
            {
                var root = Window.Current.Content as Frame;
                if (root == null)
                {
                    root = new Frame();
                    Window.Current.Content = root;
                }

                if (root.Content == null)
                {
                    root.Navigate(typeof(MainPage));
                }

                Window.Current.Activate();
            }
            catch (Exception ex)
            {
                Window.Current.Content = new TextBlock
                {
                    Text = "启动失败：" + ex.Message,
                    Foreground = new SolidColorBrush(Windows.UI.Colors.Red),
                    Margin = new Thickness(24),
                    TextWrapping = TextWrapping.Wrap,
                };
                Window.Current.Activate();
            }
        }
    }
}
