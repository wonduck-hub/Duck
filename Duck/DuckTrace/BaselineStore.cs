using System.IO;
using System.Text.Json;

namespace DuckTrace
{
    internal static class BaselineStore
    {
        private const int CURRENT_VERSION = 1;
        private static readonly JsonSerializerOptions OPTIONS = new JsonSerializerOptions { WriteIndented = true };

        public static void Save(string path, IReadOnlyList<DiagnosticRecord> records)
        {
            BaselineFile file = new BaselineFile();
            file.Version = CURRENT_VERSION;
            file.CreatedAt = DateTime.UtcNow.ToString("o");
            file.Entries = new List<DiagnosticRecord>(records);

            string? directoryOrNull = Path.GetDirectoryName(Path.GetFullPath(path));
            if (directoryOrNull != null)
            {
                Directory.CreateDirectory(directoryOrNull);
            }
            File.WriteAllText(path, JsonSerializer.Serialize(file, OPTIONS));
        }

        public static IReadOnlyList<DiagnosticRecord> Load(string path)
        {
            BaselineFile? fileOrNull;
            try
            {
                fileOrNull = JsonSerializer.Deserialize<BaselineFile>(File.ReadAllText(path));
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException($"베이스라인 파일 형식이 올바르지 않습니다: {path} ({exception.Message})");
            }

            if (fileOrNull == null || fileOrNull.Version != CURRENT_VERSION)
            {
                throw new InvalidOperationException($"지원하지 않는 베이스라인 파일입니다: {path}");
            }
            return fileOrNull.Entries;
        }

        private sealed class BaselineFile
        {
            public int Version { get; set; }
            public string CreatedAt { get; set; } = string.Empty;
            public List<DiagnosticRecord> Entries { get; set; } = new List<DiagnosticRecord>();
        }
    }
}
