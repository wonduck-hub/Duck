using System.Diagnostics;
using System.IO;
using System.Text;

namespace DuckMerge;

public sealed class GitRepository
{
    private readonly string mWorkingDirectory;

    public string RootPath { get; }

    public string FolderPath { get; }

    public GitRepository(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ArgumentException("저장소 폴더 경로가 비어 있습니다.", nameof(folderPath));
        }

        mWorkingDirectory = Path.GetFullPath(folderPath);
        FolderPath = mWorkingDirectory;
        (int ExitCode, byte[] Output, string Error) result = runGitCommand("rev-parse", "--show-toplevel");
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(string.Format("선택한 폴더가 Git 저장소가 아닙니다. {0}", result.Error.Trim()));
        }

        RootPath = Path.GetFullPath(Encoding.UTF8.GetString(result.Output).TrimEnd('\r', '\n'));
    }

    public List<GitChangedFile> GetChangedFiles()
    {
        (int ExitCode, byte[] Output, string Error) result = runGitCommand("-c", "core.quotepath=false", "status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames", "--", ".");
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(string.Format("Git 변경 목록을 읽지 못했습니다. {0}", result.Error.Trim()));
        }

        string statusText = Encoding.UTF8.GetString(result.Output);
        string[] entries = statusText.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        List<GitChangedFile> changedFiles = new List<GitChangedFile>();
        foreach (string entry in entries)
        {
            if (entry.Length < 4)
            {
                continue;
            }

            string status = entry.Substring(0, 2);
            string relativePath = entry.Substring(3).Replace('\\', '/');
            changedFiles.Add(new GitChangedFile(relativePath, status));
        }

        return changedFiles;
    }

    public TextFileSnapshot ReadHeadFile(string relativePath)
    {
        string objectPath = string.Format("HEAD:{0}", relativePath.Replace('\\', '/'));
        (int ExitCode, byte[] Output, string Error) result = runGitCommand("cat-file", "-e", objectPath);
        if (result.ExitCode != 0)
        {
            return TextFileSnapshot.FromBytes(Array.Empty<byte>());
        }

        result = runGitCommand("show", objectPath);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(string.Format("HEAD의 파일을 읽지 못했습니다. {0}", result.Error.Trim()));
        }

        return TextFileSnapshot.FromBytes(result.Output);
    }

    public string GetWorkingPath(string relativePath)
    {
        string platformPath = relativePath.Replace('/', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(RootPath, platformPath));
    }

    private (int ExitCode, byte[] Output, string Error) runGitCommand(params string[] arguments)
    {
        ProcessStartInfo startInfo = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = mWorkingDirectory
        };
        startInfo.ArgumentList.Add("-C");
        startInfo.ArgumentList.Add(mWorkingDirectory);
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using (Process process = new Process())
        {
            process.StartInfo = startInfo;
            StringBuilder errorText = new StringBuilder();
            process.ErrorDataReceived += (sender, eventArgs) =>
            {
                if (eventArgs.Data != null)
                {
                    errorText.AppendLine(eventArgs.Data);
                }
            };
            process.Start();
            process.BeginErrorReadLine();
            using (MemoryStream outputStream = new MemoryStream())
            {
                process.StandardOutput.BaseStream.CopyTo(outputStream);
                process.WaitForExit();
                return (process.ExitCode, outputStream.ToArray(), errorText.ToString());
            }
        }
    }
}
