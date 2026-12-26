namespace StreamIO
{
    public partial class App : Application
    {
        public PcConnection PcConnection { get; } = new PcConnection();

        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            Window window = new Window(new AppShell());
            window.Created += onWindowKeepScreenOn;
            window.Activated += onWindowKeepScreenOn;
            window.Stopped += onWindowAllowScreenOff;
            return window;
        }

        private void onWindowKeepScreenOn(object? sender, EventArgs e)
        {
            DeviceDisplay.Current.KeepScreenOn = true;
        }

        private void onWindowAllowScreenOff(object? sender, EventArgs e)
        {
            DeviceDisplay.Current.KeepScreenOn = false;
        }
    }
}
