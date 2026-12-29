using Common.Components;
using D2Phap.FileWatcherEx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using static FileSynchronizer.Local_Utilities;

namespace FileSynchronizer
{
    internal class cls_Files_Info_Helper
    {
        #region 变量和构造函数
        private string g_sPairID;
        private string g_sPairName;
        private string g_sDir1Path;
        private string g_sDir2Path;
        private string g_sFilterRule;
        private int g_iAutoSyncInterval;
        private DirectoryInfo g_dir1;
        private DirectoryInfo g_dir2;
        private DirectoryInfo[] g_subDir1;
        private DirectoryInfo[] g_subDir2;
        private FileInfo[] g_fileInfos1;
        private FileInfo[] g_fileInfos2;
        private FileSystemWatcherEx fw_Dir1;
        private FileSystemWatcherEx fw_Dir2;

        public cls_Files_Info_Helper(string sPairID, string sPairName, string sDirPath1, string sDirPath2, string sFilterRule, int iAutoSyncInterval)
        {
            g_sPairID = sPairID;
            g_sPairName = sPairName;
            g_sDir1Path = sDirPath1;
            g_sDir2Path = sDirPath2;
            g_sFilterRule = sFilterRule;
            g_iAutoSyncInterval = iAutoSyncInterval;
            g_dir1 = new DirectoryInfo(sDirPath1);
            g_dir2 = new DirectoryInfo(sDirPath2);
            InitFileWatchers();
            if (ValidateBothDrivesExist() && g_iAutoSyncInterval == 0)
            {
                Task.Run(() => LoadObjects());
            }
        }
        #endregion

        #region 类的事件处理
        public delegate void Dir1ObjectChangedHandler(object sender, FileChangedEvent e);
        public event Dir1ObjectChangedHandler Dir1ObjectChanged;
        public delegate void Dir2ObjectChangedHandler(object sender, FileChangedEvent e);
        public event Dir2ObjectChangedHandler Dir2ObjectChanged;
        public delegate void FileWatcherInitDoneHandler(object sender);
        public event FileWatcherInitDoneHandler FileWatcherInitDone;
        public delegate void ObjectsInforReadyHandler(object sender);
        public event ObjectsInforReadyHandler ObjectsInforReady;

        protected virtual void OnDir1ObjectChanged(FileChangedEvent e)
        {
            if (Dir1ObjectChanged != null)
            {
                Dir1ObjectChanged(this, e);
            }
        }

        protected virtual void OnDir2ObjectChanged(FileChangedEvent e)
        {
            if (Dir2ObjectChanged != null)
            {
                Dir2ObjectChanged(this, e);
            }
        }

        protected virtual void OnFileWatcherInitDone()
        {
            if (FileWatcherInitDone != null)
            {
                FileWatcherInitDone(this);
            }
        }

        protected virtual void OnObjectsInforReady()
        {
            if (ObjectsInforReady != null)
            {
                ObjectsInforReady(this);
            }
        }
        #endregion

        #region 私有方法
        private async void LoadObjects()
        {
            //lock (this)
            //{
            //Thread thread1 = new Thread(new ParameterizedThreadStart(LoadObjects1));
            //thread1.IsBackground = true;
            //thread1.Start(2);
            //Thread thread2 = new Thread(new ParameterizedThreadStart(LoadObjects2));
            //thread2.IsBackground = true;
            //thread2.Start(2);

            //await Task.Run(() => LoadObjects1(2));
            //await Task.Run(() => LoadObjects2(2));

            List<Task> tasks = new List<Task>();
            tasks.Add(Task.Run(() => LoadObjects1(2)));
            tasks.Add(Task.Run(() => LoadObjects2(2)));
            await Task.WhenAll(tasks);

            bool bObjectInfoReady = false;
            while (!bObjectInfoReady)
            {
                bObjectInfoReady = ObjectInfoReady();
                if (bObjectInfoReady)
                {
                    break;
                }
                //}
            }
            OnObjectsInforReady();
        }

