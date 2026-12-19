using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FileSynchronizer
{
    public static class cls_LogProgramFile
    {
        static string str_LogFile = Path.Combine(Application.StartupPath, @"FileSynchronizer.log");
        private static bool bl_LogToCache;
        public static bool LogToCache { get => bl_LogToCache; set => bl_LogToCache = value; }
        static string str_CacheMsg;
        static ReaderWriterLockSlim LogWriteLock = new ReaderWriterLockSlim();
        private static readonly object ExceptionLogLock = new object();
        private static readonly string str_ExceptionLogFile = Path.Combine(Application.StartupPath, "FileSynchronizer.crash.log");

        /// <summary>
        /// 初始化日志文件
        /// </summary>
        /// <param name="bl_ClearLog">此动作是否为重置日志文件</param>
        /// <returns></returns>
        public static bool InitLog(bool bl_ClearLog = false)
        {
            bl_LogToCache = false;
            if (!File.Exists(str_LogFile) || bl_ClearLog)
            {
                FileStream fs_NewLogFile = new FileStream(str_LogFile, FileMode.Create, FileAccess.Write);
                fs_NewLogFile.Close();
                fs_NewLogFile.Dispose();
                return true;
            }
            return false;
        }

        public static void LogMessage(string str_Message)
        {
            //if (!cls_FileHelper.IsFileOpen(str_LogFile))
            //{
            //    StreamWriter wr = new StreamWriter(str_LogFile, true, Encoding.UTF8);
            //    Task task = wr.WriteLineAsync(str_Message);
            //    //task.Start();
            //    wr.Close();
            //}
            //else
            //{
            //while (!cls_FileHelper.IsFileOpen(str_LogFile))

            //    {
            //        StreamWriter wr = new StreamWriter(str_LogFile, true, Encoding.UTF8);
            //        Task task = wr.WriteLineAsync(str_Message);
            //        //task.Start();
            //        wr.Close();
            //        break;
            //    }
            ////}

            //开始写入
            //fs_GlobalStream.WriteAsync(data, 0, data.Length, new System.Threading.CancellationToken());
            //清空缓冲区、关闭流
            //fs_GlobalStream.FlushAsync();
            //fs_GlobalStream.Close();
            lock (LogWriteLock)
            {
                try
                {
                    if (bl_LogToCache)
                    {
                        str_CacheMsg += str_Message;
                        if (str_CacheMsg.Length > 600)
                        {
                            LogMsgFromCacheToFile();
                        }
                        else
                        {
                            str_CacheMsg += "\n";
                        }
                    }
                    else
                    {
                        LogWriteLock.EnterWriteLock();
                        StreamWriter wr = new StreamWriter(str_LogFile, true, Encoding.UTF8);
                        wr.WriteLine(str_Message);
                        wr.Close();
                        LogWriteLock.ExitWriteLock();
                    }
                }
                catch (Exception)
                {
                    throw;
                }
            }
        }

        /// <summary>
        /// Writes full exception details through a separate synchronous path so a crash record
        /// does not depend on the regular log cache or its writer lock.
        /// </summary>
        public static void LogUnhandledException(string str_Source, object exception, bool bl_IsTerminating)
        {
            try
            {
                string str_ExceptionDetails = exception is Exception ex
                    ? ex.ToString()
                    : exception?.ToString() ?? "<null exception object>";

                string str_LogEntry =
                    "Timestamp: " + DateTime.Now.ToString("O") + Environment.NewLine +
                    "Source: " + str_Source + Environment.NewLine +
                    "ProcessId: " + System.Diagnostics.Process.GetCurrentProcess().Id + Environment.NewLine +
                    "ThreadId: " + Thread.CurrentThread.ManagedThreadId + Environment.NewLine +
                    "IsTerminating: " + bl_IsTerminating + Environment.NewLine +
                    str_ExceptionDetails + Environment.NewLine +
                    new string('-', 80) + Environment.NewLine;

                try
                {
                    lock (ExceptionLogLock)
                    {
                        File.AppendAllText(str_ExceptionLogFile, str_LogEntry, Encoding.UTF8);
                    }
                    return;
                }
                catch
                {
                    // If the application directory cannot be written, try the user's temp directory.
                }

                try
                {
                    string str_FallbackLogFile = Path.Combine(Path.GetTempPath(), "FileSynchronizer.crash.log");
                    lock (ExceptionLogLock)
                    {
                        File.AppendAllText(str_FallbackLogFile, str_LogEntry, Encoding.UTF8);
                    }
                }
                catch
                {
                    // Exception handlers must not throw while the process is already failing.
                }
            }
            catch
            {
                // Keep all failures inside the crash logger from escaping into the exception handlers.
            }
        }

        public static bool IsLogFileInUse()
        {
            bool inUse = true;

            FileStream fs = null;
            try
            {

                fs = new FileStream(str_LogFile, FileMode.Open, FileAccess.Read,

                FileShare.None);

                inUse = false;
            }
            catch
            {
            }
            finally
            {
                if (fs != null)

                    fs.Close();
            }
            return inUse;//true表示正在使用,false没有使用
        }

        public static void LogMsgFromCacheToFile()
        {
            try
            {
                LogWriteLock.EnterWriteLock();
                if (!String.IsNullOrEmpty(str_CacheMsg))
                {
                    StreamWriter wr = new StreamWriter(str_LogFile, true, Encoding.UTF8);
                    wr.WriteLine(str_CacheMsg);
                    wr.Close();
                    str_CacheMsg = String.Empty;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Error when logging to file");
                return;
            }
            finally
            {
                LogWriteLock.ExitWriteLock();
            }
        }

        public static string LogFileFullName()
        {
            return str_LogFile;
        }

        /// <summary>
        /// 打开日志
        /// </summary>
        public static void OpenProgramLog()
        {
            System.Diagnostics.Process.Start("notepad.exe", str_LogFile);
        }

        /// <summary>
        /// 删除日志文件
        /// </summary>
        public static void DeleteLogFile()
        {
            if (File.Exists(str_LogFile))
            {
                File.Delete(str_LogFile);
            }
        }
    }
}
