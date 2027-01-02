using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public class ScreenServer : IDisposable
    {
        private readonly IntPtr mWindowHandle;
        private readonly int mPort;
        private readonly object mClientLock = new object();
        private readonly object mSendLock = new object();
        private readonly object mLastFrameLock = new object();
        private readonly CancellationTokenSource mCancellation = new CancellationTokenSource();
        private readonly Stopwatch mStopwatch = new Stopwatch();
        private WindowCapture? mCapture;
        private TcpListener? mListener;
        private TcpClient? mClientOrNull;
        private NetworkStream? mClientStreamOrNull;
        private byte[]? mLastFrameOrNull;
        private int mLastWidth;
        private int mLastHeight;
        private uint mSequence;
        private bool mbStarted;
        private bool mbDisposed;

        public event Action<string>? StatusChangedOrNull;

        public ScreenServer(IntPtr windowHandle, int port)
        {
            mWindowHandle = windowHandle;
            mPort = port;
        }

        public void Start()
        {
            if (mbStarted)
            {
                throw new InvalidOperationException("화면 서버가 이미 시작되었습니다.");
            }
            mbStarted = true;

            WindowCapture capture = new WindowCapture(mWindowHandle);
            TcpListener listener = new TcpListener(IPAddress.Any, mPort);
            try
            {
                capture.FrameEncodedOrNull += onFrameEncoded;
                capture.ErrorOccurredOrNull += onCaptureError;
                listener.Start();
            }
            catch
            {
                capture.FrameEncodedOrNull -= onFrameEncoded;
                capture.ErrorOccurredOrNull -= onCaptureError;
                capture.Dispose();
                listener.Stop();
                throw;
            }

            mCapture = capture;
            mListener = listener;
            mStopwatch.Start();
            _ = acceptLoopAsync(listener, mCancellation.Token);
        }

        public void Dispose()
        {
            if (mbDisposed)
            {
                return;
            }
            mbDisposed = true;
            mCancellation.Cancel();
            if (mListener != null)
            {
                mListener.Stop();
                mListener = null;
            }

            TcpClient? clientOrNull;
            lock (mClientLock)
            {
                clientOrNull = mClientOrNull;
                mClientOrNull = null;
                mClientStreamOrNull = null;
            }
            if (clientOrNull != null)
            {
                clientOrNull.Dispose();
            }

            if (mCapture != null)
            {
                mCapture.FrameEncodedOrNull -= onFrameEncoded;
                mCapture.ErrorOccurredOrNull -= onCaptureError;
                mCapture.Dispose();
                mCapture = null;
            }

            mStopwatch.Stop();
            mCancellation.Dispose();
        }

        private async Task acceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient? clientOrNull = null;
                try
                {
                    clientOrNull = await listener.AcceptTcpClientAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (SocketException exception)
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        StatusChangedOrNull?.Invoke("화면 서버 오류: " + exception.Message);
                    }
                    break;
                }

                clientOrNull.NoDelay = true;
                clientOrNull.Client.SendTimeout = 2000;
                setClient(clientOrNull);
                StatusChangedOrNull?.Invoke("화면 클라이언트 연결됨: " + clientOrNull.Client.RemoteEndPoint);
                sendLastFrame();
            }
        }

        private void setClient(TcpClient client)
        {
            TcpClient? previousClientOrNull;
            lock (mClientLock)
            {
                previousClientOrNull = mClientOrNull;
                mClientOrNull = client;
                mClientStreamOrNull = client.GetStream();
            }
            if (previousClientOrNull != null)
            {
                previousClientOrNull.Dispose();
            }
        }

        private void onFrameEncoded(byte[] jpegBytes, int width, int height)
        {
            lock (mLastFrameLock)
            {
                mLastFrameOrNull = jpegBytes;
                mLastWidth = width;
                mLastHeight = height;
            }

            NetworkStream? streamOrNull;
            lock (mClientLock)
            {
                streamOrNull = mClientStreamOrNull;
            }
            if (streamOrNull == null)
            {
                return;
            }
            sendFrame(streamOrNull, jpegBytes, width, height);
        }

        private void sendLastFrame()
        {
            NetworkStream? streamOrNull;
            lock (mClientLock)
            {
                streamOrNull = mClientStreamOrNull;
            }

            byte[]? jpegOrNull;
            int width;
            int height;
            lock (mLastFrameLock)
            {
                jpegOrNull = mLastFrameOrNull;
                width = mLastWidth;
                height = mLastHeight;
            }

            if (streamOrNull == null || jpegOrNull == null)
            {
                return;
            }
            sendFrame(streamOrNull, jpegOrNull, width, height);
        }

        private void sendFrame(NetworkStream stream, byte[] jpegBytes, int width, int height)
        {
            bool bFailed = false;
            lock (mSendLock)
            {
                mSequence++;
                VideoFrameHeader header = new VideoFrameHeader();
                header.Codec = ScreenProtocol.CODEC_JPEG;
                header.Flags = ScreenProtocol.FLAG_KEYFRAME;
                header.Sequence = mSequence;
                header.Width = width;
                header.Height = height;
                header.TimestampMs = mStopwatch.ElapsedMilliseconds;
                header.PayloadLength = jpegBytes.Length;
                byte[] headerBytes = new byte[ScreenProtocol.HEADER_SIZE];
                ScreenProtocol.WriteHeader(headerBytes, header);

                try
                {
                    stream.Write(headerBytes, 0, headerBytes.Length);
                    stream.Write(jpegBytes, 0, jpegBytes.Length);
                }
                catch (Exception exception) when (exception is IOException || exception is ObjectDisposedException || exception is SocketException)
                {
                    bFailed = true;
                }
            }

            if (bFailed)
            {
                removeClient(stream);
                StatusChangedOrNull?.Invoke("화면 클라이언트 연결 종료");
            }
        }

        private void removeClient(NetworkStream stream)
        {
            TcpClient? clientOrNull = null;
            lock (mClientLock)
            {
                if (mClientStreamOrNull == stream)
                {
                    mClientStreamOrNull = null;
                    clientOrNull = mClientOrNull;
                    mClientOrNull = null;
                }
            }
            if (clientOrNull != null)
            {
                clientOrNull.Dispose();
            }
        }

        private void onCaptureError(string message)
        {
            StatusChangedOrNull?.Invoke("화면 캡처 오류: " + message);
        }
    }
}
