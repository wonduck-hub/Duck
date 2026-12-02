namespace DuckTrace
{
    internal sealed class DiffLine
    {
        public string Text { get; }
        public string Kind { get; }

        public DiffLine(string text, bool bInHunk)
        {
            Text = text;
            if (!bInHunk && (text.StartsWith("+++ ", StringComparison.Ordinal) || text.StartsWith("--- ", StringComparison.Ordinal)))
            {
                Kind = "Header";
            }
            else if (text.StartsWith("+", StringComparison.Ordinal))
            {
                Kind = "Added";
            }
            else if (text.StartsWith("-", StringComparison.Ordinal))
            {
                Kind = "Removed";
            }
            else if (text.StartsWith("@@", StringComparison.Ordinal))
            {
                Kind = "Hunk";
            }
            else
            {
                Kind = "Context";
            }
        }
    }
}
