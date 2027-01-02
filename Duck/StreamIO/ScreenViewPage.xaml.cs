using System.Net;
using System.Net.Sockets;

namespace StreamIO
{
    public partial class ScreenViewPage : ContentPage
    {
        private readonly ScreenConnection mConnection;
        private readonly object mFrameLock = new object();
        private byte[]? mPendingFrameOrNull;
        private bool mbFrameDispatchPending;
        private bool mbFullscreen;

        public ScreenViewPage()
        {
            InitializeComponent();
            mConnection = new ScreenConnection();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            mConnection.StatusChanged += updateStatus;
            mConnection.FrameReceived += onFrameReceived;
            updateStatus();
        }

        protected override void OnDisappearing()
        {
            exitFullscreen();
            mConnection.FrameReceived -= onFrameReceived;
            mConnection.StatusChanged -= updateStatus;
            mConnection.Disconnect();
            lock (mFrameLock)
            {
                mPendingFrameOrNull = null;
                mbFrameDispatchPending = false;
            }
            ScreenImage.Source = null;
            base.OnDisappearing();
        }

        protected override bool OnBackButtonPressed()
        {
            if (mbFullscreen)
            {
                exitFullscreen();
                return true;
            }
            return base.OnBackButtonPressed();
        }

        private async void OnConnectClicked(object? sender, EventArgs e)
        {
            if (mConnection.IsRunning)
            {
                mConnection.Disconnect();
                return;
            }

            string address = string.Empty;
            if (AddressEntry.Text != null)
            {
                address = AddressEntry.Text.Trim();
            }
            int port;
            IPAddress? parsedAddress = null;
            if (!IPAddress.TryParse(address, out parsedAddress) ||
                parsedAddress == null ||
                parsedAddress.AddressFamily != AddressFamily.InterNetwork)
            {
                StatusLabel.Text = "올바른 IPv4 주소를 입력하세요.";
                return;
            }
            if (!int.TryParse(PortEntry.Text, out port) || port < 1 || port > 65535)
            {
                StatusLabel.Text = "포트는 1~65535 사이여야 합니다.";
                return;
            }

            await mConnection.ConnectAsync(address, port);
        }

        private void OnFullscreenClicked(object? sender, EventArgs e)
        {
            enterFullscreen();
        }

        private void OnExitFullscreenClicked(object? sender, EventArgs e)
        {
            exitFullscreen();
        }

        private void enterFullscreen()
        {
            if (mbFullscreen)
            {
                return;
            }
            mbFullscreen = true;
            ControlPanel.IsVisible = false;
            Grid.SetColumn(VideoContainer, 0);
            Grid.SetColumnSpan(VideoContainer, 2);
            RootGrid.Padding = new Thickness(0);
            RootGrid.ColumnSpacing = 0;
            ExitFullscreenButton.IsVisible = true;
            Shell.SetNavBarIsVisible(this, false);
            Shell.SetTabBarIsVisible(this, false);
            setSystemBarsVisible(false);
        }

        private void exitFullscreen()
        {
            if (!mbFullscreen)
            {
                return;
            }
            mbFullscreen = false;
            Grid.SetColumn(VideoContainer, 1);
            Grid.SetColumnSpan(VideoContainer, 1);
            RootGrid.Padding = new Thickness(16);
            RootGrid.ColumnSpacing = 16;
            ControlPanel.IsVisible = true;
            ExitFullscreenButton.IsVisible = false;
            Shell.SetNavBarIsVisible(this, true);
            Shell.SetTabBarIsVisible(this, true);
            setSystemBarsVisible(true);
        }

        private static void setSystemBarsVisible(bool bVisible)
        {
#if ANDROID
            Android.App.Activity? activityOrNull = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activityOrNull == null)
            {
                return;
            }
            Android.Views.Window? windowOrNull = activityOrNull.Window;
            if (windowOrNull == null)
            {
                return;
            }
            Android.Views.View? decorViewOrNull = windowOrNull.DecorView;
            if (decorViewOrNull == null)
            {
                return;
            }
            AndroidX.Core.View.WindowInsetsControllerCompat? controllerOrNull =
                AndroidX.Core.View.WindowCompat.GetInsetsController(windowOrNull, decorViewOrNull);
            if (controllerOrNull == null)
            {
                return;
            }
            if (bVisible)
            {
                controllerOrNull.Show(AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars());
            }
            else
            {
                controllerOrNull.Hide(AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars());
                controllerOrNull.SystemBarsBehavior = AndroidX.Core.View.WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            }
#endif
        }

        private void updateStatus()
        {
            MainThread.BeginInvokeOnMainThread(delegate
            {
                StatusLabel.Text = mConnection.Status;
                ConnectButton.Text = mConnection.IsRunning ? "연결 해제" : "연결 시작";
                AddressEntry.IsEnabled = !mConnection.IsRunning;
                PortEntry.IsEnabled = !mConnection.IsRunning;
            });
        }

        private void onFrameReceived(byte[] jpegBytes)
        {
            bool bDispatch;
            lock (mFrameLock)
            {
                mPendingFrameOrNull = jpegBytes;
                bDispatch = !mbFrameDispatchPending;
                mbFrameDispatchPending = true;
            }
            if (bDispatch)
            {
                MainThread.BeginInvokeOnMainThread(displayPendingFrame);
            }
        }

        private void displayPendingFrame()
        {
            byte[]? frameOrNull;
            lock (mFrameLock)
            {
                frameOrNull = mPendingFrameOrNull;
                mPendingFrameOrNull = null;
            }
            if (frameOrNull != null && IsVisible)
            {
                byte[] frameBytes = frameOrNull;
                ScreenImage.Source = ImageSource.FromStream(() => new MemoryStream(frameBytes));
            }

            bool bMore;
            lock (mFrameLock)
            {
                if (mPendingFrameOrNull == null)
                {
                    mbFrameDispatchPending = false;
                    bMore = false;
                }
                else
                {
                    bMore = true;
                }
            }
            if (bMore)
            {
                MainThread.BeginInvokeOnMainThread(displayPendingFrame);
            }
        }
    }
}
