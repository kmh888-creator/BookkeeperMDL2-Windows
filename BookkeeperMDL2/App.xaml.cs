using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BookkeeperMDL2
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            Suspending += OnSuspended;
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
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

        private void OnSuspended(object sender, SuspendingEventArgs e)
        {
            // 本地数据已在每次变更后即时写入 LocalSettings，无需额外挂起处理。
        }
    }
}
