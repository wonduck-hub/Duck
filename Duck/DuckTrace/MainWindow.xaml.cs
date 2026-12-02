using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using Microsoft.Win32;

namespace DuckTrace
{
    public partial class MainWindow : Window
    {
        private const string SUPPRESSION_DIRECTORY = ".ducktrace";
        private const int MAX_LISTED_ITEMS = 100;
        private const int TOP_COUNT = 5;
        private const string RECENT_PLACEHOLDER = "최근 프로젝트...";

        private readonly ObservableCollection<TraceDiagnostic> mDiagnostics = new ObservableCollection<TraceDiagnostic>();
        private readonly List<DiagnosticRecord> mRecords = new List<DiagnosticRecord>();
        private readonly List<Suppression> mSuppressions = new List<Suppression>();
        private readonly List<DiagnosticRecord> mActiveRecords = new List<DiagnosticRecord>();
        private readonly List<TraceDiagnostic> mActiveDiagnostics = new List<TraceDiagnostic>();
        private readonly ICollectionView mDiagnosticView;
        private readonly DispatcherTimer mElapsedTimer = new DispatcherTimer();
        private readonly string mSettingsPath = SettingsStore.GetDefaultPath();
        private AppSettings mSettings = new AppSettings();
        private IReadOnlyList<DiagnosticRecord>? mBaselineOrNull;
        private IReadOnlyList<DiagnosticRecord> mResolved = new List<DiagnosticRecord>();
        private DiagnosticComparison? mComparisonOrNull;
        private string mBaselineLabel = string.Empty;
        private CancellationTokenSource? mOperationCancellationOrNull;
        private CancellationTokenSource? mGitCancellationOrNull;
        private CancellationTokenSource? mDiffCancellationOrNull;
        private FileSystemWatcher? mWatcherOrNull;
        private GitHistory? mHistoryOrNull;
        private DateTime mBusyStart;
        private string mProjectPath = string.Empty;
        private string mSarif = string.Empty;
        private bool mbBusy;
        private bool mbAnalyzed;
        private bool mbUpdatingRecentList;

        public MainWindow()
        {
            InitializeComponent();
            mDiagnosticView = CollectionViewSource.GetDefaultView(mDiagnostics);
            mDiagnosticView.Filter = matchesFilter;
            DiagnosticGrid.ItemsSource = mDiagnosticView;

            mElapsedTimer.Interval = TimeSpan.FromSeconds(1);
            mElapsedTimer.Tick += elapsedTick;

            loadSettings();
            applyWindowBounds();
            DarkModeToggle.IsChecked = mSettings.IsDarkMode;
            refreshRecentList();
        }

        private void loadSettings()
        {
            try
            {
                mSettings = SettingsStore.Load(mSettingsPath);
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                mSettings = new AppSettings();
                StatusText.Text = $"설정을 읽지 못해 기본값을 사용합니다: {exception.Message}";
            }
        }

        // 저장된 위치가 현재 모니터 밖이면 무시해 창이 화면 밖에 뜨는 문제를 막는다.
        private void applyWindowBounds()
        {
            if (!mSettings.HasWindowBounds)
            {
                return;
            }

            double width = Math.Max(mSettings.Width, MinWidth);
            double height = Math.Max(mSettings.Height, MinHeight);
            Rect bounds = new Rect(mSettings.Left, mSettings.Top, width, height);
            Rect screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
            Rect visible = Rect.Intersect(bounds, screen);
            bool bTitleReachable = bounds.Top >= screen.Top && bounds.Top < screen.Bottom - 50;
            if (visible.IsEmpty || visible.Width < 200 || visible.Height < 100 || !bTitleReachable)
            {
                return;
            }

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = bounds.Left;
            Top = bounds.Top;
            Width = width;
            Height = height;
            if (mSettings.IsMaximized)
            {
                WindowState = WindowState.Maximized;
            }
        }

