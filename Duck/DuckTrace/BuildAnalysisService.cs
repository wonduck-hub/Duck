using System.IO;
using System.Text.Json;

namespace DuckTrace
{
    internal static class BuildAnalysisService
    {
        public static async Task<AnalysisResult> Analyze(string projectPath, CancellationToken cancellationToken)
        {
            string? directoryOrNull = Path.GetDirectoryName(projectPath);
            if (directoryOrNull == null)
            {
                throw new InvalidOperationException($"프로젝트 경로가 올바르지 않습니다: {projectPath}");
            }
            string directory = directoryOrNull;
            string sarifPath = Path.Combine(Path.GetTempPath(), $"DuckTrace-{Guid.NewGuid():N}.sarif");
            try
            {
                string[] arguments =
                {
                    "build", projectPath, "-t:Rebuild", "-m:1", "-nologo", $"-p:ErrorLog={sarifPath}%2cversion=2.1"
                };
                ProcessResult result = await ProcessRunner.Run("dotnet", arguments, directory, cancellationToken);
                string output = result.Output + Environment.NewLine + result.Error;
                if (!File.Exists(sarifPath))
                {
                    return new AnalysisResult(result.ExitCode, output, string.Empty, new List<TraceDiagnostic>(),
                        "SARIF가 생성되지 않았습니다. 빌드 출력을 확인하세요. 분석을 완료하지 못했습니다.");
                }

                string sarif = await File.ReadAllTextAsync(sarifPath, cancellationToken);
                IReadOnlyList<TraceDiagnostic> diagnostics = readDiagnostics(sarif, directory);
                string notice = "빌드 출력을 확인하세요. 프로젝트 참조가 있으면 SARIF가 덮어써져 결과가 불완전할 수 있습니다.";
                return new AnalysisResult(result.ExitCode, output, sarif, diagnostics, notice);
            }
            finally
            {
                if (File.Exists(sarifPath))
                {
                    File.Delete(sarifPath);
                }
            }
        }

        private static IReadOnlyList<TraceDiagnostic> readDiagnostics(string sarif, string directory)
        {
            List<TraceDiagnostic> diagnostics = new List<TraceDiagnostic>();
            using (JsonDocument document = JsonDocument.Parse(sarif))
            {
                JsonElement runs = document.RootElement.GetProperty("runs");
                foreach (JsonElement run in runs.EnumerateArray())
                {
                    Dictionary<string, string> descriptions = readDescriptions(run);
                    JsonElement results;
                    if (!run.TryGetProperty("results", out results))
                    {
                        continue;
                    }

                    foreach (JsonElement result in results.EnumerateArray())
                    {
                        string ruleID = getString(result, "ruleId");
                        string level = getString(result, "level");
                        if (level.Length == 0)
                        {
                            level = "warning";
                        }
                        string message = string.Empty;
                        JsonElement messageObject;
                        if (result.TryGetProperty("message", out messageObject))
                        {
                            message = getString(messageObject, "text");
                        }

                        string filePath = string.Empty;
                        int line = 0;
                        JsonElement locations;
                        if (result.TryGetProperty("locations", out locations) && locations.GetArrayLength() > 0)
                        {
                            JsonElement physicalLocation;
                            if (locations[0].TryGetProperty("physicalLocation", out physicalLocation))
                            {
                                JsonElement artifactLocation;
                                if (physicalLocation.TryGetProperty("artifactLocation", out artifactLocation))
                                {
                                    string path = getString(artifactLocation, "uri");
                                    if (path.Length > 0)
                                    {
                                        Uri? absoluteUriOrNull;
                                        if (Uri.TryCreate(path, UriKind.Absolute, out absoluteUriOrNull) && absoluteUriOrNull.IsFile)
                                        {
                                            filePath = absoluteUriOrNull.LocalPath;
                                        }
                                        else
                                        {
                                            filePath = Path.GetFullPath(Uri.UnescapeDataString(path).Replace('/', Path.DirectorySeparatorChar), directory);
                                        }
                                    }
                                }
                                JsonElement region;
                                JsonElement startLine;
                                if (physicalLocation.TryGetProperty("region", out region) && region.TryGetProperty("startLine", out startLine))
                                {
                                    line = startLine.GetInt32();
                                }
                            }
                        }

                        string? descriptionOrNull;
                        if (!descriptions.TryGetValue(ruleID, out descriptionOrNull) || descriptionOrNull == null)
                        {
                            descriptionOrNull = string.Empty;
                        }
                        diagnostics.Add(new TraceDiagnostic(ruleID, level, message, filePath, line, descriptionOrNull));
                    }
                }
            }
            return diagnostics;
        }

        private static Dictionary<string, string> readDescriptions(JsonElement run)
        {
            Dictionary<string, string> descriptions = new Dictionary<string, string>();
            JsonElement tool;
            JsonElement driver;
            JsonElement rules;
            if (run.TryGetProperty("tool", out tool) && tool.TryGetProperty("driver", out driver)
                && driver.TryGetProperty("rules", out rules))
            {
                foreach (JsonElement rule in rules.EnumerateArray())
                {
                    string id = getString(rule, "id");
                    JsonElement description;
                    if (id.Length > 0 && rule.TryGetProperty("shortDescription", out description))
                    {
                        descriptions[id] = getString(description, "text");
                    }
                }
            }
            return descriptions;
        }

        private static string getString(JsonElement element, string property)
        {
            JsonElement value;
            if (element.TryGetProperty(property, out value) && value.ValueKind == JsonValueKind.String)
            {
                string? resultOrNull = value.GetString();
                if (resultOrNull != null)
                {
                    return resultOrNull;
                }
            }
            return string.Empty;
        }
    }
}
