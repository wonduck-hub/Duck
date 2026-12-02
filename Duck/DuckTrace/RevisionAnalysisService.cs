using System.IO;

namespace DuckTrace
{
    internal sealed class RevisionAnalysis
    {
        public bool IsProjectFound { get; }
        public bool IsCompleted { get; }
        public int ExitCode { get; }
        public IReadOnlyList<DiagnosticRecord> Records { get; }
        public string Notice { get; }

        public RevisionAnalysis(bool bProjectFound, bool bCompleted, int exitCode, IReadOnlyList<DiagnosticRecord> records, string notice)
        {
            IsProjectFound = bProjectFound;
            IsCompleted = bCompleted;
            ExitCode = exitCode;
            Records = records;
            Notice = notice;
        }
    }

    internal static class RevisionAnalysisService
    {
        public static async Task<string> GetRepositoryRoot(string directory, CancellationToken cancellationToken)
        {
            ProcessResult root = await ProcessRunner.Run("git", new string[] { "rev-parse", "--show-toplevel" }, directory, cancellationToken);
            if (root.ExitCode != 0)
            {
                throw new InvalidOperationException($"Git 저장소를 찾을 수 없습니다: {root.Error.Trim()}");
            }
            return Path.GetFullPath(root.Output.Trim());
        }

        // 임시 worktree에서 해당 리비전을 빌드하므로 작업 폴더의 파일은 변경되지 않는다.
        public static async Task<RevisionAnalysis> Analyze(string projectPath, string revision, CancellationToken cancellationToken)
        {
            string? projectDirectoryOrNull = Path.GetDirectoryName(Path.GetFullPath(projectPath));
            if (projectDirectoryOrNull == null)
            {
                throw new InvalidOperationException($"프로젝트 경로가 올바르지 않습니다: {projectPath}");
            }

            string repository = await GetRepositoryRoot(projectDirectoryOrNull, cancellationToken);
            string relativeProject = Path.GetRelativePath(repository, Path.GetFullPath(projectPath));
            string worktree = Path.Combine(Path.GetTempPath(), $"DuckTraceRev-{Guid.NewGuid():N}");
            ProcessResult add = await ProcessRunner.Run("git",
                new string[] { "worktree", "add", "--detach", worktree, revision }, repository, cancellationToken);
            if (add.ExitCode != 0)
            {
                throw new InvalidOperationException($"리비전 '{revision}'을(를) 가져오지 못했습니다: {add.Error.Trim()}");
            }

            try
            {
                string worktreeProject = Path.Combine(worktree, relativeProject);
                if (!File.Exists(worktreeProject))
                {
                    return new RevisionAnalysis(false, true, 0, new List<DiagnosticRecord>(), $"{revision}에는 프로젝트 파일이 없습니다.");
                }

                AnalysisResult result = await BuildAnalysisService.Analyze(worktreeProject, cancellationToken);
                string? worktreeDirectoryOrNull = Path.GetDirectoryName(worktreeProject);
                if (worktreeDirectoryOrNull == null)
                {
                    throw new InvalidOperationException($"프로젝트 경로가 올바르지 않습니다: {worktreeProject}");
                }
                IReadOnlyList<DiagnosticRecord> records = DiagnosticFingerprint.CreateRecords(result.Diagnostics, worktreeDirectoryOrNull);
                bool bCompleted = result.Sarif.Length > 0;
                return new RevisionAnalysis(true, bCompleted, result.ExitCode, records, result.Notice);
            }
            finally
            {
                await removeWorktree(repository, worktree);
            }
        }

        private static async Task removeWorktree(string repository, string worktree)
        {
            try
            {
                ProcessResult remove = await ProcessRunner.Run("git",
                    new string[] { "worktree", "remove", "--force", worktree }, repository, CancellationToken.None);
                if (remove.ExitCode == 0)
                {
                    return;
                }

                if (Directory.Exists(worktree))
                {
                    foreach (string filePath in Directory.EnumerateFiles(worktree, "*", SearchOption.AllDirectories))
                    {
                        File.SetAttributes(filePath, FileAttributes.Normal);
                    }
                    Directory.Delete(worktree, true);
                }
                await ProcessRunner.Run("git", new string[] { "worktree", "prune" }, repository, CancellationToken.None);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                // 임시 폴더 정리는 최선 노력이며 분석 결과에는 영향을 주지 않는다.
            }
        }
    }
}
