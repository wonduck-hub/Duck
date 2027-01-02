#nullable enable
namespace StreamIO.Host
{
    partial class Main
    {
        private System.ComponentModel.IContainer? components = null;
        private NumericUpDown mPortInput = null!;
        private Button mStartButton = null!;
        private CheckBox mGamepadCheckBox = null!;
        private ComboBox mWindowComboBox = null!;
        private Button mRefreshWindowsButton = null!;
        private NumericUpDown mVideoPortInput = null!;
        private CheckBox mScreenCheckBox = null!;
        private Label mAddressLabel = null!;
        private Label mStatusLabel = null!;
        private TextBox mInputDisplay = null!;
        private ListBox mLogList = null!;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            mPortInput = new NumericUpDown();
            mStartButton = new Button();
            mGamepadCheckBox = new CheckBox();
            mWindowComboBox = new ComboBox();
            mRefreshWindowsButton = new Button();
            mVideoPortInput = new NumericUpDown();
            mScreenCheckBox = new CheckBox();
            mAddressLabel = new Label();
            mStatusLabel = new Label();
            mInputDisplay = new TextBox();
            mLogList = new ListBox();

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16);
            layout.ColumnCount = 1;
            layout.RowCount = 7;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

            Label title = new Label();
            title.Text = "StreamIO Host";
            title.Font = new Font(Font.FontFamily, 20F, FontStyle.Bold);
            title.AutoSize = true;
            layout.Controls.Add(title, 0, 0);

            FlowLayoutPanel controls = new FlowLayoutPanel();
            controls.AutoSize = true;
            Label portLabel = new Label();
            portLabel.Text = "포트";
            portLabel.AutoSize = true;
            portLabel.Margin = new Padding(3, 8, 3, 3);
            mPortInput.Minimum = 1;
            mPortInput.Maximum = 65535;
            mPortInput.Value = 5000;
            mStartButton.Text = "Host 시작";
            mStartButton.AutoSize = true;
            mStartButton.Click += OnStartClicked;
            mGamepadCheckBox.Text = "가상 Xbox 패드 사용";
            mGamepadCheckBox.Checked = true;
            mGamepadCheckBox.AutoSize = true;
            controls.Controls.Add(portLabel);
            controls.Controls.Add(mPortInput);
            controls.Controls.Add(mStartButton);
            controls.Controls.Add(mGamepadCheckBox);
            layout.Controls.Add(controls, 0, 1);

            FlowLayoutPanel screenControls = new FlowLayoutPanel();
            screenControls.AutoSize = true;
            Label windowLabel = new Label();
            windowLabel.Text = "전송 창";
            windowLabel.AutoSize = true;
            windowLabel.Margin = new Padding(3, 8, 3, 3);
            mWindowComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            mWindowComboBox.Width = 320;
            mRefreshWindowsButton.Text = "새로고침";
            mRefreshWindowsButton.AutoSize = true;
            mRefreshWindowsButton.Click += OnRefreshWindowsClicked;
            Label videoPortLabel = new Label();
            videoPortLabel.Text = "화면 포트";
            videoPortLabel.AutoSize = true;
            videoPortLabel.Margin = new Padding(3, 8, 3, 3);
            mVideoPortInput.Minimum = 1;
            mVideoPortInput.Maximum = 65535;
            mVideoPortInput.Value = 5001;
            mScreenCheckBox.Text = "화면 전송 사용";
            mScreenCheckBox.AutoSize = true;
            mScreenCheckBox.Checked = false;
            screenControls.Controls.Add(windowLabel);
            screenControls.Controls.Add(mWindowComboBox);
            screenControls.Controls.Add(mRefreshWindowsButton);
            screenControls.Controls.Add(videoPortLabel);
            screenControls.Controls.Add(mVideoPortInput);
            screenControls.Controls.Add(mScreenCheckBox);
            layout.Controls.Add(screenControls, 0, 2);

            mAddressLabel.AutoSize = true;
            layout.Controls.Add(mAddressLabel, 0, 3);
            mStatusLabel.AutoSize = true;
            mStatusLabel.Text = "중지됨";
            layout.Controls.Add(mStatusLabel, 0, 4);

            GroupBox inputGroup = new GroupBox();
            inputGroup.Text = "컨트롤러 입력";
            inputGroup.Dock = DockStyle.Fill;
            mInputDisplay.Multiline = true;
            mInputDisplay.ReadOnly = true;
            mInputDisplay.Dock = DockStyle.Fill;
            inputGroup.Controls.Add(mInputDisplay);
            layout.Controls.Add(inputGroup, 0, 5);

            GroupBox logGroup = new GroupBox();
            logGroup.Text = "연결 기록";
            logGroup.Dock = DockStyle.Fill;
            mLogList.Dock = DockStyle.Fill;
            logGroup.Controls.Add(mLogList);
            layout.Controls.Add(logGroup, 0, 6);

            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 480);
            Text = "StreamIO Host";
            Controls.Add(layout);
        }
    }
}
