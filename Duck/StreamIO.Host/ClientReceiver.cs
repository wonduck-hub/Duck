using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public class ClientReceiver
    {
        /*
         * 이렇게 받은 패킷에 대한 처리를 Action을 사용해 외부로 빼야지 통신 쪽 코드가 훨씬 간결해짐
         */
        public event Action<string>? StatusChangedOrNull;
        public event Action<string>? ReceiveErrorOrNull;
        public event Action<ControllerPacket>? PacketReceivedOrNull;
        public event Action? ClientDisconnectedOrNull;

        public async Task RunAsync(int port, CancellationToken cancellationToken)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            StatusChangedOrNull?.Invoke($"포트 {port}에서 연결 대기 중");
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    break;
                }

                using (client) // 새로운 클라이언트를 기다림 
                {
                    client.NoDelay = true;
                    StatusChangedOrNull?.Invoke($"모바일 연결: {client.Client.RemoteEndPoint}");
                    await receiveAsync(client, cancellationToken);
                    ClientDisconnectedOrNull?.Invoke();
                    StatusChangedOrNull?.Invoke("모바일 연결 종료");
                }
                if (!cancellationToken.IsCancellationRequested)
                {
                    StatusChangedOrNull?.Invoke($"포트 {port}에서 연결 대기 중");
                }
            }
            listener.Stop();
        }

        private async Task receiveAsync(TcpClient client, CancellationToken cancellationToken)
        {
            Debug.Assert(client != null);
            Debug.Assert(PacketReceivedOrNull != null);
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

                        string? lineOrNull = null;
                        try
                        {
                            lineOrNull = await reader.ReadLineAsync(timeout.Token); // \n이 올때까지 계속 읽어들이는 함수
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine(ex);
                            return;
                        }

                        if (lineOrNull == null) // 정상 통신 종료일 때 null을 반환함
                        {
                            return;
                        }

                        // JSON 형식으로 오는 패킷을 받아와 디패키징 하고 그대로 사용
                        ControllerPacket? packet = JsonSerializer.Deserialize<ControllerPacket>(lineOrNull); 
                        if (packet == null || packet.Version != 1 || packet.Buttons == null)
                        {
                            ReceiveErrorOrNull?.Invoke(lineOrNull);
                            continue;
                        }
                        PacketReceivedOrNull?.Invoke(packet);
                        await writer.WriteLineAsync("OK".AsMemory(), timeout.Token);
                    }
                }
            }
        }
    }
}
