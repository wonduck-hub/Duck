using System.Diagnostics;

namespace DuckTrace
{
    internal static class ProcessRunner
    {
        public static async Task<ProcessResult> Run(string executable, IEnumerable<string> arguments, string directory, CancellationToken cancellationToken)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(executable);
            startInfo.WorkingDirectory = directory;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                if (!process.Start())
                {
                    throw new InvalidOperationException($"프로세스를 시작할 수 없습니다: {executable}");
                }

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();
                try
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    if (!process.HasExited)
                    {
                        process.Kill(true);
                    }
                    await process.WaitForExitAsync();
                    throw;
                }

                return new ProcessResult(process.ExitCode, await outputTask, await errorTask);
            }
        }
    }
}
