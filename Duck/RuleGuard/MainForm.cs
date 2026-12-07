using System.ComponentModel;
using ScintillaNET;
using RuleGuard.Service;

namespace RuleGuard
{
    public partial class MainForm : Form
    {
        private readonly RuleAnalyzer mRuleAnalyzer = new RuleAnalyzer();
        private readonly List<CompareLine> mCompareLines = new List<CompareLine>();
        private readonly System.Windows.Forms.Timer mFileReloadTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer mGitRefreshTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer mDiffRefreshTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer mAnalysisDelayTimer = new System.Windows.Forms.Timer();
        private string? mLeftFilePathOrNull;
        private string? mRightFilePathOrNull;
        private string? mSelectedGitRelativePathOrNull;
        private GitRepository? mGitRepositoryOrNull;
        private TextFileSnapshot? mLeftSnapshotOrNull;
        private TextFileSnapshot? mRightSnapshotOrNull;
        private TextFileSnapshot? mLeftDiskSnapshotOrNull;
        private TextFileSnapshot? mRightDiskSnapshotOrNull;
        private FileSystemWatcher? mLeftFileWatcherOrNull;
        private FileSystemWatcher? mRightFileWatcherOrNull;
        private FileSystemWatcher? mGitWatcherOrNull;
        private CancellationTokenSource? mAnalysisCancellationOrNull;
        private bool mbIsGitMode;
        private bool mbIsLoading;
        private bool mbLeftHasUnsavedChanges;
        private bool mbRightHasUnsavedChanges;
        private bool mbLeftHasExternalConflict;
        private bool mbRightHasExternalConflict;
        private bool mbIsRefreshingTree;
        private bool mbHasComparison;
        private bool mbIsSynchronizingScroll;

        public MainForm()
        {
            InitializeComponent();
            configureEditors();

            mFileReloadTimer.Interval = 300;
            mFileReloadTimer.Tick += FileReloadTimer_Tick;
            mGitRefreshTimer.Interval = 450;
            mGitRefreshTimer.Tick += GitRefreshTimer_Tick;
            mDiffRefreshTimer.Interval = 180;
            mDiffRefreshTimer.Tick += DiffRefreshTimer_Tick;
            mAnalysisDelayTimer.Interval = 450;
            mAnalysisDelayTimer.Tick += AnalysisDelayTimer_Tick;
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                updateEditButtons();
                updateGitButtons();
            }
        }

