using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Controls;
using Microsoft.Win32;

namespace DuckTrace
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<TraceDiagnostic> mDiagnostics = new ObservableCollection<TraceDiagnostic>();
        private readonly ICollectionView mDiagnosticView;
        private CancellationTokenSource? mAnalysisCancellationOrNull;
        private CancellationTokenSource? mGitCancellationOrNull;
        private CancellationTokenSource? mDiffCancellationOrNull;
        private GitHistory? mHistoryOrNull;
        private string mProjectPath = string.Empty;
        private string mSarif = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
            mDiagnosticView = CollectionViewSource.GetDefaultView(mDiagnostics);
            mDiagnosticView.Filter = matchesFilter;
            DiagnosticGrid.ItemsSource = mDiagnosticView;
        }

        private void openProject(object sender, RoutedEventArgs args)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "C# 프로젝트 (*.csproj)|*.csproj";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            mProjectPath = dialog.FileName;
            clearGit();
            ProjectText.Text = mProjectPath;
            mSarif = string.Empty;
            mDiagnostics.Clear();
            DetailText.Clear();
            BuildText.Clear();
            updateCount();
            ExportButton.IsEnabled = false;
            AnalyzeButton.IsEnabled = true;
            StatusText.Text = "프로젝트 선택됨. 분석 버튼을 눌러 빌드를 실행하세요.";
        }

        private async void analyze(object sender, RoutedEventArgs args)
        {
            MessageBoxResult confirmation = MessageBox.Show(
                "분석은 대상 프로젝트의 빌드와 복원을 실행하며 프로젝트 코드가 실행될 수 있습니다. 신뢰하는 프로젝트만 실행하세요.",
                "빌드 실행 확인", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.OK)
            {
                return;
            }

            AnalyzeButton.IsEnabled = false;
            OpenButton.IsEnabled = false;
            CancelButton.IsEnabled = true;
            ExportButton.IsEnabled = false;
            mDiagnostics.Clear();
            mSarif = string.Empty;
            DetailText.Clear();
            clearGit();
            BuildText.Clear();
            updateCount();
            StatusText.Text = "빌드 및 분석 중...";
            CancellationTokenSource cancellation = new CancellationTokenSource();
            mAnalysisCancellationOrNull = cancellation;

            try
            {
                AnalysisResult result = await BuildAnalysisService.Analyze(mProjectPath, cancellation.Token);
                BuildText.Text = result.Output;
                mSarif = result.Sarif;
                foreach (TraceDiagnostic diagnostic in result.Diagnostics)
                {
                    mDiagnostics.Add(diagnostic);
                }

                updateCount();
                ExportButton.IsEnabled = mSarif.Length > 0;
                StatusText.Text = $"진단 {mDiagnostics.Count}개. 빌드 종료 코드: {result.ExitCode}. {result.Notice}";
            }
            catch (OperationCanceledException)
            {
                StatusText.Text = "분석이 취소되었습니다.";
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                               || exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception
                                               || exception is System.Text.Json.JsonException)
            {
                StatusText.Text = $"분석 실패: {exception.Message}";
            }
            finally
            {
                mAnalysisCancellationOrNull = null;
                cancellation.Dispose();
                AnalyzeButton.IsEnabled = mProjectPath.Length > 0;
                OpenButton.IsEnabled = true;
                CancelButton.IsEnabled = false;
            }
        }

        private void cancelAnalysis(object sender, RoutedEventArgs args)
        {
            if (mAnalysisCancellationOrNull != null)
            {
                mAnalysisCancellationOrNull.Cancel();
            }
        }

        private void exportSarif(object sender, RoutedEventArgs args)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "SARIF 파일 (*.sarif)|*.sarif";
            dialog.FileName = "DuckTrace.sarif";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                File.WriteAllText(dialog.FileName, mSarif);
                StatusText.Text = $"SARIF 저장됨: {dialog.FileName}";
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                StatusText.Text = $"SARIF 저장 실패: {exception.Message}";
            }
        }

        private void filterChanged(object sender, TextChangedEventArgs args)
        {
            if (mDiagnosticView != null)
            {
                mDiagnosticView.Refresh();
                updateCount();
            }
        }

        private void updateCount()
        {
            CountText.Text = $"표시 {mDiagnosticView.Cast<object>().Count()} / 전체 {mDiagnostics.Count}";
        }

        private bool matchesFilter(object item)
        {
            TraceDiagnostic diagnostic = (TraceDiagnostic)item;
            string filter = FilterText.Text.Trim();
            return diagnostic.RuleID.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.Level.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.Message.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.FilePath.Contains(filter, StringComparison.OrdinalIgnoreCase);
        }

        private async void diagnosticSelected(object sender, SelectionChangedEventArgs args)
        {
            clearGit();

            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null)
            {
                DetailText.Clear();
                return;
            }

            DetailText.Text = diagnosticOrNull.GetDetails();
            GitText.Text = "Git 이력 조회 중...";
            CancellationTokenSource cancellation = new CancellationTokenSource();
            mGitCancellationOrNull = cancellation;
            try
            {
                GitHistory history = await GitHistoryService.GetHistory(diagnosticOrNull.FilePath, diagnosticOrNull.Line, cancellation.Token);
                if (!cancellation.IsCancellationRequested)
                {
                    mHistoryOrNull = history;
                    GitText.Text = history.Summary;
                    CommitGrid.ItemsSource = history.Commits;
                    if (history.Commits.Count > 0)
                    {
                        CommitGrid.SelectedIndex = 0;
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                               || exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception)
            {
                if (!cancellation.IsCancellationRequested)
                {
                    GitText.Text = $"Git 조회 실패: {exception.Message}";
                }
            }
            finally
            {
                if (mGitCancellationOrNull == cancellation)
                {
                    mGitCancellationOrNull = null;
                }
                cancellation.Dispose();
            }
        }

        private async void commitSelected(object sender, SelectionChangedEventArgs args)
        {
            if (mDiffCancellationOrNull != null)
            {
                mDiffCancellationOrNull.Cancel();
            }
            DiffList.ItemsSource = null;
            GitCommit? commitOrNull = CommitGrid.SelectedItem as GitCommit;
            GitHistory? historyOrNull = mHistoryOrNull;
            if (commitOrNull == null || historyOrNull == null)
            {
                DiffStatusText.Text = "커밋을 선택하면 파일의 변경 내용을 표시합니다.";
                return;
            }

            DiffStatusText.Text = $"{commitOrNull.ShortID}의 파일 diff 조회 중...";
            CancellationTokenSource cancellation = new CancellationTokenSource();
            mDiffCancellationOrNull = cancellation;
            try
            {
                string diff = await GitHistoryService.GetDiff(historyOrNull, commitOrNull, cancellation.Token);
                if (!cancellation.IsCancellationRequested)
                {
                    if (diff.Length == 0)
                    {
                        DiffStatusText.Text = "이 커밋에서 표시할 파일 변경 내용이 없습니다.";
                    }
                    else
                    {
                        List<DiffLine> lines = new List<DiffLine>();
                        using (StringReader reader = new StringReader(diff))
                        {
                            string? lineOrNull;
                            bool bInHunk = false;
                            while ((lineOrNull = reader.ReadLine()) != null)
                            {
                                if (lineOrNull.StartsWith("diff --git ", StringComparison.Ordinal))
                                {
                                    bInHunk = false;
                                }
                                else if (lineOrNull.StartsWith("@@", StringComparison.Ordinal))
                                {
                                    bInHunk = true;
                                }
                                lines.Add(new DiffLine(lineOrNull, bInHunk));
                            }
                        }
                        DiffList.ItemsSource = lines;
                        DiffStatusText.Text = $"{commitOrNull.ShortID} · 선택한 파일의 변경 내용 (초록: 추가, 빨강: 삭제)";
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                               || exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception)
            {
                if (!cancellation.IsCancellationRequested)
                {
                    DiffStatusText.Text = $"Git 조회 실패: {exception.Message}";
                }
            }
            finally
            {
                if (mDiffCancellationOrNull == cancellation)
                {
                    mDiffCancellationOrNull = null;
                }
                cancellation.Dispose();
            }
        }

        private void clearGit()
        {
            if (mGitCancellationOrNull != null)
            {
                mGitCancellationOrNull.Cancel();
            }
            if (mDiffCancellationOrNull != null)
            {
                mDiffCancellationOrNull.Cancel();
            }
            mHistoryOrNull = null;
            CommitGrid.ItemsSource = null;
            DiffList.ItemsSource = null;
            GitText.Text = "진단을 선택하면 해당 파일의 Git 이력을 표시합니다.";
            DiffStatusText.Text = "커밋을 선택하면 파일의 변경 내용을 표시합니다.";
        }
    }
}
