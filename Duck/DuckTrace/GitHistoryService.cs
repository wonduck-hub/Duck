using System.IO;
using System.Text;

namespace DuckTrace
{
    internal static class GitHistoryService
    {
        public static async Task<GitHistory> GetHistory(string filePath, int line, CancellationToken cancellationToken)
        {
            if (filePath.Length == 0 || !File.Exists(filePath))
            {
                return new GitHistory(string.Empty, string.Empty, "유효한 파일이 없어 Git 이력을 조회할 수 없습니다.", Array.Empty<GitCommit>());
            }

            string? directoryOrNull = Path.GetDirectoryName(filePath);
            if (directoryOrNull == null)
            {
                return new GitHistory(string.Empty, string.Empty, $"파일 경로가 올바르지 않습니다: {filePath}", Array.Empty<GitCommit>());
            }

            ProcessResult root = await ProcessRunner.Run("git", new string[] { "rev-parse", "--show-toplevel" }, directoryOrNull, cancellationToken);
            if (root.ExitCode != 0)
            {
                return new GitHistory(string.Empty, string.Empty, $"Git 저장소를 찾을 수 없습니다: {root.Error}", Array.Empty<GitCommit>());
            }

            string repository = root.Output.Trim();
            string relativePath = Path.GetRelativePath(repository, filePath);
            ProcessResult status = await ProcessRunner.Run("git", new string[] { "--literal-pathspecs", "status", "--porcelain", "--", relativePath }, repository, cancellationToken);
            if (status.ExitCode != 0)
            {
                return new GitHistory(repository, relativePath, $"Git 상태 조회 실패: {status.Error}", Array.Empty<GitCommit>());
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("blame은 마지막 변경 단서이며 위반을 도입한 커밋의 증거가 아닙니다.");
            if (status.Output.Length > 0)
            {
                text.AppendLine("파일에 커밋되지 않은 변경이 있어 줄 매칭이 불확실합니다. blame을 생략합니다.");
                text.AppendLine(status.Output);
            }
            else if (line <= 0)
            {
                text.AppendLine("진단의 줄 정보가 없어 blame을 조회할 수 없습니다.");
            }
            else
            {
                string lineRange = $"{line},{line}";
                ProcessResult blame = await ProcessRunner.Run("git",
                    new string[] { "--literal-pathspecs", "blame", "-L", lineRange, "--", relativePath }, repository, cancellationToken);
                text.AppendLine("선택한 줄의 blame:");
                if (blame.ExitCode == 0)
                {
                    text.AppendLine(blame.Output);
                }
                else
                {
                    text.AppendLine($"조회 실패: {blame.Error}");
                }
            }

            ProcessResult log = await ProcessRunner.Run("git",
                new string[] { "--literal-pathspecs", "log", "-n", "20", "-z", "--date=short", "--format=%H%x00%ad%x00%an%x00%s", "--", relativePath },
                repository, cancellationToken);
            if (log.ExitCode != 0)
            {
                text.AppendLine($"커밋 이력 조회 실패: {log.Error}");
                return new GitHistory(repository, relativePath, text.ToString(), Array.Empty<GitCommit>());
            }

            string[] fields = log.Output.Split('\0');
            List<GitCommit> commits = new List<GitCommit>();
            for (int index = 0; index + 3 < fields.Length; index += 4)
            {
                commits.Add(new GitCommit(fields[index], fields[index + 1], fields[index + 2], fields[index + 3]));
            }
            if (commits.Count == 0)
            {
                text.AppendLine("이 파일의 커밋 이력이 없습니다.");
            }
            return new GitHistory(repository, relativePath, text.ToString(), commits);
        }

        public static async Task<string> GetDiff(GitHistory history, GitCommit commit, CancellationToken cancellationToken)
        {
            ProcessResult diff = await ProcessRunner.Run("git",
                new string[] { "--literal-pathspecs", "show", "--first-parent", "--format=", "--no-ext-diff", "--no-textconv", "--no-color", commit.ID, "--", history.RelativePath },
                history.Repository, cancellationToken);
            if (diff.ExitCode != 0)
            {
                throw new InvalidOperationException($"커밋 diff 조회 실패: {diff.Error}");
            }
            return diff.Output;
        }
    }
}
