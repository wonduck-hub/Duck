using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace StreamIO.Host
{
    internal static class WindowEnumerator
    {
        private const int DWMWA_CLOAKED = 14;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct SRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", EntryPoint = "EnumWindows")]
        private static extern bool enumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
        private static extern bool isWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "IsIconic")]
        private static extern bool isIconic(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW", CharSet = CharSet.Unicode)]
        private static extern int getWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
        private static extern int getWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
        private static extern uint getWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
        private static extern bool getWindowRect(IntPtr hWnd, out SRect lpRect);

        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int dwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        public static List<WindowInfo> GetWindows()
        {
            int currentProcessId = Environment.ProcessId;
            List<WindowInfo> windows = new List<WindowInfo>();
            enumWindows(delegate (IntPtr hWnd, IntPtr lParam)
            {
                if (!isWindowVisible(hWnd) || isIconic(hWnd))
                {
                    return true;
                }
                string title = getWindowTitle(hWnd);
                if (title.Length == 0)
                {
                    return true;
                }
                if (isCloaked(hWnd) || !hasValidSize(hWnd))
                {
                    return true;
                }

                uint processId;
                getWindowThreadProcessId(hWnd, out processId);
                if ((int)processId == currentProcessId)
                {
                    return true;
                }

                string processName = getProcessName((int)processId);
                windows.Add(new WindowInfo(hWnd, title, processName));
                return true;
            }, IntPtr.Zero);

            windows.Sort((left, right) => string.Compare(left.Title, right.Title, StringComparison.CurrentCultureIgnoreCase));
            return windows;
        }

        private static string getWindowTitle(IntPtr hWnd)
        {
            int length = getWindowTextLength(hWnd);
            if (length <= 0)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder(length + 1);
            getWindowText(hWnd, builder, builder.Capacity);
            return builder.ToString();
        }

        private static bool isCloaked(IntPtr hWnd)
        {
            int cloaked;
            int result = dwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int));
            if (result != 0)
            {
                return false;
            }
            return cloaked != 0;
        }

        private static bool hasValidSize(IntPtr hWnd)
        {
            SRect rect;
            if (!getWindowRect(hWnd, out rect))
            {
                return false;
            }
            return rect.Right - rect.Left > 0 && rect.Bottom - rect.Top > 0;
        }

        private static string getProcessName(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return process.ProcessName;
                }
            }
            catch (ArgumentException)
            {
                return "알 수 없음";
            }
            catch (InvalidOperationException)
            {
                return "알 수 없음";
            }
        }
    }
}