        private void InitFileWatchers()
        {
            Task task = Task.Run(() =>
            {
                fw_Dir1 = new FileSystemWatcherEx(g_sDir1Path);
                fw_Dir1.IncludeSubdirectories = true;
                fw_Dir1.OnCreated += Fw_Dir1_ObjectChanged;
                fw_Dir1.OnChanged += Fw_Dir1_ObjectChanged;
                fw_Dir1.OnDeleted += Fw_Dir1_ObjectChanged;
                fw_Dir1.OnRenamed += Fw_Dir1_ObjectChanged;
                //fw_Dir1.SynchronizingObject = this;
                fw_Dir1.Start();

                fw_Dir2 = new FileSystemWatcherEx(g_sDir2Path);
                fw_Dir2.IncludeSubdirectories = true;
                fw_Dir2.OnCreated += Fw_Dir2_ObjectChanged;
                fw_Dir2.OnChanged += Fw_Dir2_ObjectChanged;
                fw_Dir2.OnDeleted += Fw_Dir2_ObjectChanged;
                fw_Dir2.OnRenamed += Fw_Dir2_ObjectChanged;
                //fw_Dir2.SynchronizingObject = this;
                fw_Dir2.Start();

                OnFileWatcherInitDone();
            });
        }

        private void LoadObjects1(object iType)
        {
            try
            {
                int i_Type = (int)iType;
                if (i_Type == 0 || i_Type == 2)
                {
                    //DirectoryInfo[] diTemp = g_dir1.GetDirectories("*", SearchOption.AllDirectories).Where(d => !d.FullName.Contains(Local_Utilities.c_FSBackup_Str)).ToArray();
                    DirectoryInfo[] diTemp = g_dir1.GetDirectories("*", SearchOption.AllDirectories);
                    g_subDir1 = diTemp;
                }
                if (i_Type == 1 || i_Type == 2)
                {
                    //FileInfo[] fiTemp = g_dir1.GetFiles("*", SearchOption.AllDirectories).Where(d => !d.FullName.Contains(Local_Utilities.c_FSBackup_Str)).ToArray();
                    FileInfo[] fiTemp = g_dir1.GetFiles("*", SearchOption.AllDirectories);
                    g_fileInfos1 = fiTemp;
                }
            }
            catch
            {

            }
        }

        private void LoadObjects2(object iType)
        {
            try
            {
                int i_Type = (int)iType;
                if (i_Type == 0 || i_Type == 2)
                {
                    //DirectoryInfo[] diTemp = g_dir2.GetDirectories("*", SearchOption.AllDirectories).Where(d => !d.FullName.Contains(Local_Utilities.c_FSBackup_Str)).ToArray();
                    DirectoryInfo[] diTemp = g_dir2.GetDirectories("*", SearchOption.AllDirectories);
                    g_subDir2 = diTemp;
                }
                if (i_Type == 1 || i_Type == 2)
                {
                    //FileInfo[] fiTemp = g_dir2.GetFiles("*", SearchOption.AllDirectories).Where(d => !d.FullName.Contains(Local_Utilities.c_FSBackup_Str)).ToArray();
                    FileInfo[] fiTemp = g_dir2.GetFiles("*", SearchOption.AllDirectories);
                    g_fileInfos2 = fiTemp;
                }
            }
            catch
            {

            }
        }

        private async void Fw_Dir1_ObjectChanged(object sender, FileChangedEvent e)
        {
            try
            {
                if (CheckFilterRule(g_sFilterRule, e.FullPath, out _)) return;
                FileHelper.ObjFromFullPath(e.FullPath, out int i_Type);
                await Task.Run(() => LoadObjects1(i_Type >= 0 ? i_Type : 2));
                OnDir1ObjectChanged(e);
            }
            catch (Exception ex)
            {
                LogWatcherException(c_Dir1_Str, e, ex);
            }
        }