        private void windowClosing(object? sender, CancelEventArgs args)
        {
            if (mOperationCancellationOrNull != null)
            {
                mOperationCancellationOrNull.Cancel();
            }
            stopWatcher();

            Rect bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            mSettings.HasWindowBounds = true;
            mSettings.Left = bounds.Left;
            mSettings.Top = bounds.Top;
            mSettings.Width = bounds.Width;
            mSettings.Height = bounds.Height;
            mSettings.IsMaximized = WindowState == WindowState.Maximized;
            try
            {
                SettingsStore.Save(mSettingsPath, mSettings);
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                Debug.WriteLine($"설정 저장 실패: {exception.Message}");
            }
        }

        private void themeChanged(object sender, RoutedEventArgs args)
        {
            bool bDark = DarkModeToggle.IsChecked == true;
            mSettings.IsDarkMode = bDark;
            ThemeMode = bDark ? ThemeMode.Dark : ThemeMode.None;
        }

        private void windowKeyDown(object sender, System.Windows.Input.KeyEventArgs args)
        {
            if (args.Key == System.Windows.Input.Key.F5 && AnalyzeButton.IsEnabled)
            {
                args.Handled = true;
                analyze(sender, args);
            }
            else if (args.Key == System.Windows.Input.Key.Escape && mbBusy)
            {
                args.Handled = true;
                cancelOperation(sender, args);
            }
            else if (args.Key == System.Windows.Input.Key.O
                && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control && OpenButton.IsEnabled)
            {
                args.Handled = true;
                openProject(sender, args);
            }
        }

        private void projectDropped(object sender, DragEventArgs args)
        {
            if (mbBusy || !args.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }

            string[]? pathsOrNull = args.Data.GetData(DataFormats.FileDrop) as string[];
            if (pathsOrNull == null || pathsOrNull.Length == 0)
            {
                return;
            }

            string path = pathsOrNull[0];
            if (Directory.Exists(path))
            {
                string[] projects = Directory.GetFiles(path, "*.csproj", SearchOption.TopDirectoryOnly);
                if (projects.Length != 1)
                {
                    StatusText.Text = projects.Length == 0
                        ? "폴더 바로 아래에 .csproj 파일이 없습니다."
                        : "폴더에 .csproj가 여러 개 있습니다. 파일을 직접 끌어다 놓으세요.";
                    return;
                }
                path = projects[0];
            }

            if (!path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            {
                StatusText.Text = "C# 프로젝트(.csproj) 파일이나 폴더만 열 수 있습니다.";
                return;
            }
            setProject(path);
        }

        private void openProject(object sender, RoutedEventArgs args)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "C# 프로젝트 (*.csproj)|*.csproj";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            setProject(dialog.FileName);
        }

        private void recentSelected(object sender, SelectionChangedEventArgs args)
        {
            if (mbUpdatingRecentList || mbBusy || RecentCombo.SelectedIndex <= 0)
            {
                return;
            }

            string? pathOrNull = RecentCombo.SelectedItem as string;
            if (pathOrNull == null)
            {
                return;
            }

            if (!File.Exists(pathOrNull))
            {
                mSettings.RecentProjects.RemoveAll(path => string.Equals(path, pathOrNull, StringComparison.OrdinalIgnoreCase));
                refreshRecentList();
                StatusText.Text = $"프로젝트 파일이 없어 목록에서 제거했습니다: {pathOrNull}";
                return;
            }
            setProject(pathOrNull);
        }

        private void refreshRecentList()
        {
            mbUpdatingRecentList = true;
            RecentCombo.Items.Clear();
            RecentCombo.Items.Add(RECENT_PLACEHOLDER);
            foreach (string path in mSettings.RecentProjects)
            {
                RecentCombo.Items.Add(path);
            }
            RecentCombo.SelectedIndex = 0;
            mbUpdatingRecentList = false;
        }

        private void setProject(string projectPath)
        {
            mProjectPath = projectPath;
            mBaselineOrNull = null;
            mBaselineLabel = string.Empty;
            clearDiagnostics();
            ProjectText.Text = mProjectPath;
            loadSuppressions();
            startWatcher();
            mSettings.AddRecentProject(projectPath);
            refreshRecentList();
            updateButtons();
            StatusText.Text = "프로젝트 선택됨. 분석 버튼을 눌러 빌드를 실행하세요.";
        }

