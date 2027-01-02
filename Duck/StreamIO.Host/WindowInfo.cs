namespace StreamIO.Host
{
    public class WindowInfo
    {
        private readonly IntPtr mHandle;
        private readonly string mTitle;
        private readonly string mProcessName;

        public IntPtr Handle => mHandle;
        public string Title => mTitle;
        public string ProcessName => mProcessName;

        public WindowInfo(IntPtr handle, string title, string processName)
        {
            mHandle = handle;
            mTitle = title;
            mProcessName = processName;
        }

        public override string ToString()
        {
            return mTitle + " (" + mProcessName + ")";
        }
    }
}
