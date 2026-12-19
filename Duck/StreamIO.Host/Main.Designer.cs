#nullable enable
namespace StreamIO.Host
{
    partial class Main
    {
        private System.ComponentModel.IContainer? components = null;
        private NumericUpDown mPortInput = null!;
        private Button mStartButton = null!;
        private CheckBox mGamepadCheckBox = null!;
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
            mAddressLabel = new Label();
            mStatusLabel = new Label();
            mInputDisplay = new TextBox();
            mLogList = new ListBox();

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16);
            layout.ColumnCount = 1;
            layout.RowCount = 6;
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

            mAddressLabel.AutoSize = true;
            layout.Controls.Add(mAddressLabel, 0, 2);
            mStatusLabel.AutoSize = true;
            mStatusLabel.Text = "중지됨";
            layout.Controls.Add(mStatusLabel, 0, 3);

            GroupBox inputGroup = new GroupBox();
            inputGroup.Text = "컨트롤러 입력";
            inputGroup.Dock = DockStyle.Fill;
            mInputDisplay.Multiline = true;
            mInputDisplay.ReadOnly = true;
            mInputDisplay.Dock = DockStyle.Fill;
            inputGroup.Controls.Add(mInputDisplay);
            layout.Controls.Add(inputGroup, 0, 4);

            GroupBox logGroup = new GroupBox();
            logGroup.Text = "연결 기록";
            logGroup.Dock = DockStyle.Fill;
            mLogList.Dock = DockStyle.Fill;
            logGroup.Controls.Add(mLogList);
            layout.Controls.Add(logGroup, 0, 5);

            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 480);
            Text = "StreamIO Host";
            Controls.Add(layout);
        }
    }
}