        private void clearDiagnostics()
        {
            mDiagnostics.Clear();
            mRecords.Clear();
            mActiveRecords.Clear();
            mActiveDiagnostics.Clear();
            mResolved = new List<DiagnosticRecord>();
            mComparisonOrNull = null;
            mSarif = string.Empty;
            mbAnalyzed = false;
            DetailText.Clear();
            BuildText.Clear();
            ChangeNoticeText.Visibility = Visibility.Collapsed;
            clearGit();
            refreshStatuses();
        }

        private bool confirmBuild(string action)
        {
            MessageBoxResult confirmation = MessageBox.Show(
                $"{action}은(는) 대상 프로젝트의 빌드와 복원을 실행하며 프로젝트 코드가 실행될 수 있습니다. 신뢰하는 프로젝트만 실행하세요.",
                "빌드 실행 확인", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            return confirmation == MessageBoxResult.OK;
        }

        private CancellationTokenSource beginBusy(string message)
        {
            mbBusy = true;
            CancellationTokenSource cancellation = new CancellationTokenSource();
            mOperationCancellationOrNull = cancellation;
            StatusText.Text = message;
            mBusyStart = DateTime.Now;
            ElapsedText.Text = "경과 0초";
            ProgressPanel.Visibility = Visibility.Visible;
            mElapsedTimer.Start();
            updateButtons();
            return cancellation;
        }

        private void endBusy(CancellationTokenSource cancellation)
        {
            mbBusy = false;
            mOperationCancellationOrNull = null;
            cancellation.Dispose();
            mElapsedTimer.Stop();
            ProgressPanel.Visibility = Visibility.Collapsed;
            updateButtons();
        }

        private void elapsedTick(object? sender, EventArgs args)
        {
            ElapsedText.Text = $"경과 {(int)(DateTime.Now - mBusyStart).TotalSeconds}초";
        }

        private async void analyze(object sender, RoutedEventArgs args)
        {
            if (!confirmBuild("분석"))
            {
                return;
            }

            clearDiagnostics();
            CancellationTokenSource cancellation = beginBusy("빌드 및 분석 중...");
            try
            {
                AnalysisResult result = await BuildAnalysisService.Analyze(mProjectPath, cancellation.Token);
                BuildText.Text = result.Output;
                mSarif = result.Sarif;
                string projectDirectory = getProjectDirectory();
                IReadOnlyList<DiagnosticRecord> records = await Task.Run(() => DiagnosticFingerprint.CreateRecords(result.Diagnostics, projectDirectory));
                foreach (TraceDiagnostic diagnostic in result.Diagnostics)
                {
                    mDiagnostics.Add(diagnostic);
                }
                mRecords.AddRange(records);
                mbAnalyzed = mSarif.Length > 0;
                applySuppressions();
                StatusText.Text = $"진단 {mDiagnostics.Count}개. 빌드 종료 코드: {result.ExitCode}. {result.Notice}";
            }
            catch (OperationCanceledException)
            {
                StatusText.Text = "분석이 취소되었습니다.";
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"분석 실패: {exception.Message}";
            }
            finally
            {
                endBusy(cancellation);
            }
        }

        private void cancelOperation(object sender, RoutedEventArgs args)
        {
            if (mOperationCancellationOrNull != null)
            {
                mOperationCancellationOrNull.Cancel();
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

        private void exportReport(object sender, RoutedEventArgs args)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Markdown 리포트 (*.md)|*.md";
            dialog.FileName = "DuckTrace-report.md";
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                IReadOnlyList<EDiagnosticStatus>? statusesOrNull = mComparisonOrNull != null ? mComparisonOrNull.Statuses : null;
                IReadOnlyList<DiagnosticRecord>? resolvedOrNull = mComparisonOrNull != null ? mResolved : null;
                int suppressedCount = mDiagnostics.Count(diagnostic => diagnostic.IsSuppressed);
                string report = ReportWriter.CreateMarkdown(Path.GetFileNameWithoutExtension(mProjectPath), mActiveRecords,
                    statusesOrNull, resolvedOrNull, suppressedCount);
                File.WriteAllText(dialog.FileName, report);
                StatusText.Text = $"리포트 저장됨: {dialog.FileName}";
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                StatusText.Text = $"리포트 저장 실패: {exception.Message}";
            }
        }

        private void saveBaseline(object sender, RoutedEventArgs args)
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "베이스라인 (*.json)|*.json";
            dialog.FileName = "baseline.json";
            string directory = Path.Combine(getProjectDirectory(), SUPPRESSION_DIRECTORY);
            if (Directory.Exists(directory))
            {
                dialog.InitialDirectory = directory;
            }
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                BaselineStore.Save(dialog.FileName, mRecords);
                StatusText.Text = $"베이스라인 {mRecords.Count}개를 저장했습니다: {dialog.FileName}";
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"베이스라인 저장 실패: {exception.Message}";
            }
        }

