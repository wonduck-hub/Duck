using System.IO;
using System.Text.Json;

namespace DuckTrace
{
    internal sealed class AppSettings
    {
        public const int MAX_RECENT_COUNT = 10;

        public List<string> RecentProjects { get; set; } = new List<string>();
        public bool HasWindowBounds { get; set; }
        public double Left { get; set; }
        public double Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool IsMaximized { get; set; }
        public bool IsDarkMode { get; set; }

        public void AddRecentProject(string projectPath)
        {
            RecentProjects.RemoveAll(path => string.Equals(path, projectPath, StringComparison.OrdinalIgnoreCase));
            RecentProjects.Insert(0, projectPath);
            if (RecentProjects.Count > MAX_RECENT_COUNT)
            {
                RecentProjects.RemoveRange(MAX_RECENT_COUNT, RecentProjects.Count - MAX_RECENT_COUNT);
            }
        }
    }

    internal static class SettingsStore
    {
        public static string GetDefaultPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DuckTrace", "settings.json");
        }

        public static AppSettings Load(string path)
        {
            if (!File.Exists(path))
            {
                return new AppSettings();
            }

            AppSettings? settingsOrNull = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));
            if (settingsOrNull == null)
            {
                throw new JsonException("설정 파일이 비어 있습니다.");
            }
            return settingsOrNull;
        }

        public static void Save(string path, AppSettings settings)
        {
            string? directoryOrNull = Path.GetDirectoryName(path);
            if (directoryOrNull != null)
            {
                Directory.CreateDirectory(directoryOrNull);
            }
            File.WriteAllText(path, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
