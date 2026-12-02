namespace DuckTrace
{
    internal sealed class AnalysisResult
    {
        public int ExitCode { get; }
        public string Output { get; }
        public string Sarif { get; }
        public IReadOnlyList<TraceDiagnostic> Diagnostics { get; }
        public string Notice { get; }

        public AnalysisResult(int exitCode, string output, string sarif, IReadOnlyList<TraceDiagnostic> diagnostics, string notice)
        {
            ExitCode = exitCode;
            Output = output;
            Sarif = sarif;
            Diagnostics = diagnostics;
            Notice = notice;
        }
    }
}
