using System.Windows.Forms;

namespace RuleGuard
{
    internal sealed partial class CommitMessageDialog : Form
    {
        public string CommitMessage
        {
            get
            {
                return mCommitMessageTextBox.Text.Trim();
            }
        }

        public CommitMessageDialog()
        {
            InitializeComponent();
        }

        private void CommitMessageDialog_Shown(object? senderOrNull, EventArgs eventArgs)
        {
            mCommitMessageTextBox.Focus();
        }
    }
}
