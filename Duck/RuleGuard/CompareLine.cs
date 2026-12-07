namespace RuleGuard
{
    public enum ELineChange
    {
        Same,
        Added,
        Removed,
        Modified
    }

    public sealed class CompareLine
    {
        public int LeftLineNumber { get; set; }

        public string LeftText { get; set; } = string.Empty;

        public int RightLineNumber { get; set; }

        public string RightText { get; set; } = string.Empty;

        public bool HasLeftLine { get; set; }

        public bool HasRightLine { get; set; }

        public ELineChange Change { get; set; }
    }
}
