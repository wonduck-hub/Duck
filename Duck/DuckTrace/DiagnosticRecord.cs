namespace DuckTrace
{
    internal sealed class DiagnosticRecord
    {
        public string Fingerprint { get; set; } = string.Empty;
        public string RuleID { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public int Line { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
    }
}
