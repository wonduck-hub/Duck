namespace RuleGuard
{
    public enum EIssueSeverity
    {
        Error,
        Warning,
        Info
    }

    public enum ECodeRegion
    {
        Boundary,
        Internal,
        Review
    }

    public sealed class CodeIssue
    {
        public string RuleID { get; }

        public string Category { get; }

        public EIssueSeverity Severity { get; }

        public ECodeRegion Region { get; }

        public int LineNumber { get; }

        public int ColumnNumber { get; }

        public string FilePath { get; }

        public string Message { get; }

        public string CodeSnippet { get; }

        public CodeIssue(string ruleID, string category, EIssueSeverity severity, ECodeRegion region, int lineNumber, int columnNumber, string filePath, string message, string codeSnippet)
        {
            RuleID = ruleID;
            Category = category;
            Severity = severity;
            Region = region;
            LineNumber = lineNumber;
            ColumnNumber = columnNumber;
            FilePath = filePath;
            Message = message;
            CodeSnippet = codeSnippet;
        }
    }
}
