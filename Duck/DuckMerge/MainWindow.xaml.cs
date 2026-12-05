using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace DuckMerge;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<CompareLine> mCompareLines = new ObservableCollection<CompareLine>();
    private string mLeftPath = string.Empty;
    private string mRightPath = string.Empty;
    private List<int> mDifferenceRows = new List<int>();
    private int mCurrentDifference = -1;

    public MainWindow()
    {
        InitializeComponent();
        CompareGrid.ItemsSource = mCompareLines;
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

    private void Compare_Click(object sender, RoutedEventArgs eventArgs)
    {
        compareFiles();
    }

    private void SwapSides_Click(object sender, RoutedEventArgs eventArgs)
    {
        string previousLeftPath = mLeftPath;
        mLeftPath = mRightPath;
        mRightPath = previousLeftPath;
        updatePathLabels();
        compareFiles();
    }

    private void NextDifference_Click(object sender, RoutedEventArgs eventArgs)
    {
        navigateDifference(true);
    }

    private void PreviousDifference_Click(object sender, RoutedEventArgs eventArgs)
    {
        navigateDifference(false);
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
            compareFiles();
        }
    }

    private void compareFiles()
    {
        if (string.IsNullOrEmpty(mLeftPath) || string.IsNullOrEmpty(mRightPath))
        {
            StatusText.Text = "비교할 파일 두 개를 선택하세요.";
            return;
        }

        try
        {
            string[] leftLines = File.ReadAllLines(mLeftPath);
            string[] rightLines = File.ReadAllLines(mRightPath);
            List<CompareLine> rows = DifferenceEngine.Compare(leftLines, rightLines);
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
            StatusText.Text = mDifferenceRows.Count == 0 ? "두 파일의 내용이 같습니다." : "비교 완료 · F7 / Shift+F7로 차이를 탐색하세요.";
        }
        catch (IOException exception)
        {
            showFileError(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            showFileError(exception);
        }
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

    private void updatePathLabels()
    {
        LeftPathText.Text = string.IsNullOrEmpty(mLeftPath) ? "파일을 선택하세요" : mLeftPath;
        RightPathText.Text = string.IsNullOrEmpty(mRightPath) ? "파일을 선택하세요" : mRightPath;
    }

    private void showFileError(Exception exception)
    {
        StatusText.Text = "파일을 읽지 못했습니다.";
        MessageBox.Show(this, exception.Message, "파일 열기 오류", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private void executeCopyCommand(object sender, ExecutedRoutedEventArgs eventArgs)
    {
        copySelectedRows();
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

    private void executeSelectAllCommand(object sender, ExecutedRoutedEventArgs eventArgs)
    {
        selectAllRows();
    }

    private void selectAllRows()
    {
        CompareGrid.SelectAll();
    }

    private void handleShortcut(object sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key == Key.F5)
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



