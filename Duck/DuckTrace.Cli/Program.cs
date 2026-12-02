using System.IO;
using System.Text;
using System.Text.Json;

namespace DuckTrace
{
    internal static class Program
    {
        private const int EXIT_OK = 0;
        private const int EXIT_VIOLATIONS = 1;
        private const int EXIT_ERROR = 2;
        private const string DEFAULT_DIRECTORY = ".ducktrace";

        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 0 || args[0] == "--help" || args[0] == "-h")
            {
                printUsage();
                return args.Length == 0 ? EXIT_ERROR : EXIT_OK;
            }

            CancellationTokenSource cancellation = new CancellationTokenSource();
            Console.CancelKeyPress += (sender, eventArgs) =>
            {
                eventArgs.Cancel = true;
                cancellation.Cancel();
            };

            try
            {
                Dictionary<string, string> options = parseOptions(args);
                string command = args[0];
                switch (command)
                {
                    case "analyze":
                        return await runAnalyze(options, cancellation.Token);
                    case "baseline":
                        return await runBaseline(options, cancellation.Token);
                    case "origin":
                        return await runOrigin(options, cancellation.Token);
                    case "suppress":
                        return runSuppress(options);
                    default:
                        Console.Error.WriteLine($"알 수 없는 명령입니다: {command}");
                        printUsage();
                        return EXIT_ERROR;
                }
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("취소되었습니다.");
                return EXIT_ERROR;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                                               || exception is InvalidOperationException || exception is ArgumentException
                                               || exception is System.ComponentModel.Win32Exception || exception is JsonException)
            {
                Console.Error.WriteLine($"오류: {exception.Message}");
                return EXIT_ERROR;
            }
        }

        private static async Task<int> runAnalyze(Dictionary<string, string> options, CancellationToken cancellationToken)
        {
            string projectPath = getProjectPath(options);
            string projectDirectory = getProjectDirectory(projectPath);
            string baselinePath = getOptionOrEmpty(options, "baseline");
            string baseRevision = getOptionOrEmpty(options, "base");
            if (baselinePath.Length > 0 && baseRevision.Length > 0)
            {
                throw new ArgumentException("--baseline과 --base는 함께 사용할 수 없습니다.");
            }
            string failOn = getOptionOrEmpty(options, "fail-on");
            bool bHasComparison = baselinePath.Length > 0 || baseRevision.Length > 0;
            if (failOn.Length == 0)
            {
                failOn = bHasComparison ? "new" : "error";
            }
            if (failOn != "new" && failOn != "error" && failOn != "any" && failOn != "none")
            {
                throw new ArgumentException("--fail-on은 new, error, any, none 중 하나여야 합니다.");
            }
            if (failOn == "new" && !bHasComparison)
            {
                throw new ArgumentException("--fail-on new는 --baseline 또는 --base가 필요합니다.");
            }

            Console.WriteLine($"분석 중: {projectPath}");
            AnalysisResult analysis = await BuildAnalysisService.Analyze(projectPath, cancellationToken);
            if (analysis.Sarif.Length == 0)
            {
                Console.Error.WriteLine($"분석을 완료하지 못했습니다. {analysis.Notice}");
                Console.Error.WriteLine(analysis.Output);
                return EXIT_ERROR;
            }

            IReadOnlyList<DiagnosticRecord> allRecords = DiagnosticFingerprint.CreateRecords(analysis.Diagnostics, projectDirectory);
            string suppressionPath = getOptionOrEmpty(options, "suppressions");
            if (suppressionPath.Length == 0)
            {
                suppressionPath = Path.Combine(projectDirectory, DEFAULT_DIRECTORY, "suppressions.json");
            }
            IReadOnlyList<Suppression> suppressions = SuppressionStore.Load(suppressionPath);

            List<DiagnosticRecord> records = new List<DiagnosticRecord>();
            int suppressedCount = 0;
            int expiredCount = 0;
            foreach (DiagnosticRecord record in allRecords)
            {
                ESuppressionState state = SuppressionStore.Evaluate(record, suppressions, DateTime.Today);
                if (state == ESuppressionState.Active)
                {
                    ++suppressedCount;
                    continue;
                }
                if (state == ESuppressionState.Expired)
                {
                    ++expiredCount;
                }
                records.Add(record);
            }

            DiagnosticComparison? comparisonOrNull = null;
            if (baselinePath.Length > 0)
            {
                comparisonOrNull = DiagnosticComparison.Compare(BaselineStore.Load(baselinePath), records);
            }
            else if (baseRevision.Length > 0)
            {
                Console.WriteLine($"기준 리비전 분석 중: {baseRevision}");
                RevisionAnalysis baseAnalysis = await RevisionAnalysisService.Analyze(projectPath, baseRevision, cancellationToken);
                if (!baseAnalysis.IsCompleted)
                {
                    Console.Error.WriteLine($"기준 리비전 분석을 완료하지 못했습니다. {baseAnalysis.Notice}");
                    return EXIT_ERROR;
                }
                comparisonOrNull = DiagnosticComparison.Compare(baseAnalysis.Records, records);
            }

            string sarifPath = getOptionOrEmpty(options, "sarif");
            if (sarifPath.Length > 0)
            {
                File.WriteAllText(sarifPath, analysis.Sarif);
                Console.WriteLine($"SARIF 저장: {sarifPath}");
            }

            string reportPath = getOptionOrEmpty(options, "report");
            if (reportPath.Length > 0)
            {
                string report = ReportWriter.CreateMarkdown(Path.GetFileNameWithoutExtension(projectPath), records,
                    comparisonOrNull != null ? comparisonOrNull.Statuses : null,
                    comparisonOrNull != null ? comparisonOrNull.Resolved : null, suppressedCount);
                File.WriteAllText(reportPath, report);
                Console.WriteLine($"리포트 저장: {reportPath}");
            }

            printSummary(records, comparisonOrNull, suppressedCount, expiredCount);
            return decideExitCode(failOn, records, comparisonOrNull);
        }

        private static async Task<int> runBaseline(Dictionary<string, string> options, CancellationToken cancellationToken)
        {
            string projectPath = getProjectPath(options);
            string projectDirectory = getProjectDirectory(projectPath);
            string outputPath = getOptionOrEmpty(options, "out");
            if (outputPath.Length == 0)
            {
                outputPath = Path.Combine(projectDirectory, DEFAULT_DIRECTORY, "baseline.json");
            }

            Console.WriteLine($"분석 중: {projectPath}");
            AnalysisResult analysis = await BuildAnalysisService.Analyze(projectPath, cancellationToken);
            if (analysis.Sarif.Length == 0)
            {
                Console.Error.WriteLine($"분석을 완료하지 못했습니다. {analysis.Notice}");
                Console.Error.WriteLine(analysis.Output);
                return EXIT_ERROR;
            }

            IReadOnlyList<DiagnosticRecord> records = DiagnosticFingerprint.CreateRecords(analysis.Diagnostics, projectDirectory);
            BaselineStore.Save(outputPath, records);
            Console.WriteLine($"베이스라인 {records.Count}개를 저장했습니다: {outputPath}");
            return EXIT_OK;
        }

        private static async Task<int> runOrigin(Dictionary<string, string> options, CancellationToken cancellationToken)
        {
            string projectPath = getProjectPath(options);
            string ruleID = getOptionOrEmpty(options, "rule");
            string fileOption = getOptionOrEmpty(options, "file");
            if (ruleID.Length == 0 || fileOption.Length == 0)
            {
                throw new ArgumentException("--rule과 --file이 필요합니다.");
            }
            int line = 0;
            string lineOption = getOptionOrEmpty(options, "line");
            if (lineOption.Length > 0 && !int.TryParse(lineOption, out line))
            {
                throw new ArgumentException("--line은 숫자여야 합니다.");
            }

            string projectDirectory = getProjectDirectory(projectPath);
            string fullFile = Path.GetFullPath(fileOption, projectDirectory);
            Console.WriteLine($"현재 코드 분석 중: {projectPath}");
            AnalysisResult analysis = await BuildAnalysisService.Analyze(projectPath, cancellationToken);
            if (analysis.Sarif.Length == 0)
            {
                Console.Error.WriteLine($"분석을 완료하지 못했습니다. {analysis.Notice}");
                return EXIT_ERROR;
            }

            TraceDiagnostic? targetOrNull = analysis.Diagnostics.FirstOrDefault(diagnostic => diagnostic.RuleID == ruleID
                && string.Equals(diagnostic.FilePath, fullFile, StringComparison.OrdinalIgnoreCase)
                && (line == 0 || diagnostic.Line == line));
            if (targetOrNull == null)
            {
                Console.Error.WriteLine("일치하는 진단이 없습니다.");
                return EXIT_ERROR;
            }

            Progress<string> progress = new Progress<string>(message => Console.WriteLine(message));
            OriginResult result = await ViolationOriginService.Find(projectPath, targetOrNull, progress, cancellationToken);
            Console.WriteLine(result.Summary);
            return result.CommitOrNull != null ? EXIT_OK : EXIT_ERROR;
        }

        private static int runSuppress(Dictionary<string, string> options)
        {
            string projectPath = getProjectPath(options);
            string projectDirectory = getProjectDirectory(projectPath);
            string ruleID = getOptionOrEmpty(options, "rule");
            string fileOption = getOptionOrEmpty(options, "file");
            string lineOption = getOptionOrEmpty(options, "line");
            string reason = getOptionOrEmpty(options, "reason");
            int line;
            if (ruleID.Length == 0 || fileOption.Length == 0 || reason.Length == 0 || !int.TryParse(lineOption, out line))
            {
                throw new ArgumentException("--rule, --file, --line, --reason이 필요합니다.");
            }
            string expires = getOptionOrEmpty(options, "expires");
            if (!SuppressionStore.IsValidExpires(expires))
            {
                throw new ArgumentException($"--expires는 {SuppressionStore.DATE_FORMAT} 형식이어야 합니다.");
            }

            string fullFile = Path.GetFullPath(fileOption, projectDirectory);
            if (!File.Exists(fullFile))
            {
                throw new ArgumentException($"파일을 찾을 수 없습니다: {fullFile}");
            }
            string[] lines = File.ReadAllLines(fullFile);
            if (line < 1 || line > lines.Length)
            {
                throw new ArgumentException($"줄 번호가 범위를 벗어났습니다: {line} (파일 줄 수 {lines.Length})");
            }

            string relativePath = DiagnosticFingerprint.GetRelativePath(fullFile, projectDirectory);
            DiagnosticRecord record = DiagnosticFingerprint.CreateRecord(ruleID, string.Empty, relativePath, line, string.Empty,
                DiagnosticFingerprint.NormalizeLine(lines[line - 1]));
            string suppressionPath = getOptionOrEmpty(options, "suppressions");
            if (suppressionPath.Length == 0)
            {
                suppressionPath = Path.Combine(projectDirectory, DEFAULT_DIRECTORY, "suppressions.json");
            }

            List<Suppression> suppressions = new List<Suppression>(SuppressionStore.Load(suppressionPath));
            suppressions.Add(SuppressionStore.Create(record, reason, getOptionOrEmpty(options, "owner"), expires));
            SuppressionStore.Save(suppressionPath, suppressions);
            Console.WriteLine($"억제를 추가했습니다: {ruleID} {relativePath}:{line} -> {suppressionPath}");
            return EXIT_OK;
        }

        private static void printSummary(IReadOnlyList<DiagnosticRecord> records, DiagnosticComparison? comparisonOrNull, int suppressedCount, int expiredCount)
        {
            Console.WriteLine();
            Console.WriteLine($"진단 {records.Count}개 (억제 {suppressedCount}개 제외)");
            if (expiredCount > 0)
            {
                Console.WriteLine($"만료된 억제 {expiredCount}개는 다시 활성 위반으로 집계됩니다.");
            }

            if (comparisonOrNull == null)
            {
                return;
            }

            Console.WriteLine($"신규 {comparisonOrNull.NewCount}개 / 기존 {comparisonOrNull.ExistingCount}개 / 해결됨 {comparisonOrNull.Resolved.Count}개");
            int printed = 0;
            for (int index = 0; index < records.Count && printed < 50; ++index)
            {
                if (comparisonOrNull.Statuses[index] == EDiagnosticStatus.New)
                {
                    DiagnosticRecord record = records[index];
                    Console.WriteLine($"  신규 {record.RuleID} [{record.Level}] {record.RelativePath}:{record.Line} {record.Message}");
                    ++printed;
                }
            }
        }

        private static int decideExitCode(string failOn, IReadOnlyList<DiagnosticRecord> records, DiagnosticComparison? comparisonOrNull)
        {
            bool bFailed = false;
            switch (failOn)
            {
                case "new":
                    bFailed = comparisonOrNull != null && comparisonOrNull.NewCount > 0;
                    break;
                case "error":
                    bFailed = records.Any(record => record.Level == "error");
                    break;
                case "any":
                    bFailed = records.Count > 0;
                    break;
                case "none":
                    break;
                default:
                    throw new InvalidOperationException($"처리되지 않은 --fail-on 값: {failOn}");
            }

            if (bFailed)
            {
                Console.WriteLine($"실패 조건({failOn})에 해당합니다.");
                return EXIT_VIOLATIONS;
            }
            return EXIT_OK;
        }

        private static string getProjectPath(Dictionary<string, string> options)
        {
            string projectPath = getOptionOrEmpty(options, "project");
            if (projectPath.Length == 0)
            {
                throw new ArgumentException("프로젝트(.csproj) 경로가 필요합니다.");
            }
            string fullPath = Path.GetFullPath(projectPath);
            if (!File.Exists(fullPath))
            {
                throw new ArgumentException($"프로젝트를 찾을 수 없습니다: {fullPath}");
            }
            return fullPath;
        }

        private static string getProjectDirectory(string projectPath)
        {
            string? directoryOrNull = Path.GetDirectoryName(projectPath);
            if (directoryOrNull == null)
            {
                throw new ArgumentException($"프로젝트 경로가 올바르지 않습니다: {projectPath}");
            }
            return directoryOrNull;
        }

        private static string getOptionOrEmpty(Dictionary<string, string> options, string name)
        {
            string? valueOrNull;
            if (options.TryGetValue(name, out valueOrNull))
            {
                return valueOrNull;
            }
            return string.Empty;
        }

        // 첫 위치 인자는 project, 나머지는 --name value 형식이다.
        private static Dictionary<string, string> parseOptions(string[] args)
        {
            Dictionary<string, string> options = new Dictionary<string, string>();
            int index = 1;
            if (index < args.Length && !args[index].StartsWith("--", StringComparison.Ordinal))
            {
                options["project"] = args[index];
                ++index;
            }

            while (index < args.Length)
            {
                string argument = args[index];
                if (!argument.StartsWith("--", StringComparison.Ordinal) || index + 1 >= args.Length)
                {
                    throw new ArgumentException($"옵션 형식이 올바르지 않습니다: {argument}");
                }
                options[argument.Substring(2)] = args[index + 1];
                index += 2;
            }
            return options;
        }

        private static void printUsage()
        {
            Console.WriteLine("사용법: ducktrace <명령> <project.csproj> [옵션]");
            Console.WriteLine();
            Console.WriteLine("  analyze   현재 코드를 분석한다.");
            Console.WriteLine("            --baseline <file> | --base <git-ref>   기준과 비교해 신규/기존/해결됨 구분");
            Console.WriteLine("            --suppressions <file>                  억제 파일 (기본 .ducktrace/suppressions.json)");
            Console.WriteLine("            --sarif <file> --report <file.md>      SARIF와 Markdown 리포트 저장");
            Console.WriteLine("            --fail-on new|error|any|none           종료 코드 1 조건 (비교 시 기본 new, 아니면 error)");
            Console.WriteLine("  baseline  현재 진단을 베이스라인으로 저장한다. --out <file> (기본 .ducktrace/baseline.json)");
            Console.WriteLine("  origin    위반이 도입된 유력 커밋을 찾는다. --rule <ID> --file <path> [--line <N>]");
            Console.WriteLine("  suppress  위반을 사유와 함께 억제한다. --rule --file --line --reason [--owner] [--expires yyyy-MM-dd]");
            Console.WriteLine();
            Console.WriteLine("종료 코드: 0 성공, 1 실패 조건 해당, 2 오류");
            Console.WriteLine("분석은 대상 프로젝트를 빌드하므로 신뢰하는 프로젝트에만 사용하세요.");
        }
    }
}