        private void loadBaseline(object sender, RoutedEventArgs args)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "베이스라인 (*.json)|*.json";
            string directory = Path.Combine(getProjectDirectory(), SUPPRESSION_DIRECTORY);
            if (Directory.Exists(directory))
            {
                dialog.InitialDirectory = directory;
            }
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                mBaselineOrNull = BaselineStore.Load(dialog.FileName);
                mBaselineLabel = $"베이스라인 {Path.GetFileName(dialog.FileName)}";
                refreshStatuses();
                StatusText.Text = $"{mBaselineLabel}과 비교: 신규 {getNewCount()}개 / 해결됨 {mResolved.Count}개";
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"베이스라인 불러오기 실패: {exception.Message}";
            }
        }

        private async void compareWithGit(object sender, RoutedEventArgs args)
        {
            string revision = GitRefText.Text.Trim();
            if (revision.Length == 0)
            {
                StatusText.Text = "Git 기준(브랜치, 태그 또는 커밋)을 입력하세요.";
                return;
            }
            if (!confirmBuild($"'{revision}' 기준 분석"))
            {
                return;
            }

            CancellationTokenSource cancellation = beginBusy($"'{revision}'을(를) 임시 작업 폴더에서 빌드 및 분석 중...");
            try
            {
                RevisionAnalysis analysis = await RevisionAnalysisService.Analyze(mProjectPath, revision, cancellation.Token);
                if (!analysis.IsCompleted)
                {
                    StatusText.Text = $"기준 분석을 완료하지 못했습니다: {analysis.Notice}";
                    return;
                }

                mBaselineOrNull = analysis.Records;
                mBaselineLabel = $"Git {revision}";
                refreshStatuses();
                StatusText.Text = $"{mBaselineLabel}과 비교: 신규 {getNewCount()}개 / 해결됨 {mResolved.Count}개";
                DetailTabs.SelectedItem = ComparisonTab;
            }
            catch (OperationCanceledException)
            {
                StatusText.Text = "비교가 취소되었습니다.";
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"비교 실패: {exception.Message}";
            }
            finally
            {
                endBusy(cancellation);
            }
        }

        private void clearComparison(object sender, RoutedEventArgs args)
        {
            mBaselineOrNull = null;
            mBaselineLabel = string.Empty;
            NewOnlyCheck.IsChecked = false;
            refreshStatuses();
            StatusText.Text = "비교를 해제했습니다.";
        }

        private async void findOrigin(object sender, RoutedEventArgs args)
        {
            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null || !OriginButton.IsEnabled)
            {
                return;
            }
            if (!confirmBuild("도입 커밋 탐색"))
            {
                return;
            }

            DetailTabs.SelectedItem = OriginTab;
            OriginText.Text = "도입 커밋을 찾는 중입니다...";
            CancellationTokenSource cancellation = beginBusy("도입 커밋 탐색 중...");
            Progress<string> progress = new Progress<string>(message =>
            {
                StatusText.Text = message;
                OriginText.Text = message;
            });
            try
            {
                OriginResult result = await ViolationOriginService.Find(mProjectPath, diagnosticOrNull, progress, cancellation.Token);
                OriginText.Text = result.Summary;
                StatusText.Text = result.CommitOrNull != null
                    ? $"도입 커밋 후보: {result.CommitOrNull.ShortID} (빌드 {result.BuildCount}회)"
                    : "도입 커밋을 찾지 못했습니다.";
            }
            catch (OperationCanceledException)
            {
                OriginText.Text = "탐색이 취소되었습니다.";
                StatusText.Text = "탐색이 취소되었습니다.";
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                OriginText.Text = $"탐색 실패: {exception.Message}";
                StatusText.Text = "도입 커밋 탐색에 실패했습니다.";
            }
            finally
            {
                endBusy(cancellation);
            }
        }

        private void suppressSelected(object sender, RoutedEventArgs args)
        {
            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null || !SuppressButton.IsEnabled)
            {
                return;
            }

            int index = mDiagnostics.IndexOf(diagnosticOrNull);
            if (index < 0 || index >= mRecords.Count)
            {
                return;
            }

            DiagnosticRecord record = mRecords[index];
            SuppressDialog dialog = new SuppressDialog($"{record.RuleID}  {record.RelativePath}:{record.Line}{Environment.NewLine}"
                + "같은 파일에서 줄 내용이 같은 동일 규칙 위반은 함께 억제됩니다.");
            dialog.Owner = this;
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            mSuppressions.Add(SuppressionStore.Create(record, dialog.Reason, dialog.OwnerName, dialog.Expires));
            if (saveSuppressions())
            {
                applySuppressions();
                StatusText.Text = $"억제했습니다: {record.RuleID} {record.RelativePath}:{record.Line}";
            }
        }

        private void unsuppressSelected(object sender, RoutedEventArgs args)
        {
            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null || !UnsuppressButton.IsEnabled)
            {
                return;
            }

            int index = mDiagnostics.IndexOf(diagnosticOrNull);
            if (index < 0 || index >= mRecords.Count)
            {
                return;
            }

            string fingerprint = mRecords[index].Fingerprint;
            mSuppressions.RemoveAll(suppression => suppression.Fingerprint == fingerprint);
            if (saveSuppressions())
            {
                applySuppressions();
                StatusText.Text = "억제를 해제했습니다.";
            }
        }

        private async void openInVisualStudio(object sender, RoutedEventArgs args)
        {
            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null || diagnosticOrNull.FilePath.Length == 0)
            {
                return;
            }

            try
            {
                StatusText.Text = await EditorLauncher.OpenInVisualStudio(diagnosticOrNull.FilePath, CancellationToken.None);
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"Visual Studio 실행 실패: {exception.Message}";
            }
        }

        private void openInVSCode(object sender, RoutedEventArgs args)
        {
            TraceDiagnostic? diagnosticOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            if (diagnosticOrNull == null || diagnosticOrNull.FilePath.Length == 0)
            {
                return;
            }

            try
            {
                StatusText.Text = EditorLauncher.OpenInVSCode(diagnosticOrNull.FilePath, diagnosticOrNull.Line);
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"VS Code 실행 실패: {exception.Message}";
            }
        }

        private string getSuppressionPath()
        {
            return Path.Combine(getProjectDirectory(), SUPPRESSION_DIRECTORY, "suppressions.json");
        }

        private string getProjectDirectory()
        {
            string? directoryOrNull = Path.GetDirectoryName(mProjectPath);
            Debug.Assert(directoryOrNull != null, "프로젝트 경로에는 디렉터리가 있어야 합니다.");
            return directoryOrNull == null ? string.Empty : directoryOrNull;
        }

        private void loadSuppressions()
        {
            mSuppressions.Clear();
            try
            {
                mSuppressions.AddRange(SuppressionStore.Load(getSuppressionPath()));
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"억제 파일을 읽지 못했습니다: {exception.Message}";
            }
        }

        private bool saveSuppressions()
        {
            try
            {
                SuppressionStore.Save(getSuppressionPath(), mSuppressions);
                return true;
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"억제 파일 저장 실패: {exception.Message}";
                return false;
            }
        }

        private void applySuppressions()
        {
            DateTime today = DateTime.Today;
            for (int index = 0; index < mDiagnostics.Count && index < mRecords.Count; ++index)
            {
                ESuppressionState state = SuppressionStore.Evaluate(mRecords[index], mSuppressions, today);
                mDiagnostics[index].IsSuppressed = state == ESuppressionState.Active;
                mDiagnostics[index].IsSuppressionExpired = state == ESuppressionState.Expired;
            }
            refreshStatuses();
        }

        // 억제되지 않은 진단만 기준과 비교하고, 상태 열과 요약을 다시 계산한다.
        private void refreshStatuses()
        {
            mActiveRecords.Clear();
            mActiveDiagnostics.Clear();
            for (int index = 0; index < mDiagnostics.Count && index < mRecords.Count; ++index)
            {
                if (!mDiagnostics[index].IsSuppressed)
                {
                    mActiveRecords.Add(mRecords[index]);
                    mActiveDiagnostics.Add(mDiagnostics[index]);
                }
            }

            mComparisonOrNull = null;
            mResolved = new List<DiagnosticRecord>();
            if (mBaselineOrNull != null)
            {
                mComparisonOrNull = DiagnosticComparison.Compare(mBaselineOrNull, mActiveRecords);
                mResolved = mComparisonOrNull.Resolved;
            }

            int activeIndex = 0;
            foreach (TraceDiagnostic diagnostic in mDiagnostics)
            {
                diagnostic.IsNew = false;
                if (diagnostic.IsSuppressed)
                {
                    diagnostic.Status = "억제됨";
                    continue;
                }

                string status = string.Empty;
                if (mComparisonOrNull != null)
                {
                    diagnostic.IsNew = mComparisonOrNull.Statuses[activeIndex] == EDiagnosticStatus.New;
                    status = diagnostic.IsNew ? "신규" : "기존";
                }
                if (diagnostic.IsSuppressionExpired)
                {
                    status = status.Length > 0 ? status + " (억제 만료)" : "억제 만료";
                }
                diagnostic.Status = status;
                ++activeIndex;
            }

            updateComparisonText();
            refreshView();
        }

        private int getNewCount()
        {
            return mComparisonOrNull != null ? mComparisonOrNull.NewCount : 0;
        }

        private void refreshView()
        {
            mDiagnosticView.Refresh();
            DiagnosticGrid.Items.Refresh();
            updateCount();
            updateDashboard();
            updateButtons();
        }

        private void updateComparisonText()
        {
            if (mComparisonOrNull == null)
            {
                ComparisonText.Text = "베이스라인을 불러오거나 Git 기준과 비교하면 새로 생긴 위반과 해결된 위반을 표시합니다.";
                return;
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine($"기준: {mBaselineLabel}");
            text.AppendLine($"신규 {mComparisonOrNull.NewCount}개 / 기존 {mComparisonOrNull.ExistingCount}개 / 해결됨 {mResolved.Count}개");
            text.AppendLine();
            text.AppendLine("[신규 위반]");
            int listed = 0;
            for (int index = 0; index < mActiveRecords.Count && listed < MAX_LISTED_ITEMS; ++index)
            {
                if (mComparisonOrNull.Statuses[index] == EDiagnosticStatus.New)
                {
                    DiagnosticRecord record = mActiveRecords[index];
                    text.AppendLine($"  {record.RuleID} [{record.Level}] {record.RelativePath}:{record.Line} {record.Message}");
                    ++listed;
                }
            }
            if (listed == 0)
            {
                text.AppendLine("  없음");
            }

            text.AppendLine();
            text.AppendLine("[해결된 위반]");
            for (int index = 0; index < mResolved.Count && index < MAX_LISTED_ITEMS; ++index)
            {
                DiagnosticRecord record = mResolved[index];
                text.AppendLine($"  {record.RuleID} [{record.Level}] {record.RelativePath}:{record.Line} {record.Message}");
            }
            if (mResolved.Count == 0)
            {
                text.AppendLine("  없음");
            }
            else if (mResolved.Count > MAX_LISTED_ITEMS)
            {
                text.AppendLine($"  ... 외 {mResolved.Count - MAX_LISTED_ITEMS}개");
            }
            ComparisonText.Text = text.ToString();
        }

        private void updateDashboard()
        {
            if (!mbAnalyzed)
            {
                DashboardText.Text = "분석 후 요약이 표시됩니다.";
                return;
            }

            int errorCount = mActiveRecords.Count(record => string.Equals(record.Level, "error", StringComparison.OrdinalIgnoreCase));
            int warningCount = mActiveRecords.Count(record => string.Equals(record.Level, "warning", StringComparison.OrdinalIgnoreCase));
            int suppressedCount = mDiagnostics.Count(diagnostic => diagnostic.IsSuppressed);
            StringBuilder text = new StringBuilder();
            text.AppendLine($"진단 {mActiveRecords.Count}개 (오류 {errorCount} / 경고 {warningCount} / 기타 {mActiveRecords.Count - errorCount - warningCount}), 억제 {suppressedCount}개");
            if (mComparisonOrNull != null)
            {
                text.AppendLine($"비교({mBaselineLabel}): 신규 {mComparisonOrNull.NewCount} / 기존 {mComparisonOrNull.ExistingCount} / 해결됨 {mResolved.Count}");
            }
            appendTop(text, "핫스팟 파일", mActiveRecords.GroupBy(record => record.RelativePath));
            appendTop(text, "다발 규칙", mActiveRecords.GroupBy(record => record.RuleID));
            DashboardText.Text = text.ToString().TrimEnd();
        }

        private static void appendTop(StringBuilder text, string title, IEnumerable<IGrouping<string, DiagnosticRecord>> groups)
        {
            IEnumerable<string> top = groups
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Take(TOP_COUNT)
                .Select(group => $"{(group.Key.Length > 0 ? group.Key : "(위치 없음)")} ({group.Count()})");
            string joined = string.Join(", ", top);
            if (joined.Length > 0)
            {
                text.AppendLine($"{title}: {joined}");
            }
        }

        private void updateButtons()
        {
            TraceDiagnostic? selectedOrNull = DiagnosticGrid.SelectedItem as TraceDiagnostic;
            bool bHasProject = mProjectPath.Length > 0;
            bool bHasSelection = selectedOrNull != null;
            bool bHasLocation = selectedOrNull != null && selectedOrNull.FilePath.Length > 0;
            bool bHasSuppression = false;
            if (selectedOrNull != null)
            {
                int index = mDiagnostics.IndexOf(selectedOrNull);
                if (index >= 0 && index < mRecords.Count)
                {
                    string fingerprint = mRecords[index].Fingerprint;
                    bHasSuppression = mSuppressions.Any(suppression => suppression.Fingerprint == fingerprint);
                }
            }

            OpenButton.IsEnabled = !mbBusy;
            RecentCombo.IsEnabled = !mbBusy;
            AnalyzeButton.IsEnabled = bHasProject && !mbBusy;
            CancelButton.IsEnabled = mbBusy;
            ExportButton.IsEnabled = !mbBusy && mSarif.Length > 0;
            ReportButton.IsEnabled = !mbBusy && mbAnalyzed;
            BaselineSaveButton.IsEnabled = !mbBusy && mbAnalyzed;
            BaselineLoadButton.IsEnabled = !mbBusy && mbAnalyzed;
            CompareButton.IsEnabled = !mbBusy && mbAnalyzed;
            ClearComparisonButton.IsEnabled = !mbBusy && mBaselineOrNull != null;
            NewOnlyCheck.IsEnabled = mBaselineOrNull != null;
            OriginButton.IsEnabled = !mbBusy && bHasLocation && selectedOrNull != null && selectedOrNull.Line > 0;
            SuppressButton.IsEnabled = !mbBusy && bHasSelection && selectedOrNull != null && !selectedOrNull.IsSuppressed;
            UnsuppressButton.IsEnabled = !mbBusy && bHasSuppression;
            VisualStudioButton.IsEnabled = bHasLocation;
            VSCodeButton.IsEnabled = bHasLocation;
        }

        private void startWatcher()
        {
            stopWatcher();
            try
            {
                FileSystemWatcher watcher = new FileSystemWatcher(getProjectDirectory(), "*.cs");
                watcher.IncludeSubdirectories = true;
                watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
                watcher.Changed += sourceChanged;
                watcher.Created += sourceChanged;
                watcher.Deleted += sourceChanged;
                watcher.Renamed += sourceChanged;
                watcher.EnableRaisingEvents = true;
                mWatcherOrNull = watcher;
            }
            catch (Exception exception) when (isExpectedFailure(exception))
            {
                StatusText.Text = $"파일 변경 감시를 시작하지 못했습니다: {exception.Message}";
            }
        }

        private void stopWatcher()
        {
            if (mWatcherOrNull != null)
            {
                mWatcherOrNull.Dispose();
                mWatcherOrNull = null;
            }
        }

        private void sourceChanged(object sender, FileSystemEventArgs args)
        {
            string separator = Path.DirectorySeparatorChar.ToString();
            if (args.FullPath.Contains(separator + "obj" + separator, StringComparison.OrdinalIgnoreCase)
                || args.FullPath.Contains(separator + "bin" + separator, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (mbAnalyzed && !mbBusy)
                {
                    ChangeNoticeText.Visibility = Visibility.Visible;
                }
            }));
        }

        private void filterChanged(object sender, TextChangedEventArgs args)
        {
            if (mDiagnosticView != null)
            {
                mDiagnosticView.Refresh();
                updateCount();
            }
        }

        private void filterOptionChanged(object sender, RoutedEventArgs args)
        {
            if (mDiagnosticView != null)
            {
                mDiagnosticView.Refresh();
                updateCount();
            }
        }

        private void groupChanged(object sender, SelectionChangedEventArgs args)
        {
            if (mDiagnosticView == null)
            {
                return;
            }

            mDiagnosticView.GroupDescriptions.Clear();
            ComboBoxItem? itemOrNull = GroupCombo.SelectedItem as ComboBoxItem;
            string property = itemOrNull != null && itemOrNull.Tag is string tag ? tag : string.Empty;
            if (property.Length > 0)
            {
                mDiagnosticView.GroupDescriptions.Add(new PropertyGroupDescription(property));
            }
        }

        private void updateCount()
        {
            CountText.Text = $"표시 {mDiagnosticView.Cast<object>().Count()} / 전체 {mDiagnostics.Count}";
        }

        private bool matchesFilter(object item)
        {
            TraceDiagnostic diagnostic = (TraceDiagnostic)item;
            if (diagnostic.IsSuppressed && ShowSuppressedCheck.IsChecked != true)
            {
                return false;
            }
            if (NewOnlyCheck.IsChecked == true && mBaselineOrNull != null && !diagnostic.IsNew)
            {
                return false;
            }

            ComboBoxItem? levelItemOrNull = LevelCombo.SelectedItem as ComboBoxItem;
            string level = levelItemOrNull != null && levelItemOrNull.Tag is string levelTag ? levelTag : string.Empty;
            if (level.Length > 0 && !string.Equals(diagnostic.Level, level, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string filter = FilterText.Text.Trim();
            return diagnostic.RuleID.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.Level.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.Message.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.Status.Contains(filter, StringComparison.OrdinalIgnoreCase)
                || diagnostic.FilePath.Contains(filter, StringComparison.OrdinalIgnoreCase);
        }

        private async void diagnosticSelected(object sender, SelectionChangedEventArgs args)
        {
            clearGit();
            updateButtons();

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

        private static bool isExpectedFailure(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException
                || exception is InvalidOperationException || exception is System.ComponentModel.Win32Exception
                || exception is JsonException || exception is ArgumentException;
        }
    }
}
