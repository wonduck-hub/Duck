using Microsoft.Extensions.DependencyInjection;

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
            return new Window(new AppShell());
        }
    }
}
