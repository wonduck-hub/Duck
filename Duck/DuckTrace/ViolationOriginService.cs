using System.IO;

namespace DuckTrace
{
    internal sealed class OriginResult
    {
        public GitCommit? CommitOrNull { get; }
        public int BuildCount { get; }
        public string Summary { get; }

        public OriginResult(GitCommit? commitOrNull, int buildCount, string summary)
        {
            CommitOrNull = commitOrNull;
            BuildCount = buildCount;
            Summary = summary;
        }
    }

    internal static class ViolationOriginService
    {
        public static async Task<OriginResult> Find(string projectPath, TraceDiagnostic diagnostic, IProgress<string>? progressOrNull, CancellationToken cancellationToken)
        {
            string? projectDirectoryOrNull = Path.GetDirectoryName(Path.GetFullPath(projectPath));
            if (projectDirectoryOrNull == null || diagnostic.FilePath.Length == 0 || diagnostic.Line <= 0)
            {
                return new OriginResult(null, 0, "소스 위치가 없는 진단은 도입 커밋을 찾을 수 없습니다.");
            }

            string repository = await RevisionAnalysisService.GetRepositoryRoot(projectDirectoryOrNull, cancellationToken);
            string relativeToRepository = Path.GetRelativePath(repository, diagnostic.FilePath).Replace('\\', '/');
            ProcessResult status = await ProcessRunner.Run("git",
                new string[] { "--literal-pathspecs", "status", "--porcelain", "--", relativeToRepository }, repository, cancellationToken);
            if (status.ExitCode != 0)
            {
                throw new InvalidOperationException($"Git 상태 조회 실패: {status.Error.Trim()}");
            }
            if (status.Output.Length > 0)
            {
                return new OriginResult(null, 0, "파일에 커밋되지 않은 변경이 있어 줄 추적이 불확실합니다. 커밋 후 다시 시도하세요.");
            }

            IReadOnlyList<GitCommit> candidates = await getLineHistory(repository, relativeToRepository, diagnostic.Line, cancellationToken);
            if (candidates.Count == 0)
            {
                return new OriginResult(null, 0, "이 줄의 커밋 이력을 찾을 수 없습니다.");
            }

            DiagnosticRecord target = DiagnosticFingerprint.CreateRecords(new TraceDiagnostic[] { diagnostic }, projectDirectoryOrNull)[0];
            int buildCount = 0;
            int index = await FindOldestPresentIndex(candidates, async commit =>
            {
                ++buildCount;
                progressOrNull?.Report($"{commit.ShortID} 분석 중... ({buildCount}번째 빌드)");
                RevisionAnalysis analysis = await RevisionAnalysisService.Analyze(projectPath, commit.ID, cancellationToken);
                if (!analysis.IsCompleted)
                {
                    throw new InvalidOperationException($"{commit.ShortID}에서 분석을 완료하지 못했습니다: {analysis.Notice}");
                }
                return analysis.Records.Any(record => record.Fingerprint == target.Fingerprint);
            });

            GitCommit found = candidates[index];
            string detail = index == candidates.Count - 1
                ? "이 줄을 처음 만든 커밋에서도 위반이 확인되었습니다. 파일 이름 변경이나 이동 이전에 이미 있었을 수 있습니다."
                : "이 커밋 이전의 줄 변경 커밋에서는 위반이 확인되지 않았습니다.";
            string summary = $"유력한 도입 커밋: {found.ShortID} {found.Date} {found.Author} - {found.Subject}{Environment.NewLine}"
                + $"{detail}{Environment.NewLine}"
                + $"이 줄을 바꾼 커밋 {candidates.Count}개 중 {buildCount}번 빌드해 찾았습니다. 줄을 바꾸지 않은 다른 코드 변경으로 생긴 위반은 찾지 못할 수 있으며, 원인을 확정하는 증거가 아닌 조사 단서입니다.";
            return new OriginResult(found, buildCount, summary);
        }

        // 최신 후보에는 위반이 있다고 가정하고, 위반이 있는 가장 오래된 후보를 이분 탐색한다.
        public static async Task<int> FindOldestPresentIndex(IReadOnlyList<GitCommit> newestFirst, Func<GitCommit, Task<bool>> isPresent)
        {
            if (newestFirst.Count == 0)
            {
                throw new ArgumentException("후보 커밋이 없습니다.", nameof(newestFirst));
            }

            int oldest = newestFirst.Count - 1;
            if (oldest == 0 || await isPresent(newestFirst[oldest]))
            {
                return oldest;
            }

            int present = 0;
            int absent = oldest;
            while (absent - present > 1)
            {
                int middle = present + (absent - present) / 2;
                if (await isPresent(newestFirst[middle]))
                {
                    present = middle;
                }
                else
                {
                    absent = middle;
                }
            }
            return present;
        }

        private static async Task<IReadOnlyList<GitCommit>> getLineHistory(string repository, string relativePath, int line, CancellationToken cancellationToken)
        {
            ProcessResult log = await ProcessRunner.Run("git",
                new string[] { "--literal-pathspecs", "log", "-L", $"{line},{line}:{relativePath}", "-s", "--date=short", "--format=COMMIT%x00%H%x00%ad%x00%an%x00%s" },
                repository, cancellationToken);
            if (log.ExitCode != 0)
            {
                throw new InvalidOperationException($"줄 이력 조회 실패: {log.Error.Trim()}");
            }

            List<GitCommit> commits = new List<GitCommit>();
            using (StringReader reader = new StringReader(log.Output))
            {
                string? lineOrNull;
                while ((lineOrNull = reader.ReadLine()) != null)
                {
                    string[] fields = lineOrNull.Split('\0');
                    if (fields.Length == 5 && fields[0] == "COMMIT")
                    {
                        commits.Add(new GitCommit(fields[1], fields[2], fields[3], fields[4]));
                    }
                }
            }
            return commits;
        }
    }
}
