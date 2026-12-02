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

            if (args[0] != "--git-only")
            {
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
