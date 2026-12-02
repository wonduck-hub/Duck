using System.IO;
using System.Text;

namespace DuckTrace
{
    internal static class GitHistoryService
    {
        public static async Task<string> GetHistory(string filePath, int line, CancellationToken cancellationToken)
        {
            if (filePath.Length == 0 || line <= 0 || !File.Exists(filePath))
            {
                return "유효한 파일과 줄이 없어 Git 이력을 조회할 수 없습니다.";
            }

            string? directoryOrNull = Path.GetDirectoryName(filePath);
            if (directoryOrNull == null)
            {
                return $"파일 경로가 올바르지 않습니다: {filePath}";
            }
            string directory = directoryOrNull;
            ProcessResult root = await ProcessRunner.Run("git", new string[] { "rev-parse", "--show-toplevel" }, directory, cancellationToken);
            if (root.ExitCode != 0)
            {
                return $"Git 저장소를 찾을 수 없습니다: {root.Error}";
            }

            string repository = root.Output.Trim();
            string relativePath = Path.GetRelativePath(repository, filePath);
            ProcessResult status = await ProcessRunner.Run("git", new string[] { "status", "--porcelain", "--", relativePath }, repository, cancellationToken);
            if (status.ExitCode != 0)
            {
                return $"Git 상태 조회 실패: {status.Error}";
            }

            StringBuilder text = new StringBuilder();
            text.AppendLine("blame은 마지막 변경 단서이며 위반을 도입한 커밋의 증거가 아닙니다.");
            if (status.Output.Length > 0)
            {
                text.AppendLine("파일에 커밋되지 않은 변경이 있어 줄 매칭이 불확실합니다. blame을 생략합니다.");
                text.AppendLine(status.Output);
            }
            else
            {
                string lineRange = $"{line},{line}";
                ProcessResult blame = await ProcessRunner.Run("git",
                    new string[] { "blame", "-L", lineRange, "--", relativePath }, repository, cancellationToken);
                text.AppendLine("=== 선택한 줄의 blame ===");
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
                new string[] { "log", "-n", "20", "--date=short", "--format=%h %ad %an %s", "--", relativePath },
                repository, cancellationToken);
            text.AppendLine("=== 파일 관련 최근 커밋 ===");
            if (log.ExitCode == 0)
            {
                text.AppendLine(log.Output);
            }
            else
            {
                text.AppendLine($"조회 실패: {log.Error}");
            }

            ProcessResult diff = await ProcessRunner.Run("git",
                new string[] { "log", "-1", "-p", "--no-ext-diff", "--", relativePath }, repository, cancellationToken);
            text.AppendLine("=== 파일의 최근 커밋 변경 내용 ===");
            if (diff.ExitCode == 0)
            {
                text.AppendLine(diff.Output);
            }
            else
            {
                text.AppendLine($"조회 실패: {diff.Error}");
            }
            return text.ToString();
        }
    }
}
