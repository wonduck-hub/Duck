using System.IO;
using System.Text;

namespace DuckTrace
{
    internal sealed class TraceDiagnostic
    {
        public string RuleID { get; }
        public string Level { get; }
        public string Message { get; }
        public string FilePath { get; }
        public int Line { get; }
        public string Description { get; }
        public string Status { get; set; } = string.Empty;
        public bool IsNew { get; set; }
        public bool IsSuppressed { get; set; }
        public bool IsSuppressionExpired { get; set; }

        public TraceDiagnostic(string ruleID, string level, string message, string filePath, int line, string description)
        {
            RuleID = ruleID;
            Level = level;
            Message = message;
            FilePath = filePath;
            Line = line;
            Description = description;
        }

        public string GetDetails()
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine($"{RuleID} [{Level}] {Message}");
            text.AppendLine($"{FilePath}:{Line}");
            text.AppendLine("아래 내용은 현재 디스크의 파일입니다. 분석 후 변경되었을 수 있습니다.");
            if (Description.Length > 0)
            {
                text.AppendLine(Description);
            }
            text.AppendLine();

            if (FilePath.Length == 0 || Line <= 0)
            {
                text.AppendLine("소스 위치가 없는 진단입니다.");
                return text.ToString();
            }

            try
            {
                int lineNumber = 0;
                foreach (string line in File.ReadLines(FilePath))
                {
                    ++lineNumber;
                    if (lineNumber >= Line - 4 && lineNumber <= Line + 4)
                    {
                        string marker = lineNumber == Line ? ">" : " ";
                        text.AppendLine($"{marker} {lineNumber,5}  {line}");
                    }
                    if (lineNumber >= Line + 4)
                    {
                        break;
                    }
                }

                if (lineNumber < Line)
                {
                    text.AppendLine("진단 위치가 현재 파일에 없습니다. 다시 분석하세요.");
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                text.AppendLine($"소스를 읽을 수 없습니다: {exception.Message}");
            }

            return text.ToString();
        }
    }
}
