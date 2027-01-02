using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;

namespace StreamIO.Host
{
    internal static partial class CaptureInterop
    {
        private static readonly Guid GRAPHICS_CAPTURE_ITEM_IID = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
        private static readonly Guid IDXGI_DEVICE_IID = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");

        private const int D3D_DRIVER_TYPE_HARDWARE = 1;
        private const int D3D_DRIVER_TYPE_WARP = 5;
        private const uint D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x20;
        private const uint D3D11_SDK_VERSION = 7;

        [GeneratedComInterface]
        [Guid("3628e81b-3cac-4c60-b7f4-23ce0e0c3356")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal partial interface IGraphicsCaptureItemInterop
        {
            IntPtr CreateForWindow(IntPtr window, ref Guid iid);
            IntPtr CreateForMonitor(IntPtr monitor, ref Guid iid);
        }

        [DllImport("d3d11.dll", EntryPoint = "D3D11CreateDevice", ExactSpelling = true)]
        private static extern int d3d11CreateDevice(
            IntPtr pAdapter,
            int driverType,
            IntPtr software,
            uint flags,
            IntPtr pFeatureLevels,
            uint featureLevels,
            uint sdkVersion,
            out IntPtr ppDevice,
            out int pFeatureLevel,
            out IntPtr ppImmediateContext);

        [DllImport("d3d11.dll", EntryPoint = "CreateDirect3D11DeviceFromDXGIDevice", ExactSpelling = true)]
        private static extern int createDirect3D11DeviceFromDxgiDevice(IntPtr dxgiDevice, out IntPtr graphicsDevice);

        public static GraphicsCaptureItem CreateItemForWindow(IntPtr windowHandle)
        {
            IGraphicsCaptureItemInterop interop = GraphicsCaptureItem.As<IGraphicsCaptureItemInterop>();
            Guid iid = GRAPHICS_CAPTURE_ITEM_IID;
            IntPtr itemPointer = interop.CreateForWindow(windowHandle, ref iid);
            if (itemPointer == IntPtr.Zero)
            {
                throw new InvalidOperationException("선택한 창의 캡처 항목을 만들지 못했습니다.");
            }
            return GraphicsCaptureItem.FromAbi(itemPointer);
        }

        public static IDirect3DDevice CreateDevice()
        {
            IntPtr device;
            int featureLevel;
            IntPtr immediateContext;
            int result = d3d11CreateDevice(
                IntPtr.Zero,
                D3D_DRIVER_TYPE_HARDWARE,
                IntPtr.Zero,
                D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                IntPtr.Zero,
                0,
                D3D11_SDK_VERSION,
                out device,
                out featureLevel,
                out immediateContext);
            if (result < 0)
            {
                result = d3d11CreateDevice(
                    IntPtr.Zero,
                    D3D_DRIVER_TYPE_WARP,
                    IntPtr.Zero,
                    D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                    IntPtr.Zero,
                    0,
                    D3D11_SDK_VERSION,
                    out device,
                    out featureLevel,
                    out immediateContext);
            }
            if (result < 0)
            {
                Marshal.ThrowExceptionForHR(result);
            }

            try
            {
                Guid iid = IDXGI_DEVICE_IID;
                IntPtr dxgiDevice;
                result = Marshal.QueryInterface(device, in iid, out dxgiDevice);
                if (result < 0)
                {
                    Marshal.ThrowExceptionForHR(result);
                }

                try
                {
                    IntPtr graphicsDevice;
                    result = createDirect3D11DeviceFromDxgiDevice(dxgiDevice, out graphicsDevice);
                    if (result < 0)
                    {
                        Marshal.ThrowExceptionForHR(result);
                    }

                    try
                    {
                        return MarshalInterface<IDirect3DDevice>.FromAbi(graphicsDevice);
                    }
                    finally
                    {
                        Marshal.Release(graphicsDevice);
                    }
                }
                finally
                {
                    Marshal.Release(dxgiDevice);
                }
            }
            finally
            {
                Marshal.Release(immediateContext);
                Marshal.Release(device);
            }
        }
    }
}
