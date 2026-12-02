using System.Globalization;
using System.IO;
using System.Text.Json;

namespace DuckTrace
{
    internal enum ESuppressionState
    {
        None,
        Active,
        Expired
    }

    internal sealed class Suppression
    {
        public string Fingerprint { get; set; } = string.Empty;
        public string RuleID { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public int Line { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Owner { get; set; } = string.Empty;
        public string Expires { get; set; } = string.Empty;
        public string CreatedAt { get; set; } = string.Empty;
    }

    internal static class SuppressionStore
    {
        public const string DATE_FORMAT = "yyyy-MM-dd";
        private static readonly JsonSerializerOptions OPTIONS = new JsonSerializerOptions { WriteIndented = true };

        public static IReadOnlyList<Suppression> Load(string path)
        {
            if (!File.Exists(path))
            {
                return new List<Suppression>();
            }

            try
            {
                List<Suppression>? suppressionsOrNull = JsonSerializer.Deserialize<List<Suppression>>(File.ReadAllText(path));
                if (suppressionsOrNull == null)
                {
                    throw new InvalidOperationException($"억제 파일이 비어 있습니다: {path}");
                }
                return suppressionsOrNull;
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException($"억제 파일 형식이 올바르지 않습니다: {path} ({exception.Message})");
            }
        }

        public static void Save(string path, IReadOnlyList<Suppression> suppressions)
        {
            string? directoryOrNull = Path.GetDirectoryName(Path.GetFullPath(path));
            if (directoryOrNull != null)
            {
                Directory.CreateDirectory(directoryOrNull);
            }
            File.WriteAllText(path, JsonSerializer.Serialize(suppressions, OPTIONS));
        }

        public static Suppression Create(DiagnosticRecord record, string reason, string owner, string expires)
        {
            Suppression suppression = new Suppression();
            suppression.Fingerprint = record.Fingerprint;
            suppression.RuleID = record.RuleID;
            suppression.RelativePath = record.RelativePath;
            suppression.Line = record.Line;
            suppression.Reason = reason;
            suppression.Owner = owner;
            suppression.Expires = expires;
            suppression.CreatedAt = DateTime.UtcNow.ToString("o");
            return suppression;
        }

        public static bool IsValidExpires(string expires)
        {
            if (expires.Length == 0)
            {
                return true;
            }
            DateTime parsed;
            return DateTime.TryParseExact(expires, DATE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed);
        }

        // 만료일이 지난 억제는 위반을 다시 활성 상태로 되돌린다.
        public static ESuppressionState Evaluate(DiagnosticRecord record, IReadOnlyList<Suppression> suppressions, DateTime today)
        {
            ESuppressionState state = ESuppressionState.None;
            foreach (Suppression suppression in suppressions)
            {
                if (suppression.Fingerprint != record.Fingerprint)
                {
                    continue;
                }

                if (isExpired(suppression, today))
                {
                    state = ESuppressionState.Expired;
                }
                else
                {
                    return ESuppressionState.Active;
                }
            }
            return state;
        }

        private static bool isExpired(Suppression suppression, DateTime today)
        {
            if (suppression.Expires.Length == 0)
            {
                return false;
            }

            DateTime expires;
            if (!DateTime.TryParseExact(suppression.Expires, DATE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out expires))
            {
                return true;
            }
            return today.Date > expires.Date;
        }
    }
}
