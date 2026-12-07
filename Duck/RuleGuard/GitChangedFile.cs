namespace RuleGuard
{
    public sealed class GitChangedFile
    {
        public string RelativePath { get; }

        public string Status { get; }

        public bool IsDeleted { get; }

        public bool IsAdded { get; }

        public GitChangedFile(string relativePath, string status, bool bIsDeleted, bool bIsAdded)
        {
            RelativePath = relativePath;
            Status = status;
            IsDeleted = bIsDeleted;
            IsAdded = bIsAdded;
        }
    }
}
