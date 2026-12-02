using System.Text;

namespace DuckTrace
{
    internal static class ReportWriter
    {
        private const int MAX_ROWS = 200;
        private const int TOP_COUNT = 10;

        public static string CreateMarkdown(string projectName, IReadOnlyList<DiagnosticRecord> records,
            IReadOnlyList<EDiagnosticStatus>? statusesOrNull, IReadOnlyList<DiagnosticRecord>? resolvedOrNull, int suppressedCount)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine($"# DuckTrace 리포트: {projectName}");
            text.AppendLine();
            text.AppendLine($"- 생성 시각: {DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"- 표시된 진단: {records.Count}개");
            if (suppressedCount > 0)
            {
                text.AppendLine($"- 억제된 진단(제외): {suppressedCount}개");
            }
            if (statusesOrNull != null)
            {
                int newCount = statusesOrNull.Count(status => status == EDiagnosticStatus.New);
                text.AppendLine($"- 신규 {newCount}개 / 기존 {records.Count - newCount}개 / 해결됨 {(resolvedOrNull != null ? resolvedOrNull.Count : 0)}개");
            }
            text.AppendLine();
            text.AppendLine("> 분석은 빌드에서 실행된 분석기의 진단만 포함하며 모든 위반을 찾았다는 보장이 아닙니다.");
            text.AppendLine();

            text.AppendLine("## 수준별");
            text.AppendLine();
            foreach (IGrouping<string, DiagnosticRecord> group in records.GroupBy(record => record.Level).OrderBy(group => group.Key))
            {
                text.AppendLine($"- {group.Key}: {group.Count()}개");
            }
            text.AppendLine();

            text.AppendLine("## 규칙별 상위");
            text.AppendLine();
            text.AppendLine("| 규칙 | 개수 |");
            text.AppendLine("|---|---|");
            foreach (IGrouping<string, DiagnosticRecord> group in records.GroupBy(record => record.RuleID).OrderByDescending(group => group.Count()).Take(TOP_COUNT))
            {
                text.AppendLine($"| {escape(group.Key)} | {group.Count()} |");
            }
            text.AppendLine();

            text.AppendLine("## 핫스팟 파일");
            text.AppendLine();
            text.AppendLine("| 파일 | 개수 |");
            text.AppendLine("|---|---|");
            foreach (IGrouping<string, DiagnosticRecord> group in records.Where(record => record.RelativePath.Length > 0)
                .GroupBy(record => record.RelativePath).OrderByDescending(group => group.Count()).Take(TOP_COUNT))
            {
                text.AppendLine($"| {escape(group.Key)} | {group.Count()} |");
            }
            text.AppendLine();

            text.AppendLine("## 진단 목록");
            text.AppendLine();
            text.AppendLine(statusesOrNull != null ? "| 상태 | 규칙 | 수준 | 위치 | 메시지 |" : "| 규칙 | 수준 | 위치 | 메시지 |");
            text.AppendLine(statusesOrNull != null ? "|---|---|---|---|---|" : "|---|---|---|---|");
            int rowCount = 0;
            for (int index = 0; index < records.Count && rowCount < MAX_ROWS; ++index)
            {
                DiagnosticRecord record = records[index];
                string location = escape($"{record.RelativePath}:{record.Line}");
                string prefix = statusesOrNull != null ? (statusesOrNull[index] == EDiagnosticStatus.New ? "신규 | " : "기존 | ") : string.Empty;
                text.AppendLine($"| {prefix}{escape(record.RuleID)} | {escape(record.Level)} | {location} | {escape(record.Message)} |");
                ++rowCount;
            }
            if (records.Count > MAX_ROWS)
            {
                text.AppendLine();
                text.AppendLine($"처음 {MAX_ROWS}개만 표시했습니다. 전체 결과는 SARIF를 사용하세요.");
            }

            if (resolvedOrNull != null && resolvedOrNull.Count > 0)
            {
                text.AppendLine();
                text.AppendLine("## 해결된 위반");
                text.AppendLine();
                foreach (DiagnosticRecord record in resolvedOrNull.Take(MAX_ROWS))
                {
                    text.AppendLine($"- {record.RuleID} {record.RelativePath}:{record.Line} {record.Message}");
                }
            }
            return text.ToString();
        }

        private static string escape(string value)
        {
            return value.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
