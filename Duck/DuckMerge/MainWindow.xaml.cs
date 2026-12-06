using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace DuckMerge;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<CompareLine> mCompareLines = new ObservableCollection<CompareLine>();
    private readonly ObservableCollection<ChangedFileNode> mChangedFileRoots = new ObservableCollection<ChangedFileNode>();
    private readonly DispatcherTimer mExternalChangeTimer;
    private readonly DispatcherTimer mGitRefreshTimer;
    private string mLeftPath = string.Empty;
    private string mRightPath = string.Empty;
    private List<int> mDifferenceRows = new List<int>();
    private int mCurrentDifference = -1;
    private TextFileSnapshot? mLeftSnapshot;
    private TextFileSnapshot? mRightSnapshot;
    private FileSystemWatcher? mLeftWatcher;
    private FileSystemWatcher? mRightWatcher;
    private FileSystemWatcher? mGitWorkspaceWatcher;
    private GitRepository? mGitRepository;
    private GitChangedFile? mSelectedGitFile;
    private bool mbLeftExternalRefreshPending;
    private bool mbRightExternalRefreshPending;
    private bool mbLeftDirty;
    private bool mbRightDirty;
    private bool mbGitWorkspaceMode;

    public MainWindow()
    {
        InitializeComponent();
        CompareGrid.ItemsSource = mCompareLines;
        ChangedFilesTree.ItemsSource = mChangedFileRoots;
        mExternalChangeTimer = new DispatcherTimer(DispatcherPriority.Background);
        mExternalChangeTimer.Interval = TimeSpan.FromMilliseconds(350);
        mExternalChangeTimer.Tick += ExternalChangeTimer_Tick;
        mGitRefreshTimer = new DispatcherTimer(DispatcherPriority.Background);
        mGitRefreshTimer.Interval = TimeSpan.FromMilliseconds(500);
        mGitRefreshTimer.Tick += GitRefreshTimer_Tick;
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Copy, executeCopyCommand));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.SelectAll, executeSelectAllCommand));
        PreviewKeyDown += handleShortcut;
    }

    private void OpenLeft_Click(object sender, RoutedEventArgs eventArgs)
    {
        openFile(true);
    }

    private void OpenRight_Click(object sender, RoutedEventArgs eventArgs)
    {
        openFile(false);
    }

    private void OpenGitFolder_Click(object sender, RoutedEventArgs eventArgs)
    {
        openGitFolder();
    }

    private void RefreshGitChanges_Click(object sender, RoutedEventArgs eventArgs)
    {
        refreshGitChangedFiles();
    }

    private void ChangedFilesTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> eventArgs)
    {
        ChangedFileNode? selectedNode = eventArgs.NewValue as ChangedFileNode;
        if (selectedNode == null || !selectedNode.IsFile || mGitRepository == null)
        {
            return;
        }

        if (mSelectedGitFile != null && string.Equals(mSelectedGitFile.RelativePath, selectedNode.RelativePath, StringComparison.Ordinal))
        {
            return;
        }

        if (!confirmDiscardChanges())
        {
            return;
        }

        loadGitChangedFile(selectedNode);
    }

    private void Save_Click(object sender, RoutedEventArgs eventArgs)
    {
        saveFiles();
    }

    private void Compare_Click(object sender, RoutedEventArgs eventArgs)
    {
        compareFiles();
    }

    private void SwapSides_Click(object sender, RoutedEventArgs eventArgs)
    {
        if (mbGitWorkspaceMode)
        {
            StatusText.Text = "Git 비교 모드에서는 HEAD가 왼쪽, 작업 파일이 오른쪽에 고정됩니다.";
            return;
        }

        if (!confirmDiscardChanges())
        {
            return;
        }

        string previousLeftPath = mLeftPath;
        mLeftPath = mRightPath;
        mRightPath = previousLeftPath;
        updatePathLabels();
        loadFilesFromDisk();
    }

    private void NextDifference_Click(object sender, RoutedEventArgs eventArgs)
    {
        navigateDifference(true);
    }

    private void PreviousDifference_Click(object sender, RoutedEventArgs eventArgs)
    {
        navigateDifference(false);
    }

    private void AddLeftLine_Click(object sender, RoutedEventArgs eventArgs)
    {
        addLine(true);
    }

    private void AddRightLine_Click(object sender, RoutedEventArgs eventArgs)
    {
        addLine(false);
    }

    private void RemoveLeftLine_Click(object sender, RoutedEventArgs eventArgs)
    {
        removeSelectedLine(true);
    }

    private void RemoveRightLine_Click(object sender, RoutedEventArgs eventArgs)
    {
        removeSelectedLine(false);
    }

    private void Copy_Click(object sender, RoutedEventArgs eventArgs)
    {
        copySelectedRows();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs eventArgs)
    {
        selectAllRows();
    }

    private void Exit_Click(object sender, RoutedEventArgs eventArgs)
    {
        Close();
    }

    private void About_Click(object sender, RoutedEventArgs eventArgs)
    {
        MessageBox.Show(this, "Duck Merge" + Environment.NewLine + "두 파일의 차이를 비교하고 탐색하는 도구입니다.", "About Duck Merge", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void CompareGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs eventArgs)
    {
        if (eventArgs.EditAction != DataGridEditAction.Commit)
        {
            return;
        }

        bool bLeftSide = string.Equals(eventArgs.Column.Header.ToString(), "Left file", StringComparison.Ordinal);
        bool bRightSide = string.Equals(eventArgs.Column.Header.ToString(), "Right file", StringComparison.Ordinal);
        if (!bLeftSide && !bRightSide)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(processGridEdit), DispatcherPriority.Background);
    }

    private void ExternalChangeTimer_Tick(object? sender, EventArgs eventArgs)
    {
        mExternalChangeTimer.Stop();
        bool bRefreshLeft = mbLeftExternalRefreshPending;
        bool bRefreshRight = mbRightExternalRefreshPending;
        mbLeftExternalRefreshPending = false;
        mbRightExternalRefreshPending = false;

        if (bRefreshLeft)
        {
            refreshExternalFile(true);
        }

        if (bRefreshRight)
        {
            refreshExternalFile(false);
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs eventArgs)
    {
        if (!confirmDiscardChanges())
        {
            eventArgs.Cancel = true;
            return;
        }

        disposeWatchers();
        disposeGitWorkspaceWatcher();
        mGitRefreshTimer.Stop();
    }

    private void GitRefreshTimer_Tick(object? sender, EventArgs eventArgs)
    {
        mGitRefreshTimer.Stop();
        refreshGitChangedFiles();
    }

    private void openGitFolder()
    {
        OpenFolderDialog dialog = new OpenFolderDialog
        {
            Title = "Git 저장소 폴더 열기"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            GitRepository repository = new GitRepository(dialog.FolderName);
            if (!confirmDiscardChanges())
            {
                return;
            }

            disableGitWorkspace();
            mGitRepository = repository;
            mbGitWorkspaceMode = true;
            GitRootText.Text = repository.FolderPath;
            GitChangeCountText.Text = "변경 파일을 확인하는 중…";
            configureGitWorkspaceWatcher();
            refreshGitChangedFiles();
        }
        catch (InvalidOperationException exception)
        {
            MessageBox.Show(this, exception.Message, "Git 저장소 열기 오류", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            MessageBox.Show(this, string.Format("Git을 실행하지 못했습니다. Git for Windows가 설치되어 있는지 확인하세요.{0}{1}", Environment.NewLine, exception.Message), "Git 실행 오류", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void loadGitChangedFile(ChangedFileNode changedFileNode)
    {
        if (mGitRepository == null)
        {
            return;
        }

        try
        {
            TextFileSnapshot beforeSnapshot = mGitRepository.ReadHeadFile(changedFileNode.RelativePath);
            string workingPath = mGitRepository.GetWorkingPath(changedFileNode.RelativePath);
            TextFileSnapshot afterSnapshot = File.Exists(workingPath) ? TextFileSnapshot.Read(workingPath) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
            mSelectedGitFile = new GitChangedFile(changedFileNode.RelativePath, changedFileNode.Status);
            mLeftPath = string.Format("HEAD:{0}", changedFileNode.RelativePath);
            mRightPath = workingPath;
            mLeftSnapshot = beforeSnapshot;
            mRightSnapshot = afterSnapshot;
            mbLeftDirty = false;
            mbRightDirty = false;
            CompareGrid.Columns[1].IsReadOnly = true;
            CompareGrid.Columns[3].IsReadOnly = false;
            LeftPathText.Text = string.Format("HEAD · {0}", changedFileNode.RelativePath);
            RightPathText.Text = workingPath;
            refreshComparison(beforeSnapshot.Lines.ToList(), afterSnapshot.Lines.ToList());
            configureWatchers();
            updateDirtyStatus();
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
        catch (InvalidDataException exception)
        {
            StatusText.Text = exception.Message;
        }
        catch (InvalidOperationException exception)
        {
            showFileError(exception);
        }
    }

    private void saveGitWorkingFile()
    {
        if (mGitRepository == null || mSelectedGitFile == null || mLeftSnapshot == null || mRightSnapshot == null)
        {
            StatusText.Text = "먼저 Git 변경 파일을 선택하세요.";
            return;
        }

        commitGridEdit();
        List<string> rightLines = getCurrentLines(false);
        if (rightLines.SequenceEqual(mRightSnapshot.Lines))
        {
            StatusText.Text = "저장할 작업 파일 변경 사항이 없습니다.";
            return;
        }

        try
        {
            TextFileSnapshot diskSnapshot = File.Exists(mRightPath) ? TextFileSnapshot.Read(mRightPath) : TextFileSnapshot.FromBytes(Array.Empty<byte>());
            if (!mRightSnapshot.HasSameContent(diskSnapshot))
            {
                MessageBoxResult result = MessageBox.Show(this, "작업 파일이 마지막으로 읽은 뒤 외부에서 변경되었습니다. 현재 편집 내용으로 덮어쓸까요?", "외부 변경 확인", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            diskSnapshot.Write(mRightPath, rightLines);
            mRightSnapshot = TextFileSnapshot.Read(mRightPath);
            refreshComparison(mLeftSnapshot.Lines.ToList(), rightLines);
            updateDirtyStatus();
            refreshGitChangedFiles();
            StatusText.Text = "작업 파일에 저장했습니다.";
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
        catch (InvalidDataException exception)
        {
            showFileError(exception);
        }
    }

    private void refreshGitChangedFiles()
    {
        if (mGitRepository == null)
        {
            return;
        }

        try
        {
            List<GitChangedFile> changedFiles = mGitRepository.GetChangedFiles();
            string selectedPath = string.Empty;
            if (mSelectedGitFile != null)
            {
                selectedPath = mSelectedGitFile.RelativePath;
            }

            mChangedFileRoots.Clear();
            foreach (GitChangedFile changedFile in changedFiles)
            {
                addChangedFileToTree(changedFile);
                if (string.Equals(changedFile.RelativePath, selectedPath, StringComparison.Ordinal))
                {
                    mSelectedGitFile = changedFile;
                }
            }

            GitChangeCountText.Text = string.Format("변경 파일 {0}개", changedFiles.Count);
            if (!string.IsNullOrEmpty(selectedPath))
            {
                ChangedFilesTree.UpdateLayout();
                selectChangedFileNode(ChangedFilesTree, selectedPath);
            }

            if (changedFiles.Count == 0)
            {
                StatusText.Text = "Git 작업 폴더가 깨끗합니다.";
            }
        }
        catch (InvalidOperationException exception)
        {
            GitChangeCountText.Text = "변경 파일 목록을 읽지 못했습니다.";
            StatusText.Text = exception.Message;
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            GitChangeCountText.Text = "Git을 실행하지 못했습니다.";
            StatusText.Text = exception.Message;
        }
    }

    private void addChangedFileToTree(GitChangedFile changedFile)
    {
        string[] pathParts = changedFile.RelativePath.Split('/');
        ObservableCollection<ChangedFileNode> currentNodes = mChangedFileRoots;
        string relativeDirectory = string.Empty;
        for (int partIndex = 0; partIndex < pathParts.Length - 1; partIndex++)
        {
            relativeDirectory = string.IsNullOrEmpty(relativeDirectory) ? pathParts[partIndex] : string.Format("{0}/{1}", relativeDirectory, pathParts[partIndex]);
            ChangedFileNode? directoryNode = currentNodes.FirstOrDefault(node => !node.IsFile && string.Equals(node.Name, pathParts[partIndex], StringComparison.Ordinal));
            if (directoryNode == null)
            {
                directoryNode = new ChangedFileNode(pathParts[partIndex], relativeDirectory, string.Empty, false);
                currentNodes.Add(directoryNode);
            }

            currentNodes = directoryNode.Children;
        }

        string fileName = pathParts[pathParts.Length - 1];
        ChangedFileNode fileNode = new ChangedFileNode(fileName, changedFile.RelativePath, changedFile.Status.Trim(), true);
        currentNodes.Add(fileNode);
    }

    private bool selectChangedFileNode(ItemsControl parent, string relativePath)
    {
        foreach (object item in parent.Items)
        {
            ChangedFileNode? node = item as ChangedFileNode;
            if (node == null)
            {
                continue;
            }

            TreeViewItem? container = parent.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
            if (container == null)
            {
                continue;
            }

            if (node.IsFile && string.Equals(node.RelativePath, relativePath, StringComparison.Ordinal))
            {
                container.IsSelected = true;
                container.BringIntoView();
                return true;
            }

            if (!node.IsFile)
            {
                container.IsExpanded = true;
                container.UpdateLayout();
                if (selectChangedFileNode(container, relativePath))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void configureGitWorkspaceWatcher()
    {
        disposeGitWorkspaceWatcher();
        if (mGitRepository == null)
        {
            return;
        }

        FileSystemWatcher watcher = new FileSystemWatcher(mGitRepository.FolderPath)
        {
            IncludeSubdirectories = true,
            InternalBufferSize = 65536,
            NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
        };
        watcher.Changed += GitWorkspaceWatcher_Changed;
        watcher.Created += GitWorkspaceWatcher_Changed;
        watcher.Deleted += GitWorkspaceWatcher_Changed;
        watcher.Renamed += GitWorkspaceWatcher_Renamed;
        watcher.Error += GitWorkspaceWatcher_Error;
        watcher.EnableRaisingEvents = true;
        mGitWorkspaceWatcher = watcher;
    }

    private void GitWorkspaceWatcher_Changed(object sender, FileSystemEventArgs eventArgs)
    {
        if (!isGitMetadataPath(eventArgs.FullPath))
        {
            queueGitWorkspaceRefresh();
        }
    }

    private void GitWorkspaceWatcher_Renamed(object sender, RenamedEventArgs eventArgs)
    {
        if (!isGitMetadataPath(eventArgs.FullPath) || !isGitMetadataPath(eventArgs.OldFullPath))
        {
            queueGitWorkspaceRefresh();
        }
    }

    private void GitWorkspaceWatcher_Error(object sender, ErrorEventArgs eventArgs)
    {
        queueGitWorkspaceRefresh();
    }

    private bool isGitMetadataPath(string filePath)
    {
        if (mGitRepository == null)
        {
            return false;
        }

        string relativePath = Path.GetRelativePath(mGitRepository.RootPath, filePath);
        string firstPathPart = relativePath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar })[0];
        return string.Equals(firstPathPart, ".git", StringComparison.OrdinalIgnoreCase);
    }

    private void queueGitWorkspaceRefresh()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!mbGitWorkspaceMode || mGitRepository == null)
            {
                return;
            }

            mGitRefreshTimer.Stop();
            mGitRefreshTimer.Start();
        }), DispatcherPriority.Background);
    }

    private void disposeGitWorkspaceWatcher()
    {
        if (mGitWorkspaceWatcher != null)
        {
            mGitWorkspaceWatcher.EnableRaisingEvents = false;
            mGitWorkspaceWatcher.Dispose();
            mGitWorkspaceWatcher = null;
        }
    }

    private void disableGitWorkspace()
    {
        disposeWatchers();
        disposeGitWorkspaceWatcher();
        mGitRefreshTimer.Stop();
        mGitRepository = null;
        mSelectedGitFile = null;
        mbGitWorkspaceMode = false;
        mChangedFileRoots.Clear();
        GitRootText.Text = "Git 폴더를 열어 변경 파일을 확인하세요.";
        GitChangeCountText.Text = "Git 폴더가 열리지 않았습니다.";
        mLeftPath = string.Empty;
        mRightPath = string.Empty;
        mLeftSnapshot = null;
        mRightSnapshot = null;
        mbLeftDirty = false;
        mbRightDirty = false;
        CompareGrid.Columns[1].IsReadOnly = false;
        CompareGrid.Columns[3].IsReadOnly = false;
        mCompareLines.Clear();
        updatePathLabels();
    }

    private void openFile(bool bLeftSide)
    {
        OpenFileDialog dialog = new OpenFileDialog
        {
            CheckFileExists = true,
            Multiselect = false,
            Title = bLeftSide ? "왼쪽 파일 열기" : "오른쪽 파일 열기"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        if (!confirmDiscardChanges())
        {
            return;
        }

        if (mbGitWorkspaceMode)
        {
            disableGitWorkspace();
        }

        if (bLeftSide)
        {
            mLeftPath = dialog.FileName;
        }
        else
        {
            mRightPath = dialog.FileName;
        }

        updatePathLabels();
        if (!string.IsNullOrEmpty(mLeftPath) && !string.IsNullOrEmpty(mRightPath))
        {
            loadFilesFromDisk();
        }
    }

    private void compareFiles()
    {
        if (mLeftSnapshot == null || mRightSnapshot == null)
        {
            loadFilesFromDisk();
            return;
        }

        commitGridEdit();
        refreshComparison(getCurrentLines(true), getCurrentLines(false));
        updateDirtyStatus();
    }

    private void loadFilesFromDisk()
    {
        if (string.IsNullOrEmpty(mLeftPath) || string.IsNullOrEmpty(mRightPath))
        {
            StatusText.Text = "비교할 파일 두 개를 선택하세요.";
            return;
        }

        try
        {
            TextFileSnapshot leftSnapshot = TextFileSnapshot.Read(mLeftPath);
            TextFileSnapshot rightSnapshot = TextFileSnapshot.Read(mRightPath);
            CompareGrid.Columns[1].IsReadOnly = false;
            CompareGrid.Columns[3].IsReadOnly = false;
            mLeftSnapshot = leftSnapshot;
            mRightSnapshot = rightSnapshot;
            refreshComparison(leftSnapshot.Lines.ToList(), rightSnapshot.Lines.ToList());
            configureWatchers();
            updateDirtyStatus();
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
        catch (InvalidDataException exception)
        {
            showFileError(exception);
        }
    }

    private void saveFiles()
    {
        if (mbGitWorkspaceMode)
        {
            saveGitWorkingFile();
            return;
        }

        if (mLeftSnapshot == null || mRightSnapshot == null)
        {
            StatusText.Text = "먼저 비교할 파일 두 개를 여세요.";
            return;
        }

        commitGridEdit();
        List<string> leftLines = getCurrentLines(true);
        List<string> rightLines = getCurrentLines(false);
        bool bSaveLeft = !leftLines.SequenceEqual(mLeftSnapshot.Lines);
        bool bSaveRight = !rightLines.SequenceEqual(mRightSnapshot.Lines);
        if (!bSaveLeft && !bSaveRight)
        {
            StatusText.Text = "저장할 변경 사항이 없습니다.";
            return;
        }

        try
        {
            TextFileSnapshot? leftDiskSnapshot = null;
            TextFileSnapshot? rightDiskSnapshot = null;
            if (bSaveLeft)
            {
                leftDiskSnapshot = getSnapshotForSave(true);
                if (leftDiskSnapshot == null)
                {
                    return;
                }
            }

            if (bSaveRight)
            {
                if (arePathsTheSame() && bSaveLeft)
                {
                    if (!leftLines.SequenceEqual(rightLines))
                    {
                        MessageBox.Show(this, "같은 파일을 양쪽에 열어 두고 서로 다른 내용을 편집했습니다. 저장할 파일 내용을 하나로 정한 뒤 저장하세요.", "같은 파일 편집", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    rightDiskSnapshot = leftDiskSnapshot;
                }
                else
                {
                    rightDiskSnapshot = getSnapshotForSave(false);
                    if (rightDiskSnapshot == null)
                    {
                        return;
                    }
                }
            }

            if (arePathsTheSame())
            {
                TextFileSnapshot? writeSnapshot = bSaveLeft ? leftDiskSnapshot : rightDiskSnapshot;
                if (writeSnapshot == null)
                {
                    return;
                }

                IReadOnlyList<string> linesToSave = bSaveLeft ? leftLines : rightLines;
                writeSnapshot.Write(mLeftPath, linesToSave);
                TextFileSnapshot savedSnapshot = TextFileSnapshot.Read(mLeftPath);
                mLeftSnapshot = savedSnapshot;
                mRightSnapshot = savedSnapshot;
                refreshComparison(linesToSave.ToList(), linesToSave.ToList());
            }
            else
            {
                if (bSaveLeft)
                {
                    if (leftDiskSnapshot == null)
                    {
                        return;
                    }

                    leftDiskSnapshot.Write(mLeftPath, leftLines);
                    mLeftSnapshot = TextFileSnapshot.Read(mLeftPath);
                }

                if (bSaveRight)
                {
                    if (rightDiskSnapshot == null)
                    {
                        return;
                    }

                    rightDiskSnapshot.Write(mRightPath, rightLines);
                    mRightSnapshot = TextFileSnapshot.Read(mRightPath);
                }

                refreshComparison(leftLines, rightLines);
            }

            updateDirtyStatus();
            StatusText.Text = "변경 내용을 파일에 저장했습니다.";
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
        catch (InvalidDataException exception)
        {
            showFileError(exception);
        }
    }

    private TextFileSnapshot? getSnapshotForSave(bool bLeftSide)
    {
        string filePath = bLeftSide ? mLeftPath : mRightPath;
        TextFileSnapshot? baselineSnapshot = bLeftSide ? mLeftSnapshot : mRightSnapshot;
        TextFileSnapshot diskSnapshot = TextFileSnapshot.Read(filePath);
        if (baselineSnapshot != null && !baselineSnapshot.HasSameContent(diskSnapshot))
        {
            string sideName = bLeftSide ? "왼쪽" : "오른쪽";
            MessageBoxResult result = MessageBox.Show(this, string.Format("{0} 파일이 마지막으로 연 뒤 외부에서 변경되었습니다. 현재 편집 내용으로 파일을 덮어쓸까요?", sideName), "외부 변경 확인", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
            {
                return null;
            }
        }

        return diskSnapshot;
    }

    private void refreshExternalFile(bool bLeftSide)
    {
        string filePath = bLeftSide ? mLeftPath : mRightPath;
        TextFileSnapshot? previousSnapshot = bLeftSide ? mLeftSnapshot : mRightSnapshot;
        if (string.IsNullOrEmpty(filePath) || previousSnapshot == null)
        {
            return;
        }

        try
        {
            if (!File.Exists(filePath) && mbGitWorkspaceMode && !bLeftSide)
            {
                TextFileSnapshot deletedSnapshot = TextFileSnapshot.FromBytes(Array.Empty<byte>());
                mRightSnapshot = deletedSnapshot;
                refreshComparison(getCurrentLines(true), new List<string>());
                refreshGitChangedFiles();
                StatusText.Text = "파일이 작업 폴더에서 삭제되었습니다.";
                return;
            }

            TextFileSnapshot externalSnapshot = TextFileSnapshot.Read(filePath);
            if (previousSnapshot.HasSameContent(externalSnapshot))
            {
                return;
            }

            commitGridEdit();
            List<string> currentSideLines = getCurrentLines(bLeftSide);
            bool bHasLocalChanges = !currentSideLines.SequenceEqual(previousSnapshot.Lines);
            bool bReloadExternalChanges = true;
            if (bHasLocalChanges)
            {
                string sideName = bLeftSide ? "왼쪽" : "오른쪽";
                MessageBoxResult result = MessageBox.Show(this, string.Format("{0} 파일이 외부에서 변경되었고 Duck Merge에 저장하지 않은 편집 내용도 있습니다. 외부 내용을 다시 읽어 로컬 편집을 버릴까요? 아니요를 선택하면 로컬 편집을 유지합니다.", sideName), "외부 변경 감지", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                bReloadExternalChanges = result == MessageBoxResult.Yes;
            }

            if (bLeftSide)
            {
                mLeftSnapshot = externalSnapshot;
            }
            else
            {
                mRightSnapshot = externalSnapshot;
            }

            List<string> leftLines = getCurrentLines(true);
            List<string> rightLines = getCurrentLines(false);
            if (bReloadExternalChanges)
            {
                if (bLeftSide)
                {
                    leftLines = externalSnapshot.Lines.ToList();
                }
                else
                {
                    rightLines = externalSnapshot.Lines.ToList();
                }
            }

            refreshComparison(leftLines, rightLines);
            if (bHasLocalChanges && !bReloadExternalChanges)
            {
                StatusText.Text = "외부 변경 감지 · 로컬 편집을 유지했습니다. Ctrl+S 저장 시 외부 파일을 덮어씁니다.";
            }
            else
            {
                StatusText.Text = "외부 파일 변경을 반영했습니다.";
            }

            if (mbGitWorkspaceMode)
            {
                queueGitWorkspaceRefresh();
            }
        }
        catch (IOException exception)
        {
            StatusText.Text = "외부 변경 파일을 읽지 못했습니다. 파일이 저장된 뒤 자동으로 다시 확인합니다.";
            queueExternalRefresh(bLeftSide);
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            StatusText.Text = "외부 변경 파일에 접근할 수 없습니다.";
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
        catch (InvalidDataException exception)
        {
            StatusText.Text = "외부에서 바이너리 파일로 변경되어 텍스트 비교를 갱신하지 못했습니다.";
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
    }

    private void processGridEdit()
    {
        List<string> leftLines = getCurrentLines(true);
        List<string> rightLines = getCurrentLines(false);
        refreshComparison(leftLines, rightLines);
        updateDirtyStatus();
    }

    private void addLine(bool bLeftSide)
    {
        if (mbGitWorkspaceMode && bLeftSide)
        {
            StatusText.Text = "Git 비교 모드에서 왼쪽의 HEAD 내용은 읽기 전용입니다.";
            return;
        }

        if (mLeftSnapshot == null || mRightSnapshot == null)
        {
            StatusText.Text = "먼저 비교할 파일 두 개를 여세요.";
            return;
        }

        List<string> leftLines = getCurrentLines(true);
        List<string> rightLines = getCurrentLines(false);
        if (bLeftSide)
        {
            leftLines.Add(string.Empty);
        }
        else
        {
            rightLines.Add(string.Empty);
        }

        refreshComparison(leftLines, rightLines);
        updateDirtyStatus();
        int rowIndex = mCompareLines.Count - 1;
        if (rowIndex >= 0)
        {
            int columnIndex = bLeftSide ? 1 : 3;
            CompareGrid.SelectedIndex = rowIndex;
            CompareGrid.CurrentCell = new DataGridCellInfo(CompareGrid.Items[rowIndex], CompareGrid.Columns[columnIndex]);
            CompareGrid.ScrollIntoView(CompareGrid.Items[rowIndex]);
            CompareGrid.BeginEdit();
        }
    }

    private void removeSelectedLine(bool bLeftSide)
    {
        if (mbGitWorkspaceMode && bLeftSide)
        {
            StatusText.Text = "Git 비교 모드에서 왼쪽의 HEAD 내용은 읽기 전용입니다.";
            return;
        }

        if (CompareGrid.SelectedIndex < 0)
        {
            StatusText.Text = "삭제할 줄을 선택하세요.";
            return;
        }

        List<string> sideLines = getCurrentLines(bLeftSide);
        int sideLineIndex = 0;
        for (int rowIndex = 0; rowIndex < CompareGrid.SelectedIndex; rowIndex++)
        {
            CompareLine row = mCompareLines[rowIndex];
            bool bHasSideLine = bLeftSide ? row.LeftLineNumber != 0 || !string.IsNullOrEmpty(row.LeftText) : row.RightLineNumber != 0 || !string.IsNullOrEmpty(row.RightText);
            if (bHasSideLine)
            {
                sideLineIndex++;
            }
        }

        CompareLine selectedLine = mCompareLines[CompareGrid.SelectedIndex];
        bool bSelectedSideHasLine = bLeftSide ? selectedLine.LeftLineNumber != 0 || !string.IsNullOrEmpty(selectedLine.LeftText) : selectedLine.RightLineNumber != 0 || !string.IsNullOrEmpty(selectedLine.RightText);
        if (!bSelectedSideHasLine || sideLineIndex >= sideLines.Count)
        {
            StatusText.Text = "선택한 줄에는 해당 파일의 내용이 없습니다.";
            return;
        }

        sideLines.RemoveAt(sideLineIndex);
        List<string> leftLines = bLeftSide ? sideLines : getCurrentLines(true);
        List<string> rightLines = bLeftSide ? getCurrentLines(false) : sideLines;
        refreshComparison(leftLines, rightLines);
        updateDirtyStatus();
    }

    private void refreshComparison(List<string> leftLines, List<string> rightLines)
    {
        List<CompareLine> rows = DifferenceEngine.Compare(leftLines.ToArray(), rightLines.ToArray());
        mCompareLines.Clear();
        foreach (CompareLine row in rows)
        {
            mCompareLines.Add(row);
        }

        mDifferenceRows = Enumerable.Range(0, mCompareLines.Count)
            .Where(rowIndex => mCompareLines[rowIndex].Change != ELineChange.Same)
            .ToList();
        mCurrentDifference = -1;
        updateSummary();
    }

    private List<string> getCurrentLines(bool bLeftSide)
    {
        List<string> lines = new List<string>();
        foreach (CompareLine row in mCompareLines)
        {
            int lineNumber = bLeftSide ? row.LeftLineNumber : row.RightLineNumber;
            string lineText = bLeftSide ? row.LeftText : row.RightText;
            if (lineNumber != 0 || !string.IsNullOrEmpty(lineText))
            {
                lines.Add(lineText);
            }
        }

        return lines;
    }

    private void navigateDifference(bool bForward)
    {
        if (mDifferenceRows.Count == 0)
        {
            StatusText.Text = "탐색할 차이가 없습니다. 먼저 두 파일을 비교하세요.";
            return;
        }

        if (bForward)
        {
            mCurrentDifference = (mCurrentDifference + 1) % mDifferenceRows.Count;
        }
        else
        {
            mCurrentDifference--;
            if (mCurrentDifference < 0)
            {
                mCurrentDifference = mDifferenceRows.Count - 1;
            }
        }

        int rowIndex = mDifferenceRows[mCurrentDifference];
        CompareGrid.SelectedIndex = rowIndex;
        CompareGrid.ScrollIntoView(CompareGrid.Items[rowIndex]);
        DifferenceSummaryText.Text = string.Format("차이 {0} / {1}", mCurrentDifference + 1, mDifferenceRows.Count);
    }

    private void updateSummary()
    {
        int addedCount = mCompareLines.Count(line => line.Change == ELineChange.Added);
        int removedCount = mCompareLines.Count(line => line.Change == ELineChange.Removed);
        int modifiedCount = mCompareLines.Count(line => line.Change == ELineChange.Modified);
        DifferenceSummaryText.Text = string.Format("추가 {0} · 삭제 {1} · 변경 {2}", addedCount, removedCount, modifiedCount);
    }

    private void updateDirtyStatus()
    {
        mbLeftDirty = !mbGitWorkspaceMode && mLeftSnapshot != null && !getCurrentLines(true).SequenceEqual(mLeftSnapshot.Lines);
        mbRightDirty = mRightSnapshot != null && !getCurrentLines(false).SequenceEqual(mRightSnapshot.Lines);
        if (mbLeftDirty || mbRightDirty)
        {
            StatusText.Text = "수정된 내용이 있습니다 · Ctrl+S를 눌러 저장하세요.";
        }
        else if (mDifferenceRows.Count == 0)
        {
            StatusText.Text = "두 파일의 내용이 같습니다.";
        }
        else
        {
            StatusText.Text = "비교 완료 · F7 / Shift+F7로 차이를 탐색하세요.";
        }
    }

    private void updatePathLabels()
    {
        LeftPathText.Text = string.IsNullOrEmpty(mLeftPath) ? "파일을 선택하세요" : mLeftPath;
        RightPathText.Text = string.IsNullOrEmpty(mRightPath) ? "파일을 선택하세요" : mRightPath;
    }

    private void configureWatchers()
    {
        disposeWatchers();
        if (!mbGitWorkspaceMode && mLeftSnapshot != null && !string.IsNullOrEmpty(mLeftPath))
        {
            mLeftWatcher = createWatcher(mLeftPath, true);
        }

        if (mRightSnapshot != null && !string.IsNullOrEmpty(mRightPath) && (mbGitWorkspaceMode || !arePathsTheSame()))
        {
            mRightWatcher = createWatcher(mRightPath, false);
        }
    }

    private FileSystemWatcher createWatcher(string filePath, bool bLeftSide)
    {
        string? directoryPath = Path.GetDirectoryName(filePath);
        if (string.IsNullOrEmpty(directoryPath))
        {
            directoryPath = Environment.CurrentDirectory;
        }

        FileSystemWatcher watcher = new FileSystemWatcher(directoryPath, Path.GetFileName(filePath));
        watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName;
        watcher.Changed += (sender, eventArgs) => queueExternalRefresh(bLeftSide);
        watcher.Created += (sender, eventArgs) => queueExternalRefresh(bLeftSide);
        watcher.Deleted += (sender, eventArgs) => queueExternalRefresh(bLeftSide);
        watcher.Renamed += (sender, eventArgs) => queueExternalRefresh(bLeftSide);
        watcher.Error += (sender, eventArgs) => queueExternalRefresh(bLeftSide);
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    private void queueExternalRefresh(bool bLeftSide)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (bLeftSide)
            {
                mbLeftExternalRefreshPending = true;
                if (arePathsTheSame())
                {
                    mbRightExternalRefreshPending = true;
                }
            }
            else
            {
                mbRightExternalRefreshPending = true;
            }

            mExternalChangeTimer.Stop();
            mExternalChangeTimer.Start();
        }), DispatcherPriority.Background);
    }

    private void disposeWatchers()
    {
        if (mLeftWatcher != null)
        {
            mLeftWatcher.EnableRaisingEvents = false;
            mLeftWatcher.Dispose();
            mLeftWatcher = null;
        }

        if (mRightWatcher != null)
        {
            mRightWatcher.EnableRaisingEvents = false;
            mRightWatcher.Dispose();
            mRightWatcher = null;
        }
    }

    private bool confirmDiscardChanges()
    {
        commitGridEdit();
        updateDirtyStatus();
        if (!mbLeftDirty && !mbRightDirty)
        {
            return true;
        }

        MessageBoxResult result = MessageBox.Show(this, "저장하지 않은 편집 내용이 있습니다. 버리고 계속할까요?", "저장되지 않은 변경", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        return result == MessageBoxResult.Yes;
    }

    private bool arePathsTheSame()
    {
        if (string.IsNullOrEmpty(mLeftPath) || string.IsNullOrEmpty(mRightPath))
        {
            return false;
        }

        string fullLeftPath = Path.GetFullPath(mLeftPath);
        string fullRightPath = Path.GetFullPath(mRightPath);
        return string.Equals(fullLeftPath, fullRightPath, StringComparison.OrdinalIgnoreCase);
    }

    private void commitGridEdit()
    {
        CompareGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        CompareGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void showFileError(Exception exception)
    {
        StatusText.Text = "파일을 읽거나 저장하지 못했습니다.";
        MessageBox.Show(this, exception.Message, "파일 오류", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void copySelectedRows()
    {
        if (CompareGrid.SelectedItems.Count == 0)
        {
            return;
        }

        List<string> selectedLines = new List<string>();
        foreach (CompareLine line in CompareGrid.SelectedItems)
        {
            selectedLines.Add(string.Format("{0}\t{1}\t{2}\t{3}", line.LeftLineNumber, line.LeftText, line.RightLineNumber, line.RightText));
        }

        Clipboard.SetText(string.Join(Environment.NewLine, selectedLines));
    }

    private void selectAllRows()
    {
        CompareGrid.SelectAll();
    }

    private void executeCopyCommand(object sender, ExecutedRoutedEventArgs eventArgs)
    {
        copySelectedRows();
    }

    private void executeSelectAllCommand(object sender, ExecutedRoutedEventArgs eventArgs)
    {
        selectAllRows();
    }

    private void handleShortcut(object sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            saveFiles();
            eventArgs.Handled = true;
        }
        else if (eventArgs.Key == Key.F5)
        {
            compareFiles();
            eventArgs.Handled = true;
        }
        else if (eventArgs.Key == Key.F7 && Keyboard.Modifiers == ModifierKeys.Shift)
        {
            navigateDifference(false);
            eventArgs.Handled = true;
        }
        else if (eventArgs.Key == Key.F7)
        {
            navigateDifference(true);
            eventArgs.Handled = true;
        }
    }
}
