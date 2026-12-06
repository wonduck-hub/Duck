namespace DuckMerge;

public sealed class GitChangedFile
{
    public string RelativePath { get; }

    public string Status { get; }

    public GitChangedFile(string relativePath, string status)
    {
        RelativePath = relativePath;
        Status = status;
    }
}
