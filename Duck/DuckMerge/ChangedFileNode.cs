using System.Collections.ObjectModel;

namespace DuckMerge;

public sealed class ChangedFileNode
{
    public string Name { get; }

    public string RelativePath { get; }

    public string Status { get; }

    public bool IsFile { get; }

    public ObservableCollection<ChangedFileNode> Children { get; } = new ObservableCollection<ChangedFileNode>();

    public ChangedFileNode(string name, string relativePath, string status, bool isFile)
    {
        Name = name;
        RelativePath = relativePath;
        Status = status;
        IsFile = isFile;
    }
}
