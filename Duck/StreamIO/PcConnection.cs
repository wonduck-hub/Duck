using System.Diagnostics;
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
            Debug.Assert(address != string.Empty || address != null);

            if (IsRunning)
            {
                return;
            }

            // 통신 구조:
            // - 입력 이벤트는 UI 스레드에서 빈번하게 발생하므로 핸들러에서는 공유 상태만 갱신한다.
            // - 소켓 송수신은 이 메서드의 단일 루프가 독점해 동시 쓰기와 요청/응답 순서 꼬임을 막는다.
            // - 17ms(약 60Hz)마다 최신 상태를 보내고 호스트의 "OK"를 기다린다.
            // - 입력이 없어도 계속 보내므로 호스트의 10초 읽기 타임아웃을 피하는 keepalive 역할을 겸하고,
            //   5초 응답 타임아웃과 "OK" 검사로 연결 상태를 확인한다.
            // - 이벤트 기반 송신은 속도 제한/송신 큐/하트비트를 별도로 구현해야 해서 단일 루프로 단순화했다.
            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                mCancellation = cancellation;
#if ANDROID
                // 핸들러는 네트워크를 직접 건드리지 않고 상태만 갱신한다.
                // 실제 전송은 아래 30Hz 송신 루프가 담당한다.
                MainActivity.ButtonChanged += onButtonChanged;
                MainActivity.MotionChanged += onMotionChanged;
#endif
                try
                {
                    setStatus("연결 중");
                    using (TcpClient client = new TcpClient())
                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token)) // CancellationToken을 발생시키는 개체
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(10)); // 시간 내에 CancelAfter을 다시 호출하면 됨, 보통 반복문에서 using과 함께 사용될 듯
                        await client.ConnectAsync(address, port, timeout.Token);
                        client.NoDelay = true;
                        using (NetworkStream stream = client.GetStream())
                        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
                        using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
                        using (PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(17)))
                        {
                            writer.AutoFlush = true;
                            // 17ms(약 60Hz) 주기로 최신 입력 스냅샷을 한 번씩 전송한다.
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
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) // CancellationTokenSource용 예외처리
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