        private void MainForm_KeyDown(object? senderOrNull, KeyEventArgs eventArgs)
        {
            if (eventArgs.Control && eventArgs.KeyCode == Keys.S)
            {
                saveFiles();
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
            else if (eventArgs.KeyCode == Keys.F5)
            {
                compareFiles();
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
            else if (eventArgs.KeyCode == Keys.F7)
            {
                navigateDifference(!eventArgs.Shift);
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
            else if (eventArgs.Control && eventArgs.KeyCode == Keys.O)
            {
                openLeftFile();
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
            else if (eventArgs.Control && eventArgs.KeyCode == Keys.C)
            {
                if (!mFileFilterTextBox.Focused && !mLeftEditor.Focused && !mRightEditor.Focused)
                {
                    copySelectedRows();
                    eventArgs.Handled = true;
                    eventArgs.SuppressKeyPress = true;
                }
            }
            else if (eventArgs.Control && eventArgs.KeyCode == Keys.A)
            {
                if (!mFileFilterTextBox.Focused && !mLeftEditor.Focused && !mRightEditor.Focused)
                {
                    selectAllRows();
                    eventArgs.Handled = true;
                    eventArgs.SuppressKeyPress = true;
                }
            }
        }

        private void openLeftFile()
        {
            openFile(true);
        }

        private void openRightFile()
        {
            openFile(false);
        }

        private void openFile(bool bLeftSide)
        {
            if (!askToDiscardUnsavedChanges())
            {
                return;
            }

            using (OpenFileDialog fileDialog = new OpenFileDialog())
            {
                fileDialog.Title = bLeftSide ? "기준 파일 열기" : "작업 파일 열기";
                fileDialog.Filter = "모든 파일 (*.*)|*.*|C# 파일 (*.cs)|*.cs|텍스트 파일 (*.txt)|*.txt";
                fileDialog.FilterIndex = 1;
                if (fileDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    bool bWasGitMode = mbIsGitMode;
                    TextFileSnapshot snapshot = TextFileSnapshot.Read(fileDialog.FileName);
                    cancelAnalysis();
                    closeGitRepository();
                    if (bWasGitMode)
                    {
                        mChangedFilesTree.Nodes.Clear();
                        mChangedFileCountLabel.Text = "Git 폴더를 열지 않았습니다.";
                        mGitRootLabel.Text = "변경 파일";
                    }

                    mbIsGitMode = false;
                    mSelectedGitRelativePathOrNull = null;
                    if (bLeftSide)
                    {
                        mLeftFilePathOrNull = fileDialog.FileName;
                        mLeftSnapshotOrNull = snapshot;
                        mLeftDiskSnapshotOrNull = snapshot;
                        mbLeftHasUnsavedChanges = false;
                        mbLeftHasExternalConflict = false;
                    }
                    else
                    {
                        mRightFilePathOrNull = fileDialog.FileName;
                        mRightSnapshotOrNull = snapshot;
                        mRightDiskSnapshotOrNull = snapshot;
                        mbRightHasUnsavedChanges = false;
                        mbRightHasExternalConflict = false;
                    }

                    configureManualFileWatchers();
                    setSideSnapshot(bLeftSide, snapshot);
                    updatePathLabels();
                    updateGitButtons();
                    updateEditButtons();
                    mStatusLabel.Text = string.Format("파일을 열었습니다: {0}", fileDialog.FileName);
                    analyzeSelectedFile();
                }
                catch (Exception exception)
                {
                    showError("파일 열기 실패", exception);
                }
            }
        }

        private void openGitFolder()
        {
            if (!askToDiscardUnsavedChanges())
            {
                return;
            }

            using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
            {
                folderDialog.Description = "Git 저장소 폴더를 선택하세요.";
                folderDialog.UseDescriptionForTitle = true;
                if (folderDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    cancelAnalysis();
                    closeGitRepository();
                    mGitRepositoryOrNull = new GitRepository(folderDialog.SelectedPath);
                    mbIsGitMode = true;
                    mLeftFilePathOrNull = null;
                    mRightFilePathOrNull = null;
                    mSelectedGitRelativePathOrNull = null;
                    mLeftSnapshotOrNull = null;
                    mRightSnapshotOrNull = null;
                    mLeftDiskSnapshotOrNull = null;
                    mRightDiskSnapshotOrNull = null;
                    mbLeftHasUnsavedChanges = false;
                    mbRightHasUnsavedChanges = false;
                    mbLeftHasExternalConflict = false;
                    mbRightHasExternalConflict = false;
                    configureGitWatcher();
                    mGitRootLabel.Text = mGitRepositoryOrNull.RootPath;
                    mFileFilterTextBox.Clear();
                    mCompareLines.Clear();
                    mbHasComparison = false;
                    setComparisonLines(Array.Empty<string>(), Array.Empty<string>());
                    mIssuesGrid.DataSource = null;
                    mIssueSummaryLabel.Text = "RULEGUARD  ·  변경된 C# 파일을 선택하면 분석합니다.";
                    updatePathLabels();
                    refreshGitChangedFiles();
                    updateGitButtons();
                    updateEditButtons();
                    mStatusLabel.Text = string.Format("Git 저장소를 열었습니다: {0}", mGitRepositoryOrNull.RootPath);
                }
                catch (Exception exception)
                {
                    closeGitRepository();
                    showError("Git 폴더 열기 실패", exception);
                }
            }
        }

        private void compareFiles()
        {
            mDiffRefreshTimer.Stop();
            refreshDiffModelFromEditors();
            mStatusLabel.Text = string.Format("비교 완료: {0}개 변경 행", mCompareLines.Count(line => line.Change != ELineChange.Same));
        }

        private void refreshComparisonFromCurrentState()
        {
            refreshDiffModelFromEditors();
        }

        private void refreshDiffModelFromEditors()
        {
            IReadOnlyList<string> leftLines = getCurrentLines(true);
            IReadOnlyList<string> rightLines = getCurrentLines(false);
            List<CompareLine> compareLines = DifferenceEngine.Compare(leftLines, rightLines);
            mCompareLines.Clear();
            mCompareLines.AddRange(compareLines);
            mbHasComparison = true;
            applyDiffMarkers(mLeftEditor, true);
            applyDiffMarkers(mRightEditor, false);
            updatePathLabels();
            updateDiffSummary();
            updateEditButtons();
        }

        private IReadOnlyList<string> getCurrentLines(bool bLeftSide)
        {
            if (mbHasComparison)
            {
                return splitEditorLines(bLeftSide ? mLeftEditor.Text : mRightEditor.Text);
            }

            TextFileSnapshot? snapshotOrNull = bLeftSide ? mLeftSnapshotOrNull : mRightSnapshotOrNull;
            if (snapshotOrNull == null)
            {
                return Array.Empty<string>();
            }

            return snapshotOrNull.Lines;
        }

        private void swapSides()
        {
            if (mbIsGitMode)
            {
                MessageBox.Show(this, "Git 비교에서는 HEAD가 왼쪽, 작업 파일이 오른쪽으로 고정됩니다.", "좌우 바꾸기", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            IReadOnlyList<string> leftLines = getCurrentLines(true).ToList();
            IReadOnlyList<string> rightLines = getCurrentLines(false).ToList();
            string? leftPathOrNull = mLeftFilePathOrNull;
            mLeftFilePathOrNull = mRightFilePathOrNull;
            mRightFilePathOrNull = leftPathOrNull;
            TextFileSnapshot? leftSnapshotOrNull = mLeftSnapshotOrNull;
            mLeftSnapshotOrNull = mRightSnapshotOrNull;
            mRightSnapshotOrNull = leftSnapshotOrNull;
            TextFileSnapshot? leftDiskSnapshotOrNull = mLeftDiskSnapshotOrNull;
            mLeftDiskSnapshotOrNull = mRightDiskSnapshotOrNull;
            mRightDiskSnapshotOrNull = leftDiskSnapshotOrNull;
            bool bLeftHasUnsavedChanges = mbLeftHasUnsavedChanges;
            mbLeftHasUnsavedChanges = mbRightHasUnsavedChanges;
            mbRightHasUnsavedChanges = bLeftHasUnsavedChanges;
            bool bLeftHasExternalConflict = mbLeftHasExternalConflict;
            mbLeftHasExternalConflict = mbRightHasExternalConflict;
            mbRightHasExternalConflict = bLeftHasExternalConflict;
            configureManualFileWatchers();
            setComparisonLines(rightLines, leftLines);
            mStatusLabel.Text = "비교 방향을 바꿨습니다.";
        }

        private void saveFiles()
        {
            try
            {
                IReadOnlyList<string> leftLines = getCurrentLines(true);
                IReadOnlyList<string> rightLines = getCurrentLines(false);
                if (mbIsGitMode)
                {
                    if (!saveSide(false, rightLines))
                    {
                        return;
                    }
                }
                else if (mLeftFilePathOrNull != null && mRightFilePathOrNull != null
                    && string.Equals(Path.GetFullPath(mLeftFilePathOrNull), Path.GetFullPath(mRightFilePathOrNull), StringComparison.OrdinalIgnoreCase))
                {
                    bool bSaveLeftSide = mbLeftHasUnsavedChanges && !mbRightHasUnsavedChanges;
                    if (mbLeftHasUnsavedChanges && mbRightHasUnsavedChanges
                        && !string.Equals(string.Join("\n", leftLines), string.Join("\n", rightLines), StringComparison.Ordinal))
                    {
                        DialogResult saveRightResult = MessageBox.Show(this,
                            "양쪽에 같은 파일이 열려 있고 양쪽 모두 수정되었습니다. 오른쪽 내용을 실제 파일에 저장할까요?",
                            "같은 파일 저장", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (saveRightResult != DialogResult.Yes)
                        {
                            return;
                        }
                    }

                    IReadOnlyList<string> selectedLines = bSaveLeftSide ? leftLines : rightLines;
                    if (!saveSide(bSaveLeftSide, selectedLines))
                    {
                        return;
                    }

                    if (bSaveLeftSide)
                    {
                        mRightSnapshotOrNull = mLeftSnapshotOrNull;
                        mRightDiskSnapshotOrNull = mLeftDiskSnapshotOrNull;
                        mbRightHasUnsavedChanges = false;
                        mbRightHasExternalConflict = false;
                    }
                    else
                    {
                        mLeftSnapshotOrNull = mRightSnapshotOrNull;
                        mLeftDiskSnapshotOrNull = mRightDiskSnapshotOrNull;
                        mbLeftHasUnsavedChanges = false;
                        mbLeftHasExternalConflict = false;
                    }

                    setComparisonLines(selectedLines, selectedLines);
                }
                else
                {
                    if (!saveSide(true, leftLines) || !saveSide(false, rightLines))
                    {
                        return;
                    }
                }

                refreshComparisonFromCurrentState();
                updateGitButtons();
                mStatusLabel.Text = "변경 사항을 실제 파일에 저장했습니다.";
            }
            catch (Exception exception)
            {
                showError("파일 저장 실패", exception);
            }
        }

        private bool saveSide(bool bLeftSide, IReadOnlyList<string> lines)
        {
            string? filePathOrNull = bLeftSide ? mLeftFilePathOrNull : mRightFilePathOrNull;
            if (filePathOrNull == null)
            {
                if (bLeftSide || !mbIsGitMode)
                {
                    return true;
                }

                return false;
            }

            bool bHasUnsavedChanges = bLeftSide ? mbLeftHasUnsavedChanges : mbRightHasUnsavedChanges;
            bool bHasExternalConflict = bLeftSide ? mbLeftHasExternalConflict : mbRightHasExternalConflict;
            if (!bHasUnsavedChanges && !bHasExternalConflict)
            {
                return true;
            }

            TextFileSnapshot? lastDiskSnapshotOrNull = bLeftSide ? mLeftDiskSnapshotOrNull : mRightDiskSnapshotOrNull;
            TextFileSnapshot currentDiskSnapshot = File.Exists(filePathOrNull) ? TextFileSnapshot.Read(filePathOrNull) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
            if (bHasExternalConflict || (lastDiskSnapshotOrNull != null && !lastDiskSnapshotOrNull.HasSameContent(currentDiskSnapshot)))
            {
                DialogResult overwriteResult = MessageBox.Show(this,
                    string.Format("저장한 뒤 파일이 외부에서 변경되었습니다. 현재 파일을 덮어쓸까요?\n\n{0}", filePathOrNull),
                    "외부 변경 확인", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (overwriteResult != DialogResult.Yes)
                {
                    return false;
                }
            }

            TextFileSnapshot? writeSnapshotOrNull = bLeftSide ? mLeftSnapshotOrNull : mRightSnapshotOrNull;
            if (lastDiskSnapshotOrNull != null && (bHasExternalConflict || !lastDiskSnapshotOrNull.HasSameContent(currentDiskSnapshot)))
            {
                writeSnapshotOrNull = currentDiskSnapshot;
            }

            if (writeSnapshotOrNull == null)
            {
                writeSnapshotOrNull = TextFileSnapshot.FromBytes(Array.Empty<byte>());
            }

            Scintilla editor = bLeftSide ? mLeftEditor : mRightEditor;
            bool bHasTrailingNewLine = editor.Text.EndsWith(getEditorNewLine(editor.EolMode), StringComparison.Ordinal);
            writeSnapshotOrNull.Write(filePathOrNull, lines, bHasTrailingNewLine);
            TextFileSnapshot savedSnapshot = TextFileSnapshot.Read(filePathOrNull);
            if (bLeftSide)
            {
                mLeftSnapshotOrNull = savedSnapshot;
                mLeftDiskSnapshotOrNull = savedSnapshot;
                mbLeftHasUnsavedChanges = false;
                mbLeftHasExternalConflict = false;
            }
            else
            {
                mRightSnapshotOrNull = savedSnapshot;
                mRightDiskSnapshotOrNull = savedSnapshot;
                mbRightHasUnsavedChanges = false;
                mbRightHasExternalConflict = false;
            }

            return true;
        }

        private void addLine(bool bLeftSide)
        {
            if (mbIsGitMode && bLeftSide)
            {
                return;
            }

            if (mbIsGitMode && mRightFilePathOrNull == null)
            {
                return;
            }

            if ((!mbIsGitMode && bLeftSide && mLeftFilePathOrNull == null)
                || (!mbIsGitMode && !bLeftSide && mRightFilePathOrNull == null))
            {
                return;
            }

            Scintilla editor = bLeftSide ? mLeftEditor : mRightEditor;
            int currentLine = Math.Max(0, Math.Min(editor.CurrentLine, editor.Lines.Count - 1));
            int insertPosition = editor.Lines[currentLine].EndPosition;
            string newLine = getEditorNewLine(editor.EolMode);
            string lineText = editor.Lines[currentLine].Text;
            bool bLineAlreadyEndsWithNewLine = lineText.EndsWith(newLine, StringComparison.Ordinal);
            string insertionText = editor.TextLength == 0
                ? newLine
                : bLineAlreadyEndsWithNewLine ? newLine : newLine + newLine;
            editor.BeginUndoAction();
            editor.InsertText(insertPosition, insertionText);
            editor.EndUndoAction();
            editor.GotoPosition(insertPosition + (bLineAlreadyEndsWithNewLine ? 0 : newLine.Length));
            editor.ScrollCaret();
            markSideDirty(bLeftSide);
            refreshDiffAfterEdit();
        }

        private void removeSelectedLine(bool bLeftSide)
        {
            if (mbIsGitMode && bLeftSide)
            {
                return;
            }

            Scintilla editor = bLeftSide ? mLeftEditor : mRightEditor;
            if (editor.Lines.Count == 0 || editor.TextLength == 0)
            {
                return;
            }

            int currentLine = editor.CurrentLine;
            int deleteStart = editor.Lines[currentLine].Position;
            int deleteLength = editor.Lines[currentLine].Length;
            if (currentLine == editor.Lines.Count - 1 && currentLine > 0)
            {
                string newLine = getEditorNewLine(editor.EolMode);
                deleteStart -= newLine.Length;
                deleteLength = editor.TextLength - deleteStart;
            }

            if (deleteLength <= 0)
            {
                return;
            }

            editor.BeginUndoAction();
            editor.DeleteRange(deleteStart, deleteLength);
            editor.EndUndoAction();
            editor.GotoPosition(Math.Min(deleteStart, editor.TextLength));
            editor.ScrollCaret();
            markSideDirty(bLeftSide);
            refreshDiffAfterEdit();
        }

        private void copySelectedRows()
        {
            try
            {
                string selectedText = getFocusedEditor().SelectedText;
                if (selectedText.Length > 0)
                {
                    Clipboard.SetText(selectedText);
                    mStatusLabel.Text = "선택한 코드 텍스트를 클립보드에 복사했습니다.";
                }
            }
            catch (Exception exception)
            {
                showError("클립보드 복사 실패", exception);
            }
        }

        private void selectAllRows()
        {
            getFocusedEditor().SelectAll();
        }

        private void navigateDifference(bool bForward)
        {
            if (mCompareLines.Count == 0)
            {
                return;
            }

            Scintilla editor = getFocusedEditor();
            bool bLeftSide = ReferenceEquals(editor, mLeftEditor);
            int currentIndex = -1;
            for (int rowIndex = 0; rowIndex < mCompareLines.Count; rowIndex++)
            {
                int lineNumber = bLeftSide ? mCompareLines[rowIndex].LeftLineNumber : mCompareLines[rowIndex].RightLineNumber;
                if (lineNumber > 0 && lineNumber <= editor.CurrentLine + 1)
                {
                    currentIndex = rowIndex;
                }
            }

            if (!bForward && currentIndex < 0)
            {
                currentIndex = mCompareLines.Count;
            }

            int step = bForward ? 1 : -1;
            for (int rowIndex = currentIndex + step; rowIndex >= 0 && rowIndex < mCompareLines.Count; rowIndex += step)
            {
                CompareLine compareLine = mCompareLines[rowIndex];
                if (compareLine.Change != ELineChange.Same)
                {
                    int lineNumber = bLeftSide ? compareLine.LeftLineNumber : compareLine.RightLineNumber;
                    if (lineNumber <= 0)
                    {
                        lineNumber = getNearestLineNumber(rowIndex, bLeftSide, step);
                    }

                    if (lineNumber > 0 && lineNumber <= editor.Lines.Count)
                    {
                        editor.GotoPosition(editor.Lines[lineNumber - 1].Position);
                        editor.ScrollCaret();
                    }

                    return;
                }
            }
        }

        private void refreshGitChangedFiles()
        {
            if (mGitRepositoryOrNull == null)
            {
                return;
            }

            try
            {
                string? selectedPathOrNull = mSelectedGitRelativePathOrNull;
                List<GitChangedFile> changedFiles = mGitRepositoryOrNull.GetChangedFiles();
                string filter = mFileFilterTextBox.Text.Trim();
                int visibleFileCount = 0;
                int changedCSharpFileCount = 0;
                mbIsRefreshingTree = true;
                mChangedFilesTree.BeginUpdate();
                try
                {
                    mChangedFilesTree.Nodes.Clear();
                    Dictionary<string, TreeNode> folderNodes = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
                    foreach (GitChangedFile changedFile in changedFiles)
                    {
                        if (filter.Length > 0 && changedFile.RelativePath.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        if (Path.GetExtension(changedFile.RelativePath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                        {
                            changedCSharpFileCount++;
                        }

                        addChangedFileNode(changedFile, folderNodes);
                        visibleFileCount++;
                    }
                }
                finally
                {
                    mChangedFilesTree.EndUpdate();
                }

                mChangedFileCountLabel.Text = string.Format("{0}개 파일 · C# {1}개", visibleFileCount, changedCSharpFileCount);
                if (mGitRepositoryOrNull != null)
                {
                    mGitRootLabel.Text = mGitRepositoryOrNull.RootPath;
                }

                if (selectedPathOrNull != null)
                {
                    TreeNode? selectedNodeOrNull = findFileNodeOrNullRecursive(mChangedFilesTree.Nodes, selectedPathOrNull);
                    if (selectedNodeOrNull != null)
                    {
                        mChangedFilesTree.SelectedNode = selectedNodeOrNull;
                    }
                }

                mbIsRefreshingTree = false;

                mStatusLabel.Text = string.Format("Git 변경 파일 {0}개를 표시 중입니다.", visibleFileCount);
                updateGitButtons();
            }
            catch (Exception exception)
            {
                mbIsRefreshingTree = false;
                showError("Git 변경 목록 새로 고침 실패", exception);
            }
        }

        private void addChangedFileNode(GitChangedFile changedFile, Dictionary<string, TreeNode> folderNodes)
        {
            string[] pathParts = changedFile.RelativePath.Split('/');
            TreeNodeCollection currentNodes = mChangedFilesTree.Nodes;
            string relativeFolder = string.Empty;
            for (int partIndex = 0; partIndex < pathParts.Length - 1; partIndex++)
            {
                relativeFolder = relativeFolder.Length == 0 ? pathParts[partIndex] : relativeFolder + "/" + pathParts[partIndex];
                TreeNode folderNode;
                if (!folderNodes.TryGetValue(relativeFolder, out folderNode!))
                {
                    folderNode = new TreeNode(pathParts[partIndex]);
                    folderNode.Name = relativeFolder;
                    folderNode.ToolTipText = relativeFolder;
                    folderNodes.Add(relativeFolder, folderNode);
                    currentNodes.Add(folderNode);
                }

                currentNodes = folderNode.Nodes;
            }

            string fileName = pathParts[pathParts.Length - 1];
            string statusMark = changedFile.IsAdded ? "A" : changedFile.IsDeleted ? "D" : "M";
            TreeNode fileNode = new TreeNode(string.Format("[{0}] {1}", statusMark, fileName));
            fileNode.Name = changedFile.RelativePath;
            fileNode.Tag = changedFile;
            fileNode.ToolTipText = string.Format("{0}  ·  {1}", changedFile.RelativePath, changedFile.Status);
            fileNode.ForeColor = changedFile.IsAdded ? Color.DarkGreen : changedFile.IsDeleted ? Color.Firebrick : SystemColors.ControlText;
            currentNodes.Add(fileNode);
        }

        private TreeNode? findFileNodeOrNullRecursive(TreeNodeCollection nodes, string relativePath)
        {
            foreach (TreeNode treeNode in nodes)
            {
                if (treeNode.Tag is GitChangedFile changedFile && string.Equals(changedFile.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return treeNode;
                }

                TreeNode? nestedNodeOrNull = findFileNodeOrNullRecursive(treeNode.Nodes, relativePath);
                if (nestedNodeOrNull != null)
                {
                    return nestedNodeOrNull;
                }
            }

            return null;
        }

        private void stageSelectedFile()
        {
            GitChangedFile? changedFileOrNull = getSelectedChangedFileOrNull();
            if (mGitRepositoryOrNull == null || changedFileOrNull == null)
            {
                return;
            }

            if (mbRightHasUnsavedChanges && !saveSide(false, getCurrentLines(false)))
            {
                return;
            }

            try
            {
                mGitRepositoryOrNull.Stage(changedFileOrNull.RelativePath);
                refreshGitChangedFiles();
                mStatusLabel.Text = string.Format("스테이징 완료: {0}", changedFileOrNull.RelativePath);
            }
            catch (Exception exception)
            {
                showError("파일 스테이징 실패", exception);
            }
        }

        private void commitStagedChanges()
        {
            if (mGitRepositoryOrNull == null)
            {
                return;
            }

            if (mbRightHasUnsavedChanges && !saveSide(false, getCurrentLines(false)))
            {
                return;
            }

            using (CommitMessageDialog dialog = new CommitMessageDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    mGitRepositoryOrNull.Commit(dialog.CommitMessage);
                    refreshGitChangedFiles();
                    mStatusLabel.Text = "스테이징된 변경 사항을 커밋했습니다.";
                }
                catch (Exception exception)
                {
                    showError("커밋 실패", exception);
                }
            }
        }

        private void analyzeSelectedFile()
        {
            _ = analyzeSelectedFileAsync();
        }

        private async Task analyzeSelectedFileAsync()
        {
            cancelAnalysis();

            string? filePathOrNull = mbIsGitMode ? mSelectedGitRelativePathOrNull : mRightFilePathOrNull;
            if (filePathOrNull == null || !Path.GetExtension(filePathOrNull).Equals(".cs", StringComparison.OrdinalIgnoreCase))
            {
                mIssuesGrid.DataSource = null;
                mIssueSummaryLabel.Text = "RULEGUARD  ·  C# 파일을 선택하면 변경 라인을 분석합니다.";
                return;
            }

            CancellationTokenSource cancellationSource = new CancellationTokenSource();
            mAnalysisCancellationOrNull = cancellationSource;
            IReadOnlyList<string> originalLines = getCurrentLines(true).ToList();
            IReadOnlyList<string> currentLines = getCurrentLines(false).ToList();
            string displayPath = filePathOrNull;
            mIssueSummaryLabel.Text = "RULEGUARD  ·  수정 라인 분석 중…";
            mStatusLabel.Text = string.Format("Roslyn 분석 중: {0}", displayPath);

            try
            {
                List<CodeIssue> issues = await Task.Run(
                    () => mRuleAnalyzer.Analyze(displayPath, originalLines, currentLines, cancellationSource.Token),
                    cancellationSource.Token);
                if (cancellationSource.IsCancellationRequested || IsDisposed)
                {
                    return;
                }

                mIssuesGrid.DataSource = new BindingList<CodeIssue>(issues);
                int errorCount = issues.Count(issue => issue.Severity == EIssueSeverity.Error);
                int warningCount = issues.Count(issue => issue.Severity == EIssueSeverity.Warning);
                int infoCount = issues.Count(issue => issue.Severity == EIssueSeverity.Info);
                mIssueSummaryLabel.Text = string.Format("RULEGUARD  ·  {0}건  |  오류 {1}  경고 {2}  안내 {3}", issues.Count, errorCount, warningCount, infoCount);
                mStatusLabel.Text = issues.Count == 0 ? "변경 라인에서 규칙 위반을 찾지 못했습니다." : string.Format("Roslyn 분석 완료: {0}건", issues.Count);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                if (!IsDisposed && !cancellationSource.IsCancellationRequested)
                {
                    showError("Roslyn 분석 실패", exception);
                }
            }
        }

        private void copyAiPrompt()
        {
            List<CodeIssue> selectedIssues = new List<CodeIssue>();
            foreach (DataGridViewRow selectedRow in mIssuesGrid.SelectedRows)
            {
                if (selectedRow.DataBoundItem is CodeIssue codeIssue)
                {
                    selectedIssues.Add(codeIssue);
                }
            }

            if (selectedIssues.Count == 0 && mIssuesGrid.CurrentRow != null && mIssuesGrid.CurrentRow.DataBoundItem is CodeIssue currentIssue)
            {
                selectedIssues.Add(currentIssue);
            }

            if (selectedIssues.Count == 0)
            {
                MessageBox.Show(this, "AI 수정 요청문을 만들 위반 항목을 먼저 선택하세요.", "AI 수정 요청문", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<string> promptLines = new List<string>
            {
                "다음 C# 코드 품질 위반을 수정해 주세요.",
                "기존 공개 API와 동작은 유지하고, 변경 범위는 필요한 부분으로 제한해 주세요.",
                "사내 규칙: 읽기 쉬운 명시적 코드, 경계에서 외부 입력과 I/O 예외 처리, 내부 계약은 Debug.Assert로 확인, 내부 예외를 삼키지 않기, null 허용 이름은 OrNull로 표현, enum switch에는 실패하는 default를 포함합니다.",
                string.Empty
            };

            foreach (CodeIssue codeIssue in selectedIssues.OrderBy(issue => issue.LineNumber))
            {
                promptLines.Add(string.Format("- [{0}][{1}] {2}:{3} ({4}) {5}", codeIssue.Severity, codeIssue.RuleID, codeIssue.FilePath, codeIssue.LineNumber, codeIssue.Region, codeIssue.Message));
                if (codeIssue.CodeSnippet.Length > 0)
                {
                    promptLines.Add(string.Format("  코드: {0}", codeIssue.CodeSnippet));
                }
            }

            promptLines.Add(string.Empty);
            promptLines.Add("수정 후 변경한 코드와 각 위반이 해결된 이유를 간단히 설명해 주세요.");
            try
            {
                Clipboard.SetText(string.Join(Environment.NewLine, promptLines));
                mStatusLabel.Text = string.Format("선택한 {0}개 위반의 AI 수정 요청문을 복사했습니다.", selectedIssues.Count);
            }
            catch (Exception exception)
            {
                showError("AI 수정 요청문 복사 실패", exception);
            }
        }

        private void ChangedFilesTree_AfterSelect(object? senderOrNull, TreeViewEventArgs eventArgs)
        {
            if (mbIsRefreshingTree || eventArgs.Node == null || eventArgs.Node.Tag is not GitChangedFile changedFile)
            {
                return;
            }

            if (!askToDiscardUnsavedChanges())
            {
                return;
            }

            selectGitChangedFile(changedFile);
        }

        private void selectGitChangedFile(GitChangedFile changedFile)
        {
            if (mGitRepositoryOrNull == null)
            {
                return;
            }

            try
            {
                mSelectedGitRelativePathOrNull = changedFile.RelativePath;
                mLeftSnapshotOrNull = mGitRepositoryOrNull.ReadHeadFile(changedFile.RelativePath);
                string workingPath = mGitRepositoryOrNull.GetWorkingPath(changedFile.RelativePath);
                mRightFilePathOrNull = workingPath;
                mRightSnapshotOrNull = File.Exists(workingPath) ? TextFileSnapshot.Read(workingPath) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
                mRightDiskSnapshotOrNull = mRightSnapshotOrNull;
                mbLeftHasUnsavedChanges = false;
                mbRightHasUnsavedChanges = false;
                mbLeftHasExternalConflict = false;
                mbRightHasExternalConflict = false;
                configureRightFileWatcher(workingPath);
                mbHasComparison = false;
                mCompareLines.Clear();
                setComparisonLines(mLeftSnapshotOrNull.Lines, mRightSnapshotOrNull.Lines);
                updatePathLabels();
                updateGitButtons();
                updateEditButtons();
                mStatusLabel.Text = string.Format("HEAD와 작업 파일 비교: {0}", changedFile.RelativePath);
                if (Path.GetExtension(changedFile.RelativePath).Equals(".cs", StringComparison.OrdinalIgnoreCase))
                {
                    analyzeSelectedFile();
                }
                else
                {
                    mIssuesGrid.DataSource = null;
                    mIssueSummaryLabel.Text = "RULEGUARD  ·  C# 파일이 아닙니다.";
                }
            }
            catch (Exception exception)
            {
                showError("Git 파일 비교 실패", exception);
            }
        }

        private void FileFilterTextBox_TextChanged(object? senderOrNull, EventArgs eventArgs)
        {
            if (mGitRepositoryOrNull != null)
            {
                refreshGitChangedFiles();
            }
        }

        private void Scintilla_TextChanged(object? senderOrNull, EventArgs eventArgs)
        {
            if (mbIsLoading)
            {
                return;
            }

            Scintilla? editorOrNull = senderOrNull as Scintilla;
            if (editorOrNull == null)
            {
                return;
            }

            bool bLeftSide = ReferenceEquals(editorOrNull, mLeftEditor);
            markSideDirty(bLeftSide);
            mDiffRefreshTimer.Stop();
            mDiffRefreshTimer.Start();
            mAnalysisDelayTimer.Stop();
            mAnalysisDelayTimer.Start();
        }

        private void Scintilla_UpdateUI(object? senderOrNull, UpdateUIEventArgs eventArgs)
        {
            if (mbIsSynchronizingScroll)
            {
                return;
            }

            Scintilla? sourceEditorOrNull = senderOrNull as Scintilla;
            if (sourceEditorOrNull == null)
            {
                return;
            }

            bool bHasVerticalScroll = (eventArgs.Change & UpdateChange.VScroll) != UpdateChange.None;
            bool bHasHorizontalScroll = (eventArgs.Change & UpdateChange.HScroll) != UpdateChange.None;
            if (!bHasVerticalScroll && !bHasHorizontalScroll)
            {
                return;
            }

            Scintilla targetEditor = ReferenceEquals(sourceEditorOrNull, mLeftEditor) ? mRightEditor : mLeftEditor;
            bool bSourceIsLeft = ReferenceEquals(sourceEditorOrNull, mLeftEditor);
            mbIsSynchronizingScroll = true;
            try
            {
                if (bHasVerticalScroll)
                {
                    int targetLine = getSynchronizedLine(sourceEditorOrNull.FirstVisibleLine, bSourceIsLeft);
                    targetEditor.LineScroll(0, targetLine - targetEditor.FirstVisibleLine);
                }

                if (bHasHorizontalScroll)
                {
                    targetEditor.XOffset = sourceEditorOrNull.XOffset;
                }
            }
            finally
            {
                mbIsSynchronizingScroll = false;
            }
        }

        private void IssuesGrid_CellDoubleClick(object? senderOrNull, DataGridViewCellEventArgs eventArgs)
        {
            if (eventArgs.RowIndex < 0 || mIssuesGrid.Rows[eventArgs.RowIndex].DataBoundItem is not CodeIssue codeIssue)
            {
                return;
            }

            int targetLineNumber = 0;
            for (int rowIndex = 0; rowIndex < mCompareLines.Count; rowIndex++)
            {
                CompareLine compareLine = mCompareLines[rowIndex];
                if (compareLine.RightLineNumber >= codeIssue.LineNumber && compareLine.HasRightLine)
                {
                    targetLineNumber = compareLine.RightLineNumber;
                    break;
                }
            }

            if (targetLineNumber > 0 && targetLineNumber <= mRightEditor.Lines.Count)
            {
                mRightEditor.GotoPosition(mRightEditor.Lines[targetLineNumber - 1].Position);
                mRightEditor.Focus();
                mRightEditor.ScrollCaret();
            }
        }

        private void IssuesGrid_CellFormatting(object? senderOrNull, DataGridViewCellFormattingEventArgs eventArgs)
        {
            if (eventArgs.RowIndex < 0 || eventArgs.RowIndex >= mIssuesGrid.Rows.Count)
            {
                return;
            }

            if (mIssuesGrid.Rows[eventArgs.RowIndex].DataBoundItem is not CodeIssue codeIssue)
            {
                return;
            }

            if (mIssuesGrid.Columns[eventArgs.ColumnIndex].Name == "Region")
            {
                switch (codeIssue.Region)
                {
                    case ECodeRegion.Boundary:
                        {
                            eventArgs.Value = "BOUNDARY";
                            break;
                        }
                    case ECodeRegion.Internal:
                        {
                            eventArgs.Value = "INTERNAL";
                            break;
                        }
                    case ECodeRegion.Review:
                        {
                            eventArgs.Value = "REVIEW";
                            break;
                        }
                    default:
                        {
                            System.Diagnostics.Debug.Fail("Unhandled code region.");
                            break;
                        }
                }

                eventArgs.FormattingApplied = true;
            }

            if (codeIssue.Severity == EIssueSeverity.Error)
            {
                eventArgs.CellStyle.ForeColor = Color.Firebrick;
            }
            else if (codeIssue.Severity == EIssueSeverity.Warning)
            {
                eventArgs.CellStyle.ForeColor = Color.DarkGoldenrod;
            }
        }

        private void FileReloadTimer_Tick(object? senderOrNull, EventArgs eventArgs)
        {
            mFileReloadTimer.Stop();
            processExternalFileChanges();
        }

        private void DiffRefreshTimer_Tick(object? senderOrNull, EventArgs eventArgs)
        {
            mDiffRefreshTimer.Stop();
            refreshDiffModelFromEditors();
        }

        private void AnalysisDelayTimer_Tick(object? senderOrNull, EventArgs eventArgs)
        {
            mAnalysisDelayTimer.Stop();
            analyzeSelectedFile();
        }

        private void GitRefreshTimer_Tick(object? senderOrNull, EventArgs eventArgs)
        {
            mGitRefreshTimer.Stop();
            refreshGitChangedFiles();
            processExternalFileChanges();
        }

        private void processExternalFileChanges()
        {
            try
            {
                if (mbIsGitMode)
                {
                    if (mRightFilePathOrNull != null)
                    {
                        TextFileSnapshot rightSnapshot = File.Exists(mRightFilePathOrNull) ? TextFileSnapshot.Read(mRightFilePathOrNull) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
                        processExternalSideChange(false, rightSnapshot);
                    }
                }
                else
                {
                    if (mLeftFilePathOrNull != null)
                    {
                        TextFileSnapshot leftSnapshot = File.Exists(mLeftFilePathOrNull) ? TextFileSnapshot.Read(mLeftFilePathOrNull) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
                        processExternalSideChange(true, leftSnapshot);
                    }

                    if (mRightFilePathOrNull != null)
                    {
                        TextFileSnapshot rightSnapshot = File.Exists(mRightFilePathOrNull) ? TextFileSnapshot.Read(mRightFilePathOrNull) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
                        processExternalSideChange(false, rightSnapshot);
                    }
                }
            }
            catch (Exception exception)
            {
                showError("외부 파일 변경 감지 실패", exception);
            }
        }

        private void processExternalSideChange(bool bLeftSide, TextFileSnapshot latestSnapshot)
        {
            TextFileSnapshot? oldDiskSnapshotOrNull = bLeftSide ? mLeftDiskSnapshotOrNull : mRightDiskSnapshotOrNull;
            if (oldDiskSnapshotOrNull != null && oldDiskSnapshotOrNull.HasSameContent(latestSnapshot))
            {
                return;
            }

            bool bHasUnsavedChanges = bLeftSide ? mbLeftHasUnsavedChanges : mbRightHasUnsavedChanges;
            if (bHasUnsavedChanges)
            {
                DialogResult reloadResult = MessageBox.Show(this,
                    string.Format("{0} 파일이 외부에서 변경되었습니다. 편집 내용을 버리고 다시 읽을까요?\n\n{1}", bLeftSide ? "기준" : "작업", bLeftSide ? mLeftFilePathOrNull : mRightFilePathOrNull),
                    "외부 파일 변경", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                if (bLeftSide)
                {
                    mLeftDiskSnapshotOrNull = latestSnapshot;
                }
                else
                {
                    mRightDiskSnapshotOrNull = latestSnapshot;
                }

                if (reloadResult != DialogResult.Yes)
                {
                    if (bLeftSide)
                    {
                        mbLeftHasExternalConflict = true;
                    }
                    else
                    {
                        mbRightHasExternalConflict = true;
                    }

                    mStatusLabel.Text = "외부 변경과 편집 내용이 충돌했습니다. 저장 시 덮어쓰기를 확인합니다.";
                    return;
                }
            }

            setSideSnapshot(bLeftSide, latestSnapshot);
            if (bLeftSide)
            {
                mLeftDiskSnapshotOrNull = latestSnapshot;
                mbLeftHasUnsavedChanges = false;
                mbLeftHasExternalConflict = false;
            }
            else
            {
                mRightDiskSnapshotOrNull = latestSnapshot;
                mbRightHasUnsavedChanges = false;
                mbRightHasExternalConflict = false;
            }

            refreshComparisonFromCurrentState();
            mStatusLabel.Text = string.Format("외부에서 변경된 파일을 다시 불러왔습니다: {0}", bLeftSide ? mLeftFilePathOrNull : mRightFilePathOrNull);
        }

        private void setSideSnapshot(bool bLeftSide, TextFileSnapshot snapshot)
        {
            IReadOnlyList<string> otherLines = getCurrentLines(!bLeftSide).ToList();
            if (bLeftSide)
            {
                mLeftSnapshotOrNull = snapshot;
            }
            else
            {
                mRightSnapshotOrNull = snapshot;
            }

            IReadOnlyList<string> leftLines = bLeftSide ? snapshot.Lines : otherLines;
            IReadOnlyList<string> rightLines = bLeftSide ? otherLines : snapshot.Lines;
            setComparisonLines(leftLines, rightLines);
        }

        private void setComparisonLines(IReadOnlyList<string> leftLines, IReadOnlyList<string> rightLines)
        {
            mbIsLoading = true;
            mLeftEditor.ReadOnly = false;
            mRightEditor.ReadOnly = false;
            setEditorContent(mLeftEditor, leftLines, mLeftSnapshotOrNull);
            setEditorContent(mRightEditor, rightLines, mRightSnapshotOrNull);
            mbIsLoading = false;
            mbHasComparison = true;
            refreshDiffModelFromEditors();
            updatePathLabels();
            updateEditButtons();
        }

        private void setEditorContent(Scintilla editor, IReadOnlyList<string> lines, TextFileSnapshot? snapshotOrNull)
        {
            string newLine = snapshotOrNull == null ? Environment.NewLine : snapshotOrNull.NewLine;
            editor.EolMode = getEolMode(newLine);
            string codeFilePath = string.Empty;
            if (mbIsGitMode && mSelectedGitRelativePathOrNull != null)
            {
                codeFilePath = mSelectedGitRelativePathOrNull;
            }
            else if (mRightFilePathOrNull != null)
            {
                codeFilePath = mRightFilePathOrNull;
            }
            else if (mLeftFilePathOrNull != null)
            {
                codeFilePath = mLeftFilePathOrNull;
            }

            editor.LexerName = Path.GetExtension(codeFilePath).Equals(".cs", StringComparison.OrdinalIgnoreCase) ? CSHARP_LEXER_NAME : DEFAULT_LEXER_NAME;
            string editorText = string.Join(newLine, lines);
            if (snapshotOrNull != null && snapshotOrNull.HasTrailingNewLine && lines.Count > 0)
            {
                editorText += newLine;
            }

            editor.Text = editorText;
            editor.EmptyUndoBuffer();
            editor.SetSavePoint();
        }

        private void refreshDiffAfterEdit()
        {
            mDiffRefreshTimer.Stop();
            mDiffRefreshTimer.Start();
            mAnalysisDelayTimer.Stop();
            mAnalysisDelayTimer.Start();
        }

        private void applyDiffMarkers(Scintilla editor, bool bLeftSide)
        {
            editor.MarkerDeleteAll(MARKER_ADDED);
            editor.MarkerDeleteAll(MARKER_REMOVED);
            editor.MarkerDeleteAll(MARKER_MODIFIED);
            foreach (CompareLine compareLine in mCompareLines)
            {
                int lineNumber = bLeftSide ? compareLine.LeftLineNumber : compareLine.RightLineNumber;
                if (lineNumber <= 0 || lineNumber > editor.Lines.Count)
                {
                    continue;
                }

                if (compareLine.Change == ELineChange.Modified)
                {
                    editor.Lines[lineNumber - 1].MarkerAdd(bLeftSide ? MARKER_REMOVED : MARKER_ADDED);
                }
                else if ((compareLine.Change == ELineChange.Added && !bLeftSide) || (compareLine.Change == ELineChange.Removed && bLeftSide))
                {
                    editor.Lines[lineNumber - 1].MarkerAdd(bLeftSide ? MARKER_REMOVED : MARKER_ADDED);
                }
                else if (compareLine.Change != ELineChange.Same)
                {
                    editor.Lines[lineNumber - 1].MarkerAdd(MARKER_MODIFIED);
                }
            }
        }

        private int getSynchronizedLine(int sourceLineIndex, bool bSourceIsLeft)
        {
            int sourceLineNumber = sourceLineIndex + 1;
            int matchingRowIndex = -1;
            for (int rowIndex = 0; rowIndex < mCompareLines.Count; rowIndex++)
            {
                int lineNumber = bSourceIsLeft ? mCompareLines[rowIndex].LeftLineNumber : mCompareLines[rowIndex].RightLineNumber;
                if (lineNumber == sourceLineNumber)
                {
                    matchingRowIndex = rowIndex;
                    break;
                }
            }

            if (matchingRowIndex < 0)
            {
                return sourceLineIndex;
            }

            for (int rowIndex = matchingRowIndex; rowIndex < mCompareLines.Count; rowIndex++)
            {
                int targetLineNumber = bSourceIsLeft ? mCompareLines[rowIndex].RightLineNumber : mCompareLines[rowIndex].LeftLineNumber;
                if (targetLineNumber > 0)
                {
                    return targetLineNumber - 1;
                }
            }

            for (int rowIndex = matchingRowIndex - 1; rowIndex >= 0; rowIndex--)
            {
                int targetLineNumber = bSourceIsLeft ? mCompareLines[rowIndex].RightLineNumber : mCompareLines[rowIndex].LeftLineNumber;
                if (targetLineNumber > 0)
                {
                    return targetLineNumber - 1;
                }
            }

            return 0;
        }

        private int getNearestLineNumber(int rowIndex, bool bLeftSide, int step)
        {
            for (int currentIndex = rowIndex + step; currentIndex >= 0 && currentIndex < mCompareLines.Count; currentIndex += step)
            {
                int lineNumber = bLeftSide ? mCompareLines[currentIndex].LeftLineNumber : mCompareLines[currentIndex].RightLineNumber;
                if (lineNumber > 0)
                {
                    return lineNumber;
                }
            }

            return 0;
        }

        private Scintilla getFocusedEditor()
        {
            if (mLeftEditor.Focused)
            {
                return mLeftEditor;
            }

            return mRightEditor;
        }

        private static List<string> splitEditorLines(string text)
        {
            if (text.Length == 0)
            {
                return new List<string>();
            }

            bool bHasTrailingNewLine = text.EndsWith("\n", StringComparison.Ordinal) || text.EndsWith("\r", StringComparison.Ordinal);
            List<string> lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None).ToList();
            if (bHasTrailingNewLine && lines.Count > 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return lines;
        }

        private static string getEditorNewLine(Eol eolMode)
        {
            switch (eolMode)
            {
                case Eol.CrLf:
                    {
                        return "\r\n";
                    }
                case Eol.Cr:
                    {
                        return "\r";
                    }
                case Eol.Lf:
                    {
                        return "\n";
                    }
                default:
                    {
                        System.Diagnostics.Debug.Fail("Unhandled Scintilla EOL mode.");
                        return Environment.NewLine;
                    }
            }
        }

        private static Eol getEolMode(string newLine)
        {
            if (newLine == "\r")
            {
                return Eol.Cr;
            }

            if (newLine == "\n")
            {
                return Eol.Lf;
            }

            return Eol.CrLf;
        }

        private void configureManualFileWatchers()
        {
            configureLeftFileWatcher(mLeftFilePathOrNull);
            configureRightFileWatcher(mRightFilePathOrNull);
        }

        private void configureLeftFileWatcher(string? filePathOrNull)
        {
            disposeWatcher(ref mLeftFileWatcherOrNull);
            if (!mbIsGitMode && filePathOrNull != null)
            {
                mLeftFileWatcherOrNull = createFileWatcherOrNull(filePathOrNull, delegate { queueFileReload(); });
            }
        }

        private void configureRightFileWatcher(string? filePathOrNull)
        {
            disposeWatcher(ref mRightFileWatcherOrNull);
            if (filePathOrNull != null)
            {
                mRightFileWatcherOrNull = createFileWatcherOrNull(filePathOrNull, delegate { queueFileReload(); });
            }
        }

        private FileSystemWatcher? createFileWatcherOrNull(string filePath, Action onChanged)
        {
            string? directoryPathOrNull = Path.GetDirectoryName(filePath);
            if (directoryPathOrNull == null || !Directory.Exists(directoryPathOrNull))
            {
                return null;
            }

            FileSystemWatcher fileWatcher = new FileSystemWatcher(directoryPathOrNull, Path.GetFileName(filePath));
            fileWatcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName;
            fileWatcher.IncludeSubdirectories = false;
            fileWatcher.Changed += delegate { onChanged(); };
            fileWatcher.Created += delegate { onChanged(); };
            fileWatcher.Deleted += delegate { onChanged(); };
            fileWatcher.Renamed += delegate { onChanged(); };
            fileWatcher.Error += delegate { onChanged(); };
            fileWatcher.EnableRaisingEvents = true;
            return fileWatcher;
        }

        private void configureGitWatcher()
        {
            disposeWatcher(ref mGitWatcherOrNull);
            if (mGitRepositoryOrNull == null || !Directory.Exists(mGitRepositoryOrNull.RootPath))
            {
                return;
            }

            FileSystemWatcher gitWatcher = new FileSystemWatcher(mGitRepositoryOrNull.RootPath)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.DirectoryName,
                Filter = "*"
            };
            gitWatcher.Changed += GitWatcher_Changed;
            gitWatcher.Created += GitWatcher_Changed;
            gitWatcher.Deleted += GitWatcher_Changed;
            gitWatcher.Renamed += GitWatcher_Renamed;
            gitWatcher.Error += GitWatcher_Error;
            gitWatcher.EnableRaisingEvents = true;
            mGitWatcherOrNull = gitWatcher;
        }

        private void GitWatcher_Changed(object sender, FileSystemEventArgs eventArgs)
        {
            if (!isGitMetadataPath(eventArgs.FullPath))
            {
                queueGitRefresh();
            }
        }

        private void GitWatcher_Renamed(object sender, RenamedEventArgs eventArgs)
        {
            if (!isGitMetadataPath(eventArgs.FullPath) && !isGitMetadataPath(eventArgs.OldFullPath))
            {
                queueGitRefresh();
            }
        }

        private void GitWatcher_Error(object sender, ErrorEventArgs eventArgs)
        {
            queueGitRefresh();
        }

        private bool isGitMetadataPath(string path)
        {
            string normalizedPath = path.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            string metadataSegment = Path.DirectorySeparatorChar + ".git" + Path.DirectorySeparatorChar;
            return normalizedPath.IndexOf(metadataSegment, StringComparison.OrdinalIgnoreCase) >= 0
                || normalizedPath.EndsWith(Path.DirectorySeparatorChar + ".git", StringComparison.OrdinalIgnoreCase);
        }

        private void queueFileReload()
        {
            queueUiAction(delegate { mFileReloadTimer.Stop(); mFileReloadTimer.Start(); });
        }

        private void queueGitRefresh()
        {
            queueUiAction(delegate { mGitRefreshTimer.Stop(); mGitRefreshTimer.Start(); });
        }

        private void queueUiAction(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }
        }

        private void updatePathLabels()
        {
            if (mbIsGitMode && mSelectedGitRelativePathOrNull != null)
            {
                mLeftPathLabel.Text = string.Format("HEAD  ·  {0}", mSelectedGitRelativePathOrNull);
                mRightPathLabel.Text = string.Format("WORKING  ·  {0}", mSelectedGitRelativePathOrNull);
            }
            else
            {
                mLeftPathLabel.Text = mLeftFilePathOrNull == null ? "BEFORE / LEFT  ·  파일을 선택하세요" : string.Format("LEFT  ·  {0}", mLeftFilePathOrNull);
                mRightPathLabel.Text = mRightFilePathOrNull == null ? "AFTER / RIGHT  ·  파일을 선택하세요" : string.Format("RIGHT  ·  {0}", mRightFilePathOrNull);
            }

            mLeftEditor.ReadOnly = mbIsGitMode || mLeftFilePathOrNull == null;
            mRightEditor.ReadOnly = mbIsGitMode
                ? mSelectedGitRelativePathOrNull == null
                : mRightFilePathOrNull == null;
            mLeftPathLabel.ForeColor = mbLeftHasUnsavedChanges ? Color.DarkGoldenrod : SystemColors.ControlText;
            mRightPathLabel.ForeColor = mbRightHasUnsavedChanges ? Color.DarkGoldenrod : SystemColors.ControlText;
        }

        private void updateDiffSummary()
        {
            int addedCount = mCompareLines.Count(line => line.Change == ELineChange.Added);
            int removedCount = mCompareLines.Count(line => line.Change == ELineChange.Removed);
            int modifiedCount = mCompareLines.Count(line => line.Change == ELineChange.Modified);
            mDiffSummaryLabel.Text = string.Format("+{0}  −{1}  ~{2}", addedCount, removedCount, modifiedCount);
        }

        private void markSideDirty(bool bLeftSide)
        {
            if (bLeftSide)
            {
                mbLeftHasUnsavedChanges = true;
            }
            else
            {
                mbRightHasUnsavedChanges = true;
            }

            updatePathLabels();
            updateGitButtons();
        }

        private void updateEditButtons()
        {
            bool bCanEditLeft = !mbIsGitMode && mLeftFilePathOrNull != null;
            bool bCanEditRight = mbIsGitMode
                ? mSelectedGitRelativePathOrNull != null
                : mRightFilePathOrNull != null;
            mLeftEditor.ReadOnly = !bCanEditLeft;
            mRightEditor.ReadOnly = !bCanEditRight;
        }

        private void updateGitButtons()
        {
            bool bHasSelectedGitFile = mGitRepositoryOrNull != null && getSelectedChangedFileOrNull() != null;
            mOpenLeftButton.Enabled = true;
            mOpenRightButton.Enabled = true;
            mOpenGitButton.Enabled = true;
            mRefreshButton.Enabled = mGitRepositoryOrNull != null;
            mStageButton.Enabled = bHasSelectedGitFile;
            mCommitButton.Enabled = mGitRepositoryOrNull != null;
            mSaveButton.Enabled = mbIsGitMode ? mRightFilePathOrNull != null : mLeftFilePathOrNull != null || mRightFilePathOrNull != null;
        }

        private GitChangedFile? getSelectedChangedFileOrNull()
        {
            if (mChangedFilesTree.SelectedNode == null)
            {
                return null;
            }

            return mChangedFilesTree.SelectedNode.Tag as GitChangedFile;
        }

        private bool askToDiscardUnsavedChanges()
        {
            if (!mbLeftHasUnsavedChanges && !mbRightHasUnsavedChanges)
            {
                return true;
            }

            DialogResult saveResult = MessageBox.Show(this, "저장하지 않은 편집 내용이 있습니다. 지금 저장할까요?", "저장하지 않은 변경", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (saveResult == DialogResult.Cancel)
            {
                return false;
            }

            if (saveResult == DialogResult.Yes)
            {
                saveFiles();
                return !mbLeftHasUnsavedChanges && !mbRightHasUnsavedChanges;
            }

            discardPendingEdits();
            return true;
        }

        private void discardPendingEdits()
        {
            if (mbIsGitMode)
            {
                mRightSnapshotOrNull = mRightDiskSnapshotOrNull;
            }
            else
            {
                mLeftSnapshotOrNull = mLeftDiskSnapshotOrNull;
                mRightSnapshotOrNull = mRightDiskSnapshotOrNull;
            }

            mbLeftHasUnsavedChanges = false;
            mbRightHasUnsavedChanges = false;
            mbLeftHasExternalConflict = false;
            mbRightHasExternalConflict = false;
            mbHasComparison = false;
            mCompareLines.Clear();
            IReadOnlyList<string> leftLines = mLeftSnapshotOrNull == null ? Array.Empty<string>() : mLeftSnapshotOrNull.Lines;
            IReadOnlyList<string> rightLines = mRightSnapshotOrNull == null ? Array.Empty<string>() : mRightSnapshotOrNull.Lines;
            setComparisonLines(leftLines, rightLines);
        }

        private void closeGitRepository()
        {
            disposeWatcher(ref mGitWatcherOrNull);
            disposeWatcher(ref mLeftFileWatcherOrNull);
            disposeWatcher(ref mRightFileWatcherOrNull);
            if (mGitRepositoryOrNull != null)
            {
                mGitRepositoryOrNull.Dispose();
                mGitRepositoryOrNull = null;
            }

            mbIsGitMode = false;
        }

        private void cancelAnalysis()
        {
            if (mAnalysisCancellationOrNull != null)
            {
                mAnalysisCancellationOrNull.Cancel();
                mAnalysisCancellationOrNull.Dispose();
                mAnalysisCancellationOrNull = null;
            }
        }

        private static void disposeWatcher(ref FileSystemWatcher? fileWatcherOrNull)
        {
            if (fileWatcherOrNull != null)
            {
                fileWatcherOrNull.EnableRaisingEvents = false;
                fileWatcherOrNull.Dispose();
                fileWatcherOrNull = null;
            }
        }

        private void showError(string title, Exception exception)
        {
            MessageBox.Show(this, string.Format("{0}\n\n{1}", exception.Message, exception.GetType().Name), title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            mStatusLabel.Text = string.Format("{0}: {1}", title, exception.Message);
        }

        private void MainForm_FormClosing(object? senderOrNull, FormClosingEventArgs eventArgs)
        {
            if (!askToDiscardUnsavedChanges())
            {
                eventArgs.Cancel = true;
                return;
            }

            cancelAnalysis();
            closeGitRepository();
            mFileReloadTimer.Stop();
            mGitRefreshTimer.Stop();
            mDiffRefreshTimer.Stop();
            mAnalysisDelayTimer.Stop();
        }
    }
}