        private async void Fw_Dir2_ObjectChanged(object sender, FileChangedEvent e)
        {
            try
            {
                if (CheckFilterRule(g_sFilterRule, e.FullPath, out _)) return;
                FileHelper.ObjFromFullPath(e.FullPath, out int i_Type);
                await Task.Run(() => LoadObjects2(i_Type >= 0 ? i_Type : 2));
                OnDir2ObjectChanged(e);
            }
            catch (Exception ex)
            {
                LogWatcherException(c_Dir2_Str, e, ex);
            }
        }

        internal void LogWatcherException(string dir, FileChangedEvent e, Exception ex)
        {
            string source = $"FileWatcher | Pair={g_sPairName} | Dir={dir} | Event={e?.ChangeType} | Path={e?.FullPath}";
            if (!string.IsNullOrEmpty(e?.OldFullPath))
            {
                source += $" | OldPath={e.OldFullPath}";
            }
            cls_LogProgramFile.LogUnhandledException(source, ex, false);
        }

        private bool ValidateBothDrivesExist()
        {
            string sDir1Root = Path.GetPathRoot(g_sDir1Path);
            string sDir2Root = Path.GetPathRoot(g_sDir2Path);

            bool bDriveExists1 = WinformHelper.CheckDriveExists(sDir1Root) || !NetHelper.IsLocalPath(sDir1Root);
            bool bDriveExists2 = WinformHelper.CheckDriveExists(sDir2Root) || !NetHelper.IsLocalPath(sDir2Root);

            return bDriveExists1 && bDriveExists2;
        }
        #endregion

        #region 公有方法
        public async Task<DirectoryInfo[]> FetchDirectoryInfos1(bool bIsRefresh)
        {
            if (g_subDir1 == null || bIsRefresh)
            {
                await Task.Run(() => LoadObjects1(0));
            }
            return g_subDir1;
        }

        public async Task<DirectoryInfo[]> FetchDirectoryInfos2(bool bIsRefresh)
        {
            if (g_subDir2 == null || bIsRefresh)
            {
                await Task.Run(() => LoadObjects2(0));
            }
            return g_subDir2;
        }

        public async Task<FileInfo[]> FetchFileInfos1(bool bIsRefresh)
        {
            if (g_fileInfos1 == null || bIsRefresh)
            {
                await Task.Run(() => LoadObjects1(1));
            }
            return g_fileInfos1;
        }

        public async Task<FileInfo[]> FetchFileInfos2(bool bIsRefresh)
        {
            if (g_fileInfos2 == null || bIsRefresh)
            {
                await Task.Run(() => LoadObjects2(1));
            }
            return g_fileInfos2;
        }

        public bool ObjectInfoReady()
        {
            bool bDir1Null = g_subDir1 == null;
            bool bDir2Null = g_subDir2 == null;
            bool bFile1Null = g_fileInfos1 == null;
            bool bFile2Null = g_fileInfos2 == null;
            return !(bDir1Null || bDir2Null || bFile1Null || bFile2Null);
        }

        public int TotalObjectCount()
        {
            if (!ObjectInfoReady())
            {
                return 0;
            }
            else
            {
                return g_subDir1.Length + g_subDir2.Length + g_fileInfos1.Length + g_fileInfos2.Length;
            }
        }

        public void StopPairMonitoring()
        {
            if (fw_Dir1 != null)
            {
                fw_Dir1.Stop();
                g_subDir1 = null;
                g_fileInfos1 = null;
            }
            if (fw_Dir2 != null)
            {
                fw_Dir2.Stop();
                g_subDir2 = null;
                g_fileInfos2 = null;
            }
        }

        public void StartPairMonitoring()
        {
            if (fw_Dir1 != null)
            {
                fw_Dir1.Start();
            }
            if (fw_Dir2 != null)
            {
                fw_Dir2.Start();
            }
            LoadObjects();
        }
        #endregion
    }
}
