using System.Security;
using DuckTrace;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("DuckAnalyzer.csproj의 절대 경로가 필요합니다.");
            return 1;
        }

        string directory = Path.Combine(Path.GetTempPath(), $"DuckTraceTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            string? analyzerPathOrNull = SecurityElement.Escape(Path.GetFullPath(args[0]));
            if (analyzerPathOrNull == null)
            {
                throw new InvalidOperationException("분석기 경로를 XML로 변환하지 못했습니다.");
            }
            string projectPath = Path.Combine(directory, "Sample.csproj");
            string sourcePath = Path.Combine(directory, "Sample.cs");
            await File.WriteAllTextAsync(projectPath,
                $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><ProjectReference Include=\"{analyzerPathOrNull}\" OutputItemType=\"Analyzer\" ReferenceOutputAssembly=\"false\" /></ItemGroup></Project>");
            await File.WriteAllTextAsync(sourcePath,
                "public class Sample\n{\n    public object Create() { return new(); }\n}\n");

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

            await runGit(directory, "init", "-q");
            await runGit(directory, "add", "Sample.cs");
            await runGit(directory, "-c", "user.name=DuckTrace Test", "-c", "user.email=ducktrace@example.invalid",
                "commit", "-q", "-m", "Sample commit");
            string history = await GitHistoryService.GetHistory(sourcePath, 3, CancellationToken.None);
            require(history.Contains("Sample commit", StringComparison.Ordinal), $"커밋을 찾지 못했습니다: {history}");
            require(history.Contains("=== 선택한 줄의 blame ===", StringComparison.Ordinal), "blame이 없습니다.");

            await File.AppendAllTextAsync(sourcePath, "// changed\n");
            string changedHistory = await GitHistoryService.GetHistory(sourcePath, 3, CancellationToken.None);
            require(changedHistory.Contains("blame을 생략", StringComparison.Ordinal), "수정된 파일의 blame을 생략하지 않았습니다.");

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
