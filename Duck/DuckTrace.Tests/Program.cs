using System.Security;
using DuckTrace;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("DuckAnalyzer.csproj의 절대 경로 또는 --git-only가 필요합니다.");
            return 1;
        }

        string directory = Path.Combine(Path.GetTempPath(), $"DuckTraceTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            string sourcePath = Path.Combine(directory, "Sample.cs");
            await File.WriteAllTextAsync(sourcePath,
                "public class Sample\n{\n    public object Create() { return new(); }\n}\n");

            runPureTests();

            if (args[0] != "--git-only")
            {
                await runOriginTests(args[0]);
                string? analyzerPathOrNull = SecurityElement.Escape(Path.GetFullPath(args[0]));
                if (analyzerPathOrNull == null)
                {
                    throw new InvalidOperationException("분석기 경로를 XML로 변환하지 못했습니다.");
                }
                string projectPath = Path.Combine(directory, "Sample.csproj");
                await File.WriteAllTextAsync(projectPath,
                    $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include=\"{analyzerPathOrNull}\" OutputItemType=\"Analyzer\" ReferenceOutputAssembly=\"false\" /></ItemGroup></Project>");
                AnalysisResult analysis = await BuildAnalysisService.Analyze(projectPath, CancellationToken.None);
                TraceDiagnostic? diagnosticOrNull = analysis.Diagnostics.FirstOrDefault(diagnostic => diagnostic.RuleID == "DUCK0003");
                require(diagnosticOrNull != null, $"DUCK0003 누락: {analysis.Notice}\n{analysis.Output}");
                if (diagnosticOrNull == null)
                {
                    throw new InvalidOperationException("DUCK0003 진단이 없습니다.");
                }
                require(diagnosticOrNull.FilePath == sourcePath && diagnosticOrNull.Line == 3, "진단 위치가 잘못되었습니다.");
                require(analysis.Sarif.Contains("DUCK0003", StringComparison.Ordinal), "SARIF에 진단이 없습니다.");
                require(diagnosticOrNull.GetDetails().Contains("return new()", StringComparison.Ordinal), "소스가 표시되지 않습니다.");

                await File.WriteAllTextAsync(Path.Combine(directory, ".editorconfig"),
                    "root = true\n[*.cs]\ndotnet_diagnostic.DUCK0003.severity = error\n");
                AnalysisResult failedAnalysis = await BuildAnalysisService.Analyze(projectPath, CancellationToken.None);
                require(failedAnalysis.ExitCode != 0, "규칙 오류가 빌드를 실패시키지 않았습니다.");
                require(failedAnalysis.Diagnostics.Any(diagnostic => diagnostic.RuleID == "DUCK0003" && diagnostic.Level == "error"),
                    $"실패한 빌드의 진단이 없습니다: {failedAnalysis.Notice}\n{failedAnalysis.Output}");
            }

            await runGit(directory, "init", "-q");
            await runGit(directory, "add", "Sample.cs");
            await runGit(directory, "-c", "user.name=DuckTrace Test", "-c", "user.email=ducktrace@example.invalid",
                "commit", "-q", "-m", "Sample commit");
            await File.AppendAllTextAsync(sourcePath, "// committed change\n");
            await runGit(directory, "add", "Sample.cs");
            await runGit(directory, "-c", "user.name=DuckTrace Test", "-c", "user.email=ducktrace@example.invalid",
                "commit", "-q", "-m", "Second commit");
            GitHistory history = await GitHistoryService.GetHistory(sourcePath, 3, CancellationToken.None);
            require(history.Commits.Count == 2, $"커밋 이력이 잘못되었습니다: {history.Summary}");
            require(history.Commits[0].Subject == "Second commit" && history.Commits[1].Subject == "Sample commit",
                "커밋 순서 또는 메시지가 잘못되었습니다.");
            require(history.Summary.Contains("선택한 줄의 blame", StringComparison.Ordinal), "blame이 없습니다.");
            string latestDiff = await GitHistoryService.GetDiff(history, history.Commits[0], CancellationToken.None);
            string rootDiff = await GitHistoryService.GetDiff(history, history.Commits[1], CancellationToken.None);
            require(latestDiff.Contains("+// committed change", StringComparison.Ordinal), "선택한 커밋의 추가 내용이 없습니다.");
            require(!rootDiff.Contains("committed change", StringComparison.Ordinal) && rootDiff.Contains("+public class Sample", StringComparison.Ordinal),
                "첫 커밋의 diff가 잘못되었습니다.");
            require(new DiffLine("+added", true).Kind == "Added" && new DiffLine("-removed", true).Kind == "Removed"
                && new DiffLine("@@ -1 +1 @@", true).Kind == "Hunk" && new DiffLine("+++ b/Sample.cs", false).Kind == "Header"
                && new DiffLine("+++ value", true).Kind == "Added", "diff 줄의 종류가 잘못되었습니다.");

            await File.AppendAllTextAsync(sourcePath, "// changed\n");
            GitHistory changedHistory = await GitHistoryService.GetHistory(sourcePath, 3, CancellationToken.None);
            require(changedHistory.Summary.Contains("blame을 생략", StringComparison.Ordinal), "수정된 파일의 blame을 생략하지 않았습니다.");
            require(changedHistory.Commits.Count == 2, "수정된 파일의 커밋 이력이 없습니다.");
            string committedDiff = await GitHistoryService.GetDiff(changedHistory, changedHistory.Commits[0], CancellationToken.None);
            require(!committedDiff.Contains("+// changed", StringComparison.Ordinal), "커밋되지 않은 변경이 diff에 포함되었습니다.");

            Console.WriteLine("DuckTrace 서비스 테스트 통과");
            return 0;
        }
        finally
        {
            foreach (string filePath in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(filePath, FileAttributes.Normal);
            }
            Directory.Delete(directory, true);
        }
    }

    private static void runPureTests()
    {
        DiagnosticRecord shifted = DiagnosticFingerprint.CreateRecord("DUCK0003", "warning", "A.cs", 10, "msg", "return new();");
        DiagnosticRecord moved = DiagnosticFingerprint.CreateRecord("DUCK0003", "warning", "A.cs", 42, "msg", "return new();");
        DiagnosticRecord other = DiagnosticFingerprint.CreateRecord("DUCK0003", "warning", "A.cs", 10, "msg", "return new(1);");
        require(shifted.Fingerprint == moved.Fingerprint, "줄 번호가 바뀌면 같은 위반이 달라 보입니다.");
        require(shifted.Fingerprint != other.Fingerprint, "줄 내용이 다른데 같은 위반으로 보입니다.");
        require(DiagnosticFingerprint.NormalizeLine("  return   new();  ") == DiagnosticFingerprint.NormalizeLine("return new();"),
            "공백 차이가 정규화되지 않았습니다.");

        DiagnosticRecord recordA = DiagnosticFingerprint.CreateRecord("R1", "error", "A.cs", 1, "a", "a");
        DiagnosticRecord recordB = DiagnosticFingerprint.CreateRecord("R1", "error", "A.cs", 2, "b", "b");
        DiagnosticRecord recordC = DiagnosticFingerprint.CreateRecord("R1", "error", "A.cs", 3, "c", "c");
        DiagnosticComparison comparison = DiagnosticComparison.Compare(
            new List<DiagnosticRecord> { recordA, recordB, recordB }, new List<DiagnosticRecord> { recordA, recordB, recordC });
        require(comparison.NewCount == 1 && comparison.ExistingCount == 2 && comparison.Resolved.Count == 1, "비교 개수가 잘못되었습니다.");
        require(comparison.Statuses[2] == EDiagnosticStatus.New && comparison.Statuses[0] == EDiagnosticStatus.Existing, "비교 상태가 잘못되었습니다.");

        DiagnosticComparison duplicate = DiagnosticComparison.Compare(
            new List<DiagnosticRecord> { recordA }, new List<DiagnosticRecord> { recordA, recordA });
        require(duplicate.NewCount == 1, "같은 위반이 하나 늘어난 것을 신규로 구분하지 못했습니다.");

        string baselinePath = Path.Combine(Path.GetTempPath(), $"DuckTraceBaseline-{Guid.NewGuid():N}", "baseline.json");
        try
        {
            BaselineStore.Save(baselinePath, new List<DiagnosticRecord> { recordA, recordB });
            IReadOnlyList<DiagnosticRecord> loaded = BaselineStore.Load(baselinePath);
            require(loaded.Count == 2 && loaded[0].Fingerprint == recordA.Fingerprint && loaded[1].Message == "b", "베이스라인 왕복이 잘못되었습니다.");
        }
        finally
        {
            string? baselineDirectoryOrNull = Path.GetDirectoryName(baselinePath);
            if (baselineDirectoryOrNull != null && Directory.Exists(baselineDirectoryOrNull))
            {
                Directory.Delete(baselineDirectoryOrNull, true);
            }
        }

        DateTime today = new DateTime(2026, 6, 1);
        List<Suppression> suppressions = new List<Suppression>
        {
            SuppressionStore.Create(recordA, "레거시", "duck", "2026-12-31"),
            SuppressionStore.Create(recordB, "만료됨", "duck", "2026-01-01")
        };
        require(SuppressionStore.Evaluate(recordA, suppressions, today) == ESuppressionState.Active, "유효한 억제가 적용되지 않았습니다.");
        require(SuppressionStore.Evaluate(recordB, suppressions, today) == ESuppressionState.Expired, "만료된 억제가 구분되지 않았습니다.");
        require(SuppressionStore.Evaluate(recordC, suppressions, today) == ESuppressionState.None, "억제 대상이 아닌 위반이 억제되었습니다.");
        require(SuppressionStore.IsValidExpires("") && SuppressionStore.IsValidExpires("2026-12-31") && !SuppressionStore.IsValidExpires("12/31/2026"),
            "만료일 형식 검사가 잘못되었습니다.");

        require(ViolationOriginService.FindOldestPresentIndex(createCommits(6), commit => Task.FromResult(int.Parse(commit.ID) <= 3)).GetAwaiter().GetResult() == 3,
            "경계 탐색이 잘못되었습니다.");
        require(ViolationOriginService.FindOldestPresentIndex(createCommits(6), commit => Task.FromResult(true)).GetAwaiter().GetResult() == 5,
            "모든 커밋에 위반이 있을 때 가장 오래된 커밋을 고르지 못했습니다.");
        require(ViolationOriginService.FindOldestPresentIndex(createCommits(1), commit => Task.FromResult(false)).GetAwaiter().GetResult() == 0,
            "후보가 하나일 때 탐색이 잘못되었습니다.");

        string report = ReportWriter.CreateMarkdown("Sample", new List<DiagnosticRecord> { recordA, recordC },
            comparison.Statuses.Where((status, index) => index != 1).ToList(), comparison.Resolved, 1);
        require(report.Contains("Sample", StringComparison.Ordinal) && report.Contains("R1", StringComparison.Ordinal) && report.Contains("A.cs", StringComparison.Ordinal),
            "리포트 내용이 잘못되었습니다.");

        AppSettings settings = new AppSettings();
        for (int index = 0; index < AppSettings.MAX_RECENT_COUNT + 3; ++index)
        {
            settings.AddRecentProject($"C:\\p{index}.csproj");
        }
        settings.AddRecentProject("c:\\P5.CSPROJ");
        require(settings.RecentProjects.Count == AppSettings.MAX_RECENT_COUNT && settings.RecentProjects[0] == "c:\\P5.CSPROJ"
            && settings.RecentProjects.Count(path => string.Equals(path, "C:\\p5.csproj", StringComparison.OrdinalIgnoreCase)) == 1,
            "최근 프로젝트 목록이 잘못되었습니다.");
    }

    private static List<GitCommit> createCommits(int count)
    {
        List<GitCommit> commits = new List<GitCommit>();
        for (int index = 0; index < count; ++index)
        {
            commits.Add(new GitCommit(index.ToString(), "2026-01-01", "tester", $"commit {index}"));
        }
        return commits;
    }

    // 깨끗한 커밋 -> 위반 도입 커밋 -> 무관한 커밋 순으로 만들고 도입 커밋과 기준 비교를 확인한다.
    private static async Task runOriginTests(string analyzerPath)
    {
        string? analyzerXmlOrNull = SecurityElement.Escape(Path.GetFullPath(analyzerPath));
        if (analyzerXmlOrNull == null)
        {
            throw new InvalidOperationException("분석기 경로를 XML로 변환하지 못했습니다.");
        }

        string repository = Path.Combine(Path.GetTempPath(), $"DuckTraceOrigin-{Guid.NewGuid():N}");
        Directory.CreateDirectory(repository);
        try
        {
            string sourcePath = Path.Combine(repository, "Sample.cs");
            string projectPath = Path.Combine(repository, "Sample.csproj");
            await File.WriteAllTextAsync(projectPath,
                $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include=\"{analyzerXmlOrNull}\" OutputItemType=\"Analyzer\" ReferenceOutputAssembly=\"false\" /></ItemGroup></Project>");
            await File.WriteAllTextAsync(Path.Combine(repository, ".gitignore"), "bin/\nobj/\n");
            await File.WriteAllTextAsync(sourcePath, "public class SAMPLE\n{\n}\n");
            await runGit(repository, "init", "-q");
            await runGit(repository, "add", ".");
            await commit(repository, "clean");

            await File.WriteAllTextAsync(sourcePath, "public class Sample\n{\n}\n");
            await runGit(repository, "add", ".");
            await commit(repository, "introduce violation");

            await File.AppendAllTextAsync(sourcePath, "// unrelated\n");
            await runGit(repository, "add", ".");
            await commit(repository, "unrelated change");

            AnalysisResult analysis = await BuildAnalysisService.Analyze(projectPath, CancellationToken.None);
            TraceDiagnostic? targetOrNull = analysis.Diagnostics.FirstOrDefault(diagnostic => diagnostic.RuleID == "DuckAnalyzer");
            require(targetOrNull != null, $"기준 비교 테스트용 진단이 없습니다: {analysis.Notice}\n{analysis.Output}");
            if (targetOrNull == null)
            {
                throw new InvalidOperationException("진단이 없습니다.");
            }

            OriginResult origin = await ViolationOriginService.Find(projectPath, targetOrNull, null, CancellationToken.None);
            require(origin.CommitOrNull != null && origin.CommitOrNull.Subject == "introduce violation", $"도입 커밋이 잘못되었습니다: {origin.Summary}");

            IReadOnlyList<DiagnosticRecord> currentRecords = DiagnosticFingerprint.CreateRecords(analysis.Diagnostics, repository);
            RevisionAnalysis cleanAnalysis = await RevisionAnalysisService.Analyze(projectPath, "HEAD~2", CancellationToken.None);
            require(cleanAnalysis.IsCompleted, $"과거 리비전 분석 실패: {cleanAnalysis.Notice}");
            DiagnosticComparison cleanComparison = DiagnosticComparison.Compare(cleanAnalysis.Records, currentRecords);
            require(cleanComparison.NewCount >= 1 && cleanComparison.Statuses.Any(status => status == EDiagnosticStatus.New), "기준 대비 신규 위반을 찾지 못했습니다.");

            RevisionAnalysis sameAnalysis = await RevisionAnalysisService.Analyze(projectPath, "HEAD", CancellationToken.None);
            require(sameAnalysis.IsCompleted && DiagnosticComparison.Compare(sameAnalysis.Records, currentRecords).NewCount == 0,
                "같은 리비전과 비교했는데 신규 위반이 있습니다.");

            ProcessResult worktrees = await ProcessRunner.Run("git", new string[] { "worktree", "list" }, repository, CancellationToken.None);
            require(worktrees.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length == 1, "임시 worktree가 정리되지 않았습니다.");
        }
        finally
        {
            foreach (string filePath in Directory.EnumerateFiles(repository, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(filePath, FileAttributes.Normal);
            }
            Directory.Delete(repository, true);
        }
    }

    private static async Task commit(string directory, string message)
    {
        await runGit(directory, "-c", "user.name=DuckTrace Test", "-c", "user.email=ducktrace@example.invalid", "commit", "-q", "-m", message);
    }

    private static async Task runGit(string directory, params string[] arguments)
    {
        ProcessResult result = await ProcessRunner.Run("git", arguments, directory, CancellationToken.None);
        require(result.ExitCode == 0, $"git 실패: {result.Error}");
    }

    private static void require(bool bCondition, string message)
    {
        if (!bCondition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
