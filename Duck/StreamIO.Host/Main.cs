using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public partial class Main : Form
    {
        private readonly ClientReceiver mReceiver = new ClientReceiver();
        private CancellationTokenSource? mCancellation;
        private VirtualGamepad? mGamepad;

        public Main()
        {
            InitializeComponent();
            mAddressLabel.Text = "로컬 IPv4: " + getLocalAddresses();
            mReceiver.StatusChangedOrNull += onStatusChanged;
            mReceiver.PacketReceivedOrNull += onPacketReceived;
            mReceiver.ClientDisconnectedOrNull += onClientDisconnected;
            mReceiver.ReceiveErrorOrNull += onReceiveError;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (mCancellation != null)
            {
                mCancellation?.Cancel();
            }
            base.OnFormClosing(e);
        }

        private async void OnStartClicked(object? sender, EventArgs e)
        {
            if (mCancellation != null)
            {
                mCancellation.Cancel();
                return;
            }

            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                mCancellation = cancellation;
                mPortInput.Enabled = false;
                mGamepadCheckBox.Enabled = false;
                mStartButton.Text = "Host 중지";
                bool bFailed = false;
                try
                {
                    if (mGamepadCheckBox.Checked)
                    {
                        onStatusChanged("가상 Xbox 패드 생성 중");
                        mGamepad = await Task.Run(() => new VirtualGamepad());
                        if (!cancellation.IsCancellationRequested)
                        {
                            onStatusChanged("가상 Xbox 패드 생성됨");
                        }
                    }

                    if (!cancellation.IsCancellationRequested)
                    {
                        await mReceiver.RunAsync((int)mPortInput.Value, cancellation.Token);
                    }
                }
                catch (Exception exception)
                {
                    bFailed = true;
                    if (!IsDisposed && !Disposing)
                    {
                        onStatusChanged("Host 오류: " + exception.Message);
                        MessageBox.Show(this, exception.Message, "StreamIO Host", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                finally
                {
                    if (mGamepad != null)
                    {
                        mGamepad.Dispose();
                        mGamepad = null;
                    }

                    mCancellation = null;
                    if (!IsDisposed && !Disposing)
                    {
                        mPortInput.Enabled = true;
                        mGamepadCheckBox.Enabled = true;
                        mStartButton.Text = "Host 시작";
                        if (!bFailed)
                        {
                            mStatusLabel.Text = "중지됨";
                        }
                        mInputDisplay.Clear();
                    }
                }
            }
        }

        private void onStatusChanged(string status)
        {
            Debug.Assert(!IsDisposed);
            Debug.Assert(!Disposing);

            if (IsDisposed || Disposing)
            {
                return;
            }
            mStatusLabel.Text = status;
            mLogList.Items.Add($"{DateTime.Now:HH:mm:ss}  {status}");
            if (mLogList.Items.Count > 200)
            {
                mLogList.Items.RemoveAt(0);
            }
            mLogList.TopIndex = mLogList.Items.Count - 1;
            if (status == "모바일 연결 종료")
            {
                mInputDisplay.Clear();
            }
        }

        private void onReceiveError(string packet)
        {
            Debug.Assert(!IsDisposed);
            Debug.Assert(!Disposing);

            if (IsDisposed || Disposing)
            {
                return;
            }
            mLogList.Items.Add($"{DateTime.Now:HH:mm:ss}  잘못된 패킷 수신: {packet}");
            if (mLogList.Items.Count > 200)
            {
                mLogList.Items.RemoveAt(0);
            }
            mLogList.TopIndex = mLogList.Items.Count - 1;
        }

        private void onPacketReceived(ControllerPacket packet)
        {
            Debug.Assert(!IsDisposed);
            Debug.Assert(!Disposing);

            if (mGamepad != null)
            {
                mGamepad.Update(packet);
            }
            if (IsDisposed || Disposing)
            {
                return;
            }
            mInputDisplay.Text =
                $"버튼 키 코드: {string.Join(", ", packet.Buttons)}{Environment.NewLine}" +
                $"왼쪽 스틱: X {packet.LeftX:F2} / Y {packet.LeftY:F2}{Environment.NewLine}" +
                $"오른쪽 스틱: X {packet.RightX:F2} / Y {packet.RightY:F2}{Environment.NewLine}" +
                $"L2 {packet.LeftTrigger:F2} / R2 {packet.RightTrigger:F2}{Environment.NewLine}" +
                $"방향 패드: X {packet.HatX:F2} / Y {packet.HatY:F2}";
        }

        private void onClientDisconnected()
        {
            if (mGamepad != null)
            {
                mGamepad.Reset();
            }
        }

        private static string getLocalAddresses()
        {
            List<string> addresses = new List<string>();
            foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (network.OperationalStatus != OperationalStatus.Up ||
                    network.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }
                foreach (UnicastIPAddressInformation address in network.GetIPProperties().UnicastAddresses)
                {
                    if (address.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        addresses.Add(address.Address.ToString());
                    }
                }
            }
            return addresses.Count == 0 ? "없음" : string.Join(", ", addresses);
        }
    }
}
