using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public class ClientReceiver
    {
        public event Action<string>? StatusChanged;
        public event Action<ControllerPacket>? PacketReceived;
        public event Action? ClientDisconnected;

        public async Task RunAsync(int port, CancellationToken cancellationToken)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, port);
            try
            {
                listener.Start();
                StatusChanged?.Invoke($"포트 {port}에서 연결 대기 중");
                while (!cancellationToken.IsCancellationRequested)
                {
                    using (TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken))
                    {
                        client.NoDelay = true;
                        StatusChanged?.Invoke($"모바일 연결: {client.Client.RemoteEndPoint}");
                        try
                        {
                            await receiveAsync(client, cancellationToken);
                        }
                        catch (Exception exception) when (exception is IOException ||
                            exception is SocketException || exception is JsonException ||
                            exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
                        {
                            StatusChanged?.Invoke($"수신 종료: {exception.Message}");
                        }
                        finally
                        {
                            ClientDisconnected?.Invoke();
                            StatusChanged?.Invoke("모바일 연결 종료");
                        }
                    }
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        StatusChanged?.Invoke($"포트 {port}에서 연결 대기 중");
                    }
                }
            }
            finally
            {
                listener.Stop();
            }
        }

        private async Task receiveAsync(TcpClient client, CancellationToken cancellationToken)
        {
            using (NetworkStream stream = client.GetStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true))
            using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
            {
                writer.AutoFlush = true;
                while (!cancellationToken.IsCancellationRequested)
                {
                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        timeout.CancelAfter(TimeSpan.FromSeconds(10));
                        string? line = await reader.ReadLineAsync(timeout.Token);
                        if (line == null)
                        {
                            return;
                        }
                        ControllerPacket? packet = JsonSerializer.Deserialize<ControllerPacket>(line);
                        if (packet == null || packet.Version != 1 || packet.Buttons == null)
                        {
                            throw new IOException("지원하지 않는 입력 데이터입니다.");
                        }
                        PacketReceived?.Invoke(packet);
                        await writer.WriteLineAsync("OK".AsMemory(), timeout.Token);
                    }
                }
            }
        }
    }
}
