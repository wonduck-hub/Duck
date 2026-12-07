using LibGit2Sharp;
using System.IO;
using RuleGuard;

namespace RuleGuard.Service
{
    internal sealed class GitRepository : IDisposable
    {
        private readonly Repository mRepository;

        public string RootPath { get; }

        public GitRepository(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                throw new ArgumentException("저장소 폴더 경로가 비어 있습니다.", nameof(folderPath));
            }

            string fullFolderPath = Path.GetFullPath(folderPath);
            string repositoryPath = Repository.Discover(fullFolderPath);
            if (string.IsNullOrEmpty(repositoryPath))
            {
                throw new InvalidOperationException("선택한 폴더가 Git 저장소 내부가 아닙니다.");
            }

            mRepository = new Repository(repositoryPath);
            RootPath = Path.GetFullPath(mRepository.Info.WorkingDirectory);
        }

        public List<GitChangedFile> GetChangedFiles()
        {
            StatusOptions statusOptions = new StatusOptions
            {
                IncludeUntracked = true,
                RecurseUntrackedDirs = true,
                IncludeIgnored = false,
                ExcludeSubmodules = true,
                DetectRenamesInIndex = true,
                DetectRenamesInWorkDir = true
            };
            RepositoryStatus repositoryStatus = mRepository.RetrieveStatus(statusOptions);
            List<GitChangedFile> changedFiles = new List<GitChangedFile>();

            foreach (StatusEntry statusEntry in repositoryStatus)
            {
                if (statusEntry.State == FileStatus.Unaltered)
                {
                    continue;
                }

                bool bIsDeleted = hasStatus(statusEntry.State, FileStatus.DeletedFromWorkdir)
                    || hasStatus(statusEntry.State, FileStatus.DeletedFromIndex)
                    || hasStatus(statusEntry.State, FileStatus.Nonexistent);
                bool bIsAdded = hasStatus(statusEntry.State, FileStatus.NewInWorkdir)
                    || hasStatus(statusEntry.State, FileStatus.NewInIndex);
                changedFiles.Add(new GitChangedFile(statusEntry.FilePath.Replace('\\', '/'), statusEntry.State.ToString(), bIsDeleted, bIsAdded));
            }

            changedFiles.Sort((leftFile, rightFile) => StringComparer.OrdinalIgnoreCase.Compare(leftFile.RelativePath, rightFile.RelativePath));
            return changedFiles;
        }

        public TextFileSnapshot ReadHeadFile(string relativePath)
        {
            Commit? headCommit = mRepository.Head.Tip;
            if (headCommit == null)
            {
                return TextFileSnapshot.FromBytes(Array.Empty<byte>());
            }

            TreeEntry? headEntry = headCommit.Tree[relativePath];
            if (headEntry == null)
            {
                return TextFileSnapshot.FromBytes(Array.Empty<byte>());
            }

            Blob? headBlobOrNull = headEntry.Target as Blob;
            if (headBlobOrNull == null)
            {
                throw new InvalidDataException("HEAD의 선택 항목은 일반 텍스트 파일이 아닙니다.");
            }

            using (Stream contentStream = headBlobOrNull.GetContentStream())
            using (MemoryStream memoryStream = new MemoryStream())
            {
                contentStream.CopyTo(memoryStream);
                return TextFileSnapshot.FromBytes(memoryStream.ToArray());
            }
        }

        public string GetWorkingPath(string relativePath)
        {
            string platformPath = relativePath.Replace('/', Path.DirectorySeparatorChar);
            string fullPath = Path.GetFullPath(Path.Combine(RootPath, platformPath));
            string rootWithSeparator = RootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Git 파일 경로가 저장소 폴더 밖을 가리킵니다.");
            }

            return fullPath;
        }

        public void Stage(string relativePath)
        {
            string workingPath = GetWorkingPath(relativePath);
            if (File.Exists(workingPath))
            {
                mRepository.Index.Add(relativePath.Replace('\\', '/'));
            }
            else
            {
                mRepository.Index.Remove(relativePath.Replace('\\', '/'));
            }
        }

        public void Commit(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("커밋 메시지를 입력하세요.", nameof(message));
            }

            RepositoryStatus repositoryStatus = mRepository.RetrieveStatus();
            if (!repositoryStatus.Staged.Any())
            {
                throw new InvalidOperationException("커밋할 스테이징 변경 사항이 없습니다.");
            }

            Signature signature = mRepository.Config.BuildSignature(DateTimeOffset.Now);
            if (signature == null)
            {
                throw new InvalidOperationException("Git 사용자 이름과 이메일이 설정되지 않았습니다. git config user.name 및 user.email을 설정하세요.");
            }

            mRepository.Commit(message.Trim(), signature, signature);
        }

        public void Dispose()
        {
            mRepository.Dispose();
        }

        private static bool hasStatus(FileStatus status, FileStatus flag)
        {
            return (status & flag) == flag;
        }
    }
}
