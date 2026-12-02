using System.Diagnostics;
using System.IO;

namespace DuckTrace
{
    internal static class EditorLauncher
    {
        public static async Task<string> OpenInVisualStudio(string filePath, CancellationToken cancellationToken)
        {
            string vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Microsoft Visual Studio", "Installer", "vswhere.exe");
            if (!File.Exists(vswhere))
            {
                return "Visual Studio 설치 정보(vswhere)를 찾을 수 없습니다.";
            }

            ProcessResult result = await ProcessRunner.Run(vswhere,
                new string[] { "-latest", "-prerelease", "-property", "productPath" }, Environment.CurrentDirectory, cancellationToken);
            string devenv = result.Output.Trim().Split('\n')[0].Trim();
            if (result.ExitCode != 0 || devenv.Length == 0 || !File.Exists(devenv))
            {
                return "설치된 Visual Studio를 찾을 수 없습니다.";
            }

            return start(devenv, new string[] { "/Edit", filePath }, "Visual Studio로 파일을 열었습니다. 줄 이동은 지원하지 않습니다.");
        }

        public static string OpenInVSCode(string filePath, int line)
        {
            string[] candidates = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Microsoft VS Code", "Code.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft VS Code", "Code.exe")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    string target = line > 0 ? $"{filePath}:{line}" : filePath;
                    return start(candidate, new string[] { "--goto", target }, "VS Code로 열었습니다.");
                }
            }
            return "VS Code(Code.exe)를 찾을 수 없습니다.";
        }

        private static string start(string executable, string[] arguments, string successMessage)
        {
            ProcessStartInfo info = new ProcessStartInfo(executable);
            foreach (string argument in arguments)
            {
                info.ArgumentList.Add(argument);
            }
            info.UseShellExecute = false;

            using (Process? processOrNull = Process.Start(info))
            {
                if (processOrNull == null)
                {
                    return "편집기를 시작하지 못했습니다.";
                }
            }
            return successMessage;
        }
    }
}
