namespace StreamIO
{
    public partial class ControllerTestView : ContentPage
    {
        private readonly Dictionary<int, ButtonState> mButtons;

        public IReadOnlyCollection<ButtonState> Buttons => mButtons.Values;

        public ControllerTestView()
        {
            mButtons = new Dictionary<int, ButtonState>();
            addButton(96, "A");
            addButton(97, "B");
            addButton(99, "X");
            addButton(100, "Y");
            addButton(102, "L1");
            addButton(103, "R1");
            addButton(104, "L2");
            addButton(105, "R2");
            addButton(106, "L3");
            addButton(107, "R3");
            addButton(108, "Start");
            addButton(109, "Select");
            addButton(110, "Mode");
            addButton(19, "↑");
            addButton(20, "↓");
            addButton(21, "←");
            addButton(22, "→");

            InitializeComponent();
            BindingContext = this;
        }

#if ANDROID
        protected override void OnAppearing()
        {
            base.OnAppearing();
            MainActivity.ButtonChanged += onButtonChanged;
            MainActivity.MotionChanged += onMotionChanged;
        }

        protected override void OnDisappearing()
        {
            MainActivity.ButtonChanged -= onButtonChanged;
            MainActivity.MotionChanged -= onMotionChanged;
            foreach (ButtonState button in mButtons.Values)
            {
                button.IsPressed = false;
            }
            base.OnDisappearing();
        }

        private void onButtonChanged(int keyCode, bool bPressed, string deviceName)
        {
            ButtonState? button;
            if (mButtons.TryGetValue(keyCode, out button))
            {
                button.IsPressed = bPressed;
            }
            StatusLabel.Text = deviceName;
            EventLabel.Text = $"KeyCode {keyCode} · {(bPressed ? "누름" : "뗌")}";
        }

        private void onMotionChanged(float leftX, float leftY, float rightX, float rightY,
            float leftTrigger, float rightTrigger, float hatX, float hatY, string deviceName)
        {
            StatusLabel.Text = deviceName;
            LeftStickLabel.Text = $"왼쪽 스틱 X {leftX:F2} / Y {leftY:F2}";
            RightStickLabel.Text = $"오른쪽 스틱 X {rightX:F2} / Y {rightY:F2}";
            LeftXBar.Progress = (leftX + 1) / 2;
            LeftYBar.Progress = (leftY + 1) / 2;
            RightXBar.Progress = (rightX + 1) / 2;
            RightYBar.Progress = (rightY + 1) / 2;
            LeftTriggerLabel.Text = $"L2 {leftTrigger:F2}";
            RightTriggerLabel.Text = $"R2 {rightTrigger:F2}";
            LeftTriggerBar.Progress = leftTrigger;
            RightTriggerBar.Progress = rightTrigger;
            HatLabel.Text = $"방향 패드 X {hatX:F2} / Y {hatY:F2}";
            setButtonPressed(21, hatX < -0.5F);
            setButtonPressed(22, hatX > 0.5F);
            setButtonPressed(19, hatY < -0.5F);
            setButtonPressed(20, hatY > 0.5F);
            EventLabel.Text = "축 입력 수신";
        }

        private void setButtonPressed(int keyCode, bool bPressed)
        {
            mButtons[keyCode].IsPressed = bPressed;
        }
#endif

        private void addButton(int keyCode, string name)
        {
            mButtons.Add(keyCode, new ButtonState(name));
        }
    }
}
