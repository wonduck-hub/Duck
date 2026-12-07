using System.Windows.Forms;

namespace RuleGuard
{
    public partial class MainForm
    {
        private void openLeftCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            openLeftFile();
        }

        private void openRightCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            openRightFile();
        }

        private void openGitCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            openGitFolder();
        }

        private void saveCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            saveFiles();
        }

        private void compareCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            compareFiles();
        }

        private void swapSidesCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            swapSides();
        }

        private void closeFormCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            Close();
        }

        private void addLeftLineCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            addLine(true);
        }

        private void removeLeftLineCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            removeSelectedLine(true);
        }

        private void addRightLineCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            addLine(false);
        }

        private void removeRightLineCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            removeSelectedLine(false);
        }

        private void copySelectionCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            copySelectedRows();
        }

        private void selectAllCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            selectAllRows();
        }

        private void refreshGitCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            refreshGitChangedFiles();
        }

        private void stageGitCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            stageSelectedFile();
        }

        private void commitGitCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            commitStagedChanges();
        }

        private void previousDifferenceCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            navigateDifference(false);
        }

        private void nextDifferenceCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            navigateDifference(true);
        }

        private void analyzeCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            analyzeSelectedFile();
        }

        private void copyPromptCommand_Click(object? senderOrNull, EventArgs eventArgs)
        {
            copyAiPrompt();
        }
    }
}
