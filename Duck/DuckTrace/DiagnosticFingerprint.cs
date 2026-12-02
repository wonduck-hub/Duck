using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DuckTrace
{
    internal static class DiagnosticFingerprint
    {
        public static IReadOnlyList<DiagnosticRecord> CreateRecords(IReadOnlyList<TraceDiagnostic> diagnostics, string rootDirectory)
        {
            Dictionary<string, string[]?> fileLines = new Dictionary<string, string[]?>(StringComparer.OrdinalIgnoreCase);
            List<DiagnosticRecord> records = new List<DiagnosticRecord>();
            foreach (TraceDiagnostic diagnostic in diagnostics)
            {
                string source = string.Empty;
                string relativePath = string.Empty;
                if (diagnostic.FilePath.Length > 0)
                {
                    relativePath = GetRelativePath(diagnostic.FilePath, rootDirectory);
                    string[]? linesOrNull;
                    if (!fileLines.TryGetValue(diagnostic.FilePath, out linesOrNull))
                    {
                        linesOrNull = readLinesOrNull(diagnostic.FilePath);
                        fileLines[diagnostic.FilePath] = linesOrNull;
                    }
                    if (linesOrNull != null && diagnostic.Line >= 1 && diagnostic.Line <= linesOrNull.Length)
                    {
                        source = NormalizeLine(linesOrNull[diagnostic.Line - 1]);
                    }
                }

                records.Add(CreateRecord(diagnostic.RuleID, diagnostic.Level, relativePath, diagnostic.Line, diagnostic.Message, source));
            }
            return records;
        }

        public static DiagnosticRecord CreateRecord(string ruleID, string level, string relativePath, int line, string message, string normalizedSource)
        {
            DiagnosticRecord record = new DiagnosticRecord();
            record.Fingerprint = Compute(ruleID, relativePath, normalizedSource, message);
            record.RuleID = ruleID;
            record.Level = level;
            record.RelativePath = relativePath;
            record.Line = line;
            record.Message = message;
            record.Source = normalizedSource;
            return record;
        }

        // 줄 번호가 아닌 줄 내용으로 식별하므로 위쪽에 코드가 추가되어도 같은 위반으로 인식한다.
        public static string Compute(string ruleID, string relativePath, string normalizedSource, string message)
        {
            string text = normalizedSource.Length > 0 ? normalizedSource : "msg:" + message;
            string key = ruleID + "|" + relativePath.Replace('\\', '/').ToLowerInvariant() + "|" + text;
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static string NormalizeLine(string line)
        {
            StringBuilder builder = new StringBuilder();
            bool bPreviousSpace = false;
            foreach (char character in line.Trim())
            {
                if (char.IsWhiteSpace(character))
                {
                    if (!bPreviousSpace)
                    {
                        builder.Append(' ');
                    }
                    bPreviousSpace = true;
                }
                else
                {
                    builder.Append(character);
                    bPreviousSpace = false;
                }
            }
            return builder.ToString();
        }

        public static string GetRelativePath(string filePath, string rootDirectory)
        {
            return Path.GetRelativePath(rootDirectory, filePath).Replace('\\', '/');
        }

        private static string[]? readLinesOrNull(string filePath)
        {
            try
            {
                return File.ReadAllLines(filePath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
