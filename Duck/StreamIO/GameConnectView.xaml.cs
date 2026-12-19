using System.Net;

namespace StreamIO
{
    public partial class GameConnectView : ContentPage
    {
        private readonly PcConnection mConnection;

        public GameConnectView()
        {
            InitializeComponent();
            mConnection = ((App)Application.Current!).PcConnection;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            mConnection.StatusChanged += updateStatus;
            updateStatus();
        }

        protected override void OnDisappearing()
        {
            mConnection.StatusChanged -= updateStatus;
            base.OnDisappearing();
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
            if (!IPAddress.TryParse(address, out IPAddress? parsedAddress) ||
                parsedAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            {
                ConnectionStatusLabel.Text = "올바른 IPv4 주소를 입력하세요.";
                return;
            }
            if (!int.TryParse(PortEntry.Text, out port) || port < 1 || port > 65535)
            {
                ConnectionStatusLabel.Text = "포트는 1~65535 사이여야 합니다.";
                return;
            }

            await mConnection.ConnectAsync(address, port);
        }

        private void updateStatus()
        {
            ConnectionStatusLabel.Text = mConnection.Status;
            ConnectButton.Text = mConnection.IsRunning ? "연결 해제" : "연결 시작";
            AddressEntry.IsEnabled = !mConnection.IsRunning;
            PortEntry.IsEnabled = !mConnection.IsRunning;
        }
    }
}
