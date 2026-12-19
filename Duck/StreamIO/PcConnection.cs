using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using StreamIO.Shared;

namespace StreamIO
{
    public class PcConnection
    {
        private readonly object mLock = new object();
        private readonly HashSet<int> mButtons = new HashSet<int>();
        private readonly ControllerPacket mState = new ControllerPacket();
        private CancellationTokenSource? mCancellation;

        public bool IsRunning => mCancellation != null;
        public string Status { get; private set; } = "연결 안 됨";
        public event Action? StatusChanged;

        public async Task ConnectAsync(string address, int port)
        {
            if (IsRunning)
            {
                return;
            }

            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                mCancellation = cancellation;
#if ANDROID
                MainActivity.ButtonChanged += onButtonChanged;
                MainActivity.MotionChanged += onMotionChanged;
#endif
                try
                {
                    setStatus("연결 중");
                    using (TcpClient client = new TcpClient())
                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(10));
                        await client.ConnectAsync(address, port, timeout.Token);
                        client.NoDelay = true;
                        using (NetworkStream stream = client.GetStream())
                        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                        using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
                        using (PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(33)))
                        {
                            writer.AutoFlush = true;
                            do
                            {
                                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                                string json = JsonSerializer.Serialize(getSnapshot());
                                await writer.WriteLineAsync(json.AsMemory(), timeout.Token);
                                string? response = await reader.ReadLineAsync(timeout.Token);
                                if (response != "OK")
                                {
                                    throw new IOException("Host 응답을 받지 못했습니다.");
                                }
                                timeout.CancelAfter(Timeout.InfiniteTimeSpan);
                                if (Status != "연결됨")
                                {
                                    setStatus("연결됨");
                                }
                            }
                            while (await timer.WaitForNextTickAsync(cancellation.Token));
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    Status = "연결 해제됨";
                }
                catch (Exception exception) when (exception is SocketException || exception is IOException || exception is OperationCanceledException)
                {
                    Status = $"연결 실패 또는 시간 초과: {exception.Message}";
                }
                finally
                {
#if ANDROID
                    MainActivity.ButtonChanged -= onButtonChanged;
                    MainActivity.MotionChanged -= onMotionChanged;
#endif
                    lock (mLock)
                    {
                        mButtons.Clear();
                        mState.LeftX = 0;
                        mState.LeftY = 0;
                        mState.RightX = 0;
                        mState.RightY = 0;
                        mState.LeftTrigger = 0;
                        mState.RightTrigger = 0;
                        mState.HatX = 0;
                        mState.HatY = 0;
                    }
                    mCancellation = null;
                    StatusChanged?.Invoke();
                }
            }
        }

        public void Disconnect()
        {
            mCancellation?.Cancel();
        }

        private void setStatus(string status)
        {
            Status = status;
            StatusChanged?.Invoke();
        }

        private ControllerPacket getSnapshot()
        {
            lock (mLock)
            {
                ControllerPacket packet = new ControllerPacket();
                packet.Buttons = mButtons.ToArray();
                packet.LeftX = mState.LeftX;
                packet.LeftY = mState.LeftY;
                packet.RightX = mState.RightX;
                packet.RightY = mState.RightY;
                packet.LeftTrigger = mState.LeftTrigger;
                packet.RightTrigger = mState.RightTrigger;
                packet.HatX = mState.HatX;
                packet.HatY = mState.HatY;
                return packet;
            }
        }

#if ANDROID
        private void onButtonChanged(int keyCode, bool bPressed, string deviceName)
        {
            lock (mLock)
            {
                if (bPressed)
                {
                    mButtons.Add(keyCode);
                }
                else
                {
                    mButtons.Remove(keyCode);
                }
            }
        }

        private void onMotionChanged(float leftX, float leftY, float rightX, float rightY,
            float leftTrigger, float rightTrigger, float hatX, float hatY, string deviceName)
        {
            lock (mLock)
            {
                mState.LeftX = leftX;
                mState.LeftY = leftY;
                mState.RightX = rightX;
                mState.RightY = rightY;
                mState.LeftTrigger = leftTrigger;
                mState.RightTrigger = rightTrigger;
                mState.HatX = hatX;
                mState.HatY = hatY;
            }
        }
#endif
    }
}
