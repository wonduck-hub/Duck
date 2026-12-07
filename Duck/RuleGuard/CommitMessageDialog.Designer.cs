#nullable enable

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace RuleGuard
{
    internal sealed partial class CommitMessageDialog
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            mContentLayoutPanel = new TableLayoutPanel();
            mButtonPanel = new FlowLayoutPanel();
            mPromptLabel = new Label();
            mCommitMessageTextBox = new TextBox();
            mCommitButton = new Button();
            mCancelButton = new Button();
            SuspendLayout();
            mContentLayoutPanel.SuspendLayout();
            mButtonPanel.SuspendLayout();
            ClientSize = new Size(520, 190);
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "CommitMessageDialog";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Git 커밋";

            mContentLayoutPanel.ColumnCount = 1;
            mContentLayoutPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            mContentLayoutPanel.Controls.Add(mPromptLabel, 0, 0);
            mContentLayoutPanel.Controls.Add(mCommitMessageTextBox, 0, 1);
            mContentLayoutPanel.Dock = DockStyle.Fill;
            mContentLayoutPanel.Name = "mContentLayoutPanel";
            mContentLayoutPanel.Padding = new Padding(12);
            mContentLayoutPanel.RowCount = 2;
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            mContentLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            mPromptLabel.Dock = DockStyle.Fill;
            mPromptLabel.Name = "mPromptLabel";
            mPromptLabel.Padding = new Padding(2, 0, 0, 0);
            mPromptLabel.Text = "커밋 메시지";
            mPromptLabel.TextAlign = ContentAlignment.MiddleLeft;

            mCommitMessageTextBox.AcceptsReturn = true;
            mCommitMessageTextBox.Dock = DockStyle.Fill;
            mCommitMessageTextBox.Margin = new Padding(0, 0, 0, 8);
            mCommitMessageTextBox.Multiline = true;
            mCommitMessageTextBox.Name = "mCommitMessageTextBox";
            mCommitMessageTextBox.ScrollBars = ScrollBars.Vertical;

            mButtonPanel.Dock = DockStyle.Bottom;
            mButtonPanel.FlowDirection = FlowDirection.RightToLeft;
            mButtonPanel.Height = 42;
            mButtonPanel.Name = "mButtonPanel";
            mButtonPanel.Padding = new Padding(8, 5, 8, 5);
            mButtonPanel.WrapContents = false;

            mCommitButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            mCommitButton.DialogResult = DialogResult.OK;
            mCommitButton.Name = "mCommitButton";
            mCommitButton.Size = new Size(92, 30);
            mCommitButton.Text = "커밋";
            mCommitButton.UseVisualStyleBackColor = true;

            mCancelButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            mCancelButton.DialogResult = DialogResult.Cancel;
            mCancelButton.Name = "mCancelButton";
            mCancelButton.Size = new Size(92, 30);
            mCancelButton.Text = "취소";
            mCancelButton.UseVisualStyleBackColor = true;

            mButtonPanel.Controls.Add(mCancelButton);
            mButtonPanel.Controls.Add(mCommitButton);
            AcceptButton = mCommitButton;
            CancelButton = mCancelButton;
            Controls.Add(mContentLayoutPanel);
            Controls.Add(mButtonPanel);
            Shown += CommitMessageDialog_Shown;
            mButtonPanel.ResumeLayout(false);
            mContentLayoutPanel.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        private IContainer? components;
        private TableLayoutPanel mContentLayoutPanel = null!;
        private FlowLayoutPanel mButtonPanel = null!;
        private Label mPromptLabel = null!;
        private TextBox mCommitMessageTextBox = null!;
        private Button mCommitButton = null!;
        private Button mCancelButton = null!;
    }
}
