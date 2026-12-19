using System;
using System.Threading;
using System.Windows.Forms;

namespace FileSynchronizer
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);

            // async void callbacks raised on worker threads do not flow back to this Main try/catch.
            // Record unhandled process exceptions before the runtime terminates the process.
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                cls_LogProgramFile.LogUnhandledException(
                    "AppDomain.CurrentDomain.UnhandledException",
                    e.ExceptionObject,
                    e.IsTerminating);

            // Record faults from fire-and-forget Tasks if they later become unobserved.
            // Do not mark them observed; keep the runtime's existing exception policy.
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (sender, e) =>
                cls_LogProgramFile.LogUnhandledException(
                    "TaskScheduler.UnobservedTaskException",
                    e.Exception,
                    false);
            bool bl_AppRunning = false;
            Mutex _mutex = new Mutex(true, System.Diagnostics.Process.GetCurrentProcess().ProcessName, out bl_AppRunning);
            if (!bl_AppRunning)
            {
                Environment.Exit(1);
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new frm_FileSynchronizer());
            }
            catch (Exception ex)
            {
                cls_LogProgramFile.LogUnhandledException("Program.Main catch", ex, true);
                Environment.Exit(1);
            }
        }
    }
}
