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
            if (mGitCancellationOrNull != null)
            {
                mGitCancellationOrNull.Cancel();
            }
            ProjectText.Text = mProjectPath;
            mSarif = string.Empty;
            mDiagnostics.Clear();
            DetailText.Clear();
            GitText.Clear();
            BuildText.Clear();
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
            GitText.Clear();
            BuildText.Clear();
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
            }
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
            if (mGitCancellationOrNull != null)
            {
                mGitCancellationOrNull.Cancel();
            }

            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null)
            {
                DetailText.Clear();
                GitText.Clear();
                return;
            }

            DetailText.Text = diagnosticOrNull.GetDetails();
            GitText.Text = "Git 이력 조회 중...";
            CancellationTokenSource cancellation = new CancellationTokenSource();
            mGitCancellationOrNull = cancellation;
            try
            {
                string history = await GitHistoryService.GetHistory(diagnosticOrNull.FilePath, diagnosticOrNull.Line, cancellation.Token);
                if (!cancellation.IsCancellationRequested)
                {
                    GitText.Text = history;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                               || exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception)
            {
                GitText.Text = $"Git 조회 실패: {exception.Message}";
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
    }
}
