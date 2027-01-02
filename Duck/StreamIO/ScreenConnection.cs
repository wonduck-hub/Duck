using System.Net.Sockets;
using StreamIO.Shared;

namespace StreamIO
{
    public class ScreenConnection
    {
        private CancellationTokenSource? mCancellation;

        public bool IsRunning => mCancellation != null;
        public string Status { get; private set; } = "연결 안 됨";
        public event Action? StatusChanged;
        public event Action<byte[]>? FrameReceived;

        public async Task ConnectAsync(string address, int port)
        {
            if (IsRunning)
            {
                return;
            }

            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                mCancellation = cancellation;
                setStatus("연결 중");
                try
                {
                    using (TcpClient client = new TcpClient())
                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation.Token))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(10));
                        await client.ConnectAsync(address, port, timeout.Token).ConfigureAwait(false);
                        client.NoDelay = true;
                        using (NetworkStream stream = client.GetStream())
                        {
                            setStatus("연결됨");
                            await receiveLoopAsync(stream, cancellation.Token).ConfigureAwait(false);
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    Status = "연결 해제됨";
                }
                catch (Exception exception)
                {
                    Status = "연결 실패 또는 오류: " + exception.Message;
                }
                finally
                {
                    mCancellation = null;
                    StatusChanged?.Invoke();
                }
            }
        }

        public void Disconnect()
        {
            mCancellation?.Cancel();
        }

        private async Task receiveLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            byte[] headerBytes = new byte[ScreenProtocol.HEADER_SIZE];
            while (!cancellationToken.IsCancellationRequested)
            {
                await stream.ReadExactlyAsync(headerBytes, cancellationToken).ConfigureAwait(false);
                VideoFrameHeader? headerOrNull = null;
                bool bValidHeader = ScreenProtocol.TryReadHeader(headerBytes, out headerOrNull);
                if (!bValidHeader || headerOrNull == null)
                {
                    throw new IOException("화면 프레임 헤더가 올바르지 않습니다.");
                }

                byte[] payload = new byte[headerOrNull.PayloadLength];
                await stream.ReadExactlyAsync(payload, cancellationToken).ConfigureAwait(false);
                if (headerOrNull.Codec == ScreenProtocol.CODEC_JPEG)
                {
                    FrameReceived?.Invoke(payload);
                }
            }
        }

        private void setStatus(string status)
        {
            Status = status;
            StatusChanged?.Invoke();
        }
    }
}
