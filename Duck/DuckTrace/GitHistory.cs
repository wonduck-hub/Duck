namespace DuckTrace
{
    internal sealed class GitHistory
    {
        public string Repository { get; }
        public string RelativePath { get; }
        public string Summary { get; }
        public IReadOnlyList<GitCommit> Commits { get; }

        public GitHistory(string repository, string relativePath, string summary, IReadOnlyList<GitCommit> commits)
        {
            Repository = repository;
            RelativePath = relativePath;
            Summary = summary;
            Commits = commits;
        }
    }
}
