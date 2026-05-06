
using System.Diagnostics;

namespace DoWhatta.ModelCompiler.Runtime
{
    public static class ProcessRestartUtil
    {
        public static void StopApi(string processName)
        {
            foreach (var process in Process.GetProcessesByName(processName))
            {
                process.Kill(true);
                process.WaitForExit();
            }
        }

        public static void StartApi(string apiDll, string workingDir)
        {
            Process.Start(new ProcessStartInfo("dotnet", apiDll)
            {
                WorkingDirectory = workingDir,
                UseShellExecute = false
            });
        }
    }
}
