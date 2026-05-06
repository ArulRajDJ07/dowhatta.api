
using System.Diagnostics;

namespace DoWhatta.ModelCompiler.Runtime
{
    public static class DoWhattaCommand
    {
        public static void Run(string command, string args, string workingDir)
        {
            var process = Process.Start(new ProcessStartInfo(command, args)
            {
                WorkingDirectory = workingDir,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false
            })!;

            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new Exception(process.StandardError.ReadToEnd());
        }
    }
}
