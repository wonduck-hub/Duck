using System.Diagnostics;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace StreamIO.Host
{
    public class WindowCapture : IDisposable
    {
        private const int FRAME_INTERVAL_MILLISECONDS = 66;
        private const float JPEG_QUALITY = 0.6F;
        private const int MAX_OUTPUT_WIDTH = 1280;
        private const int MAX_OUTPUT_HEIGHT = 720;

        private readonly IDirect3DDevice mDevice;
        private readonly GraphicsCaptureItem mItem;
        private Direct3D11CaptureFramePool? mFramePool;
        private GraphicsCaptureSession? mSession;
        private SizeInt32 mFrameSize;
        private long mLastFrameTicks;
        private long mIntervalTicks;
        private int mFrameBusy;
        private bool mbDisposed;

        public event Action<byte[], int, int>? FrameEncodedOrNull;
        public event Action<string>? ErrorOccurredOrNull;

        public WindowCapture(IntPtr windowHandle)
        {
            if (!GraphicsCaptureSession.IsSupported())
            {
                throw new NotSupportedException("Windows Graphics Capture를 사용할 수 없습니다. Windows 10 1803 이상이 필요합니다.");
            }

            mDevice = CaptureInterop.CreateDevice();
            Direct3D11CaptureFramePool? framePoolOrNull = null;
            GraphicsCaptureSession? sessionOrNull = null;
            try
            {
                mItem = CaptureInterop.CreateItemForWindow(windowHandle);
                mFrameSize = mItem.Size;
                framePoolOrNull = Direct3D11CaptureFramePool.CreateFreeThreaded(
                    mDevice,
                    DirectXPixelFormat.B8G8R8A8UIntNormalized,
                    2,
                    mFrameSize);
                framePoolOrNull.FrameArrived += onFrameArrived;
                sessionOrNull = framePoolOrNull.CreateCaptureSession(mItem);
                mFramePool = framePoolOrNull;
                mSession = sessionOrNull;
                mItem.Closed += onItemClosed;
                mIntervalTicks = Stopwatch.Frequency * FRAME_INTERVAL_MILLISECONDS / 1000;
                mSession.StartCapture();
            }
            catch (Exception exception)
            {
                if (sessionOrNull != null)
                {
                    sessionOrNull.Dispose();
                }
                if (framePoolOrNull != null)
                {
                    framePoolOrNull.FrameArrived -= onFrameArrived;
                    framePoolOrNull.Dispose();
                }
                mDevice.Dispose();
                if (exception is UnauthorizedAccessException)
                {
                    throw new InvalidOperationException("화면 캡처 권한이 없습니다. Windows 개인 정보 보호의 화면 캡처 허용 설정과 관리자 권한을 확인하세요.", exception);
                }
                throw;
            }
        }

        public void Dispose()
        {
            if (mbDisposed)
            {
                return;
            }
            mbDisposed = true;
            mItem.Closed -= onItemClosed;
            if (mSession != null)
            {
                mSession.Dispose();
                mSession = null;
            }
            if (mFramePool != null)
            {
                mFramePool.FrameArrived -= onFrameArrived;
                mFramePool.Dispose();
                mFramePool = null;
            }
            mDevice.Dispose();
        }

        private void onItemClosed(GraphicsCaptureItem sender, object args)
        {
            if (!mbDisposed)
            {
                ErrorOccurredOrNull?.Invoke("선택한 창이 닫혔습니다.");
            }
        }

        private async void onFrameArrived(Direct3D11CaptureFramePool sender, object args)
        {
            if (mbDisposed)
            {
                return;
            }

            Direct3D11CaptureFrame? frameOrNull = null;
            bool bBusyAcquired = false;
            try
            {
                frameOrNull = sender.TryGetNextFrame();
                if (frameOrNull == null)
                {
                    return;
                }
                if (Interlocked.Exchange(ref mFrameBusy, 1) != 0)
                {
                    return;
                }
                bBusyAcquired = true;

                SizeInt32 contentSize = frameOrNull.ContentSize;
                if (contentSize.Width != mFrameSize.Width || contentSize.Height != mFrameSize.Height)
                {
                    mFrameSize = contentSize;
                    sender.Recreate(mDevice, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, contentSize);
                    return;
                }
                if (FrameEncodedOrNull == null)
                {
                    return;
                }

                long now = Stopwatch.GetTimestamp();
                if (mLastFrameTicks != 0 && now - mLastFrameTicks < mIntervalTicks)
                {
                    return;
                }
                mLastFrameTicks = now;

                SizeInt32 outputSize = getOutputSize(contentSize);
                byte[] jpegBytes = await encodeFrameAsync(frameOrNull.Surface, outputSize);
                if (!mbDisposed)
                {
                    FrameEncodedOrNull?.Invoke(jpegBytes, outputSize.Width, outputSize.Height);
                }
            }
            catch (Exception exception)
            {
                if (!mbDisposed)
                {
                    ErrorOccurredOrNull?.Invoke(exception.Message);
                }
            }
            finally
            {
                if (frameOrNull != null)
                {
                    frameOrNull.Dispose();
                }
                if (bBusyAcquired)
                {
                    Interlocked.Exchange(ref mFrameBusy, 0);
                }
            }
        }

        private static async Task<byte[]> encodeFrameAsync(IDirect3DSurface surface, SizeInt32 outputSize)
        {
            SoftwareBitmap softwareBitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(surface, BitmapAlphaMode.Ignore);
            try
            {
                using (InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream())
                {
                    BitmapPropertySet properties = new BitmapPropertySet();
                    BitmapTypedValue quality = new BitmapTypedValue(JPEG_QUALITY, PropertyType.Single);
                    properties.Add("ImageQuality", quality);
                    BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, stream, properties);
                    encoder.SetSoftwareBitmap(softwareBitmap);
                    if (softwareBitmap.PixelWidth != outputSize.Width || softwareBitmap.PixelHeight != outputSize.Height)
                    {
                        encoder.BitmapTransform.ScaledWidth = (uint)outputSize.Width;
                        encoder.BitmapTransform.ScaledHeight = (uint)outputSize.Height;
                    }
                    await encoder.FlushAsync();

                    int payloadSize = (int)stream.Size;
                    using (DataReader reader = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        await reader.LoadAsync((uint)payloadSize);
                        byte[] bytes = new byte[payloadSize];
                        reader.ReadBytes(bytes);
                        return bytes;
                    }
                }
            }
            finally
            {
                softwareBitmap.Dispose();
            }
        }

        private static SizeInt32 getOutputSize(SizeInt32 contentSize)
        {
            if (contentSize.Width <= 0 || contentSize.Height <= 0)
            {
                return contentSize;
            }

            double scale = 1.0;
            if (contentSize.Width > MAX_OUTPUT_WIDTH)
            {
                scale = (double)MAX_OUTPUT_WIDTH / contentSize.Width;
            }
            if (contentSize.Height * scale > MAX_OUTPUT_HEIGHT)
            {
                scale = (double)MAX_OUTPUT_HEIGHT / contentSize.Height;
            }
            if (scale >= 1.0)
            {
                return contentSize;
            }

            SizeInt32 outputSize = new SizeInt32();
            outputSize.Width = Math.Max(1, (int)Math.Round(contentSize.Width * scale));
            outputSize.Height = Math.Max(1, (int)Math.Round(contentSize.Height * scale));
            return outputSize;
        }
    }
}
