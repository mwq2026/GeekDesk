using GeekDesk.Constant;
using GeekDesk.Control.Other;
using GeekDesk.ViewModel;
using HandyControl.Data;
using Microsoft.Win32;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Formatters.Binary;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using static GeekDesk.Control.Other.GlobalMsgNotification;

/// <summary>
/// 提取一些代码
/// </summary>
namespace GeekDesk.Util
{
    class CommonCode
    {

        /// <summary>
        /// 获取app 数据
        /// </summary>
        /// <returns></returns>
        public static AppData GetAppDataByFile()
        {
            AppData appData;
            if (!File.Exists(Constants.DATA_FILE_PATH))
            {
                using (FileStream fs = File.Create(Constants.DATA_FILE_PATH)) { }
                appData = new AppData();
                SaveAppData(appData, Constants.DATA_FILE_PATH);
                return appData;
            }
            else
            {
                try
                {
                    using (FileStream fs = new FileStream(Constants.DATA_FILE_PATH, FileMode.Open))
                    {
                        BinaryFormatter bf = new BinaryFormatter();
                        appData = bf.Deserialize(fs) as AppData;

                        //将菜单密码写入文件
                        if (!string.IsNullOrEmpty(appData.AppConfig.MenuPassword))
                        {
                            SavePassword(appData.AppConfig.MenuPassword);
                        }
                        ClearTransientUiState(appData);
                        return appData;
                    }
                }
                catch
                {
                    DirectoryInfo dirInfo = new DirectoryInfo(Constants.DATA_FILE_BAK_DIR_PATH);
                    FileInfo[] files = dirInfo.GetFiles()
                        .Where(f => f.Extension.Equals(".bak", StringComparison.OrdinalIgnoreCase)).ToArray(); ;
                    if (files.Length > 0)
                    {
                        FileInfo[] sortedFiles = files.OrderByDescending(file => file.CreationTime).ToArray();
                        //循环获取可用备份文件
                        string bakFilePath = "";
                        foreach (FileInfo bakFile in sortedFiles)
                        {
                            if (!Directory.Exists(Constants.DATA_FILE_TEMP_DIR_PATH)) { Directory.CreateDirectory(Constants.DATA_FILE_TEMP_DIR_PATH); }
                            bakFilePath = Constants.DATA_FILE_TEMP_DIR_PATH + "\\" + bakFile.Name;
                            try
                            {
                                File.Copy(bakFile.FullName, bakFilePath, true);
                                using (FileStream fs = new FileStream(bakFilePath, FileMode.Open))
                                {
                                    BinaryFormatter bf = new BinaryFormatter();
                                    appData = bf.Deserialize(fs) as AppData;
                                }
                                DialogMsg msg = new DialogMsg();
                                msg.msg = "不幸的是, GeekDesk当前的数据文件已经损坏, " +
                                    "现在已经启用系统自动备份的数据\n\n" +
                                    "如果你有较新的备份, " +
                                    "请退出GeekDesk, " +
                                    "将备份文件重命名为:Data, " +
                                    "然后将Data覆盖到GeekDesk的根目录即可\n\n" +
                                    "启用的备份文件为: \n" + bakFilePath +
                                    "\n\n如果当前数据就是你想要的数据, 那么请不用管它";
                                GlobalMsgNotification gm = new GlobalMsgNotification(msg);
                                HandyControl.Controls.Notification ntf = HandyControl.Controls.Notification.Show(gm, ShowAnimation.Fade, true);
                                gm.ntf = ntf;
                                File.Delete(bakFilePath);
                                ClearTransientUiState(appData);
                                SaveAppData(appData, Constants.DATA_FILE_PATH);
                                return appData;
                            }
                            catch { 
                                if (File.Exists(bakFilePath))
                                {
                                    File.Delete(bakFilePath);
                                }
                            }
                        }
                        MessageBox.Show("不幸的是, GeekDesk当前的数据文件已经损坏\n如果你有备份, 请将备份文件重命名为:Data 然后将Data覆盖到GeekDesk的根目录即可!");
                        Application.Current.Shutdown();
                        return new AppData();
                    } else
                    {
                        MessageBox.Show("不幸的是, GeekDesk当前的数据文件已经损坏\n如果你有备份, 请将备份文件重命名为:Data 然后将Data覆盖到GeekDesk的根目录即可!");
                        Application.Current.Shutdown();
                        return new AppData();
                    }

                    //    if (File.Exists(Constants.DATA_FILE_BAK_PATH))
                    //{
                    //    try
                    //    {
                    //        using (FileStream fs = new FileStream(Constants.DATA_FILE_BAK_PATH, FileMode.Open))
                    //        {
                    //            BinaryFormatter bf = new BinaryFormatter();
                    //            appData = bf.Deserialize(fs) as AppData;
                    //        }

                    //        DialogMsg msg = new DialogMsg();
                    //        msg.msg = "不幸的是, GeekDesk当前的数据文件已经损坏, " +
                    //            "现在已经启用系统自动备份的数据\n\n" +
                    //            "如果你有较新的备份, " +
                    //            "请退出GeekDesk, " +
                    //            "将备份文件重命名为:Data, " +
                    //            "然后将Data覆盖到GeekDesk的根目录即可\n\n" +
                    //            "系统上次备份时间: \n" + appData.AppConfig.SysBakTime +
                    //            "\n\n如果当前数据就是你想要的数据, 那么请不用管它";
                    //        GlobalMsgNotification gm = new GlobalMsgNotification(msg);
                    //        HandyControl.Controls.Notification ntf = HandyControl.Controls.Notification.Show(gm, ShowAnimation.Fade, true);
                    //        gm.ntf = ntf;
                    //    }
                    //    catch
                    //    {
                    //        MessageBox.Show("不幸的是, GeekDesk当前的数据文件已经损坏\n如果你有备份, 请将备份文件重命名为:Data 然后将Data覆盖到GeekDesk的根目录即可!");
                    //        Application.Current.Shutdown();
                    //        return null;
                    //    }

                    //}
                    //else
                    //{
                    //    MessageBox.Show("不幸的是, GeekDesk当前的数据文件已经损坏\n如果你有备份, 请将备份文件重命名为:Data 然后将Data覆盖到GeekDesk的根目录即可!");
                    //    Application.Current.Shutdown();
                    //    return null;
                    //}

                }
            }
        }

        private readonly static object _MyLock = new object();
        private static Timer _saveTimer;
        private static AppData _pendingAppData;
        private static string _pendingFilePath;
        private const int SaveDebounceMs = 400;

        /// <summary>
        /// IsShow 只是窗口动画状态，不应随配置一起落盘。
        /// </summary>
        private static void ClearTransientUiState(AppData appData)
        {
            if (appData != null && appData.AppConfig != null)
            {
                appData.AppConfig.IsShow = null;
            }
        }

        /// <summary>
        /// 保存app 数据（短时间多次变更合并为一次写盘，避免显示/隐藏或缩放时卡住 UI）
        /// </summary>
        /// <param name="appData"></param>
        public static void SaveAppData(AppData appData, string filePath)
        {
            if (appData == null || string.IsNullOrEmpty(filePath)) return;
            lock (_MyLock)
            {
                _pendingAppData = appData;
                _pendingFilePath = filePath;
                if (_saveTimer == null)
                {
                    _saveTimer = new Timer(SaveTimerCallback, null, SaveDebounceMs, Timeout.Infinite);
                }
                else
                {
                    _saveTimer.Change(SaveDebounceMs, Timeout.Infinite);
                }
            }
        }

        private static void SaveTimerCallback(object state)
        {
            FlushSaveAppData();
        }

        public static void FlushSaveAppData()
        {
            AppData data;
            string path;
            lock (_MyLock)
            {
                data = _pendingAppData;
                path = _pendingFilePath;
                _pendingAppData = null;
                _pendingFilePath = null;
                if (_saveTimer != null)
                {
                    _saveTimer.Change(Timeout.Infinite, Timeout.Infinite);
                }
            }
            if (data == null || string.IsNullOrEmpty(path)) return;
            SaveAppDataCore(data, path);
        }

        public static void ShutdownSave()
        {
            FlushSaveAppData();
            lock (_MyLock)
            {
                if (_saveTimer != null)
                {
                    _saveTimer.Dispose();
                    _saveTimer = null;
                }
            }
        }

        private static void SaveAppDataCore(AppData appData, string filePath)
        {
            lock (_MyLock)
            {
                int dirSep = filePath.LastIndexOf("\\");
                if (!Directory.Exists(filePath.Substring(0, dirSep)))
                {
                    Directory.CreateDirectory(filePath.Substring(0, dirSep));
                }
                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    BinaryFormatter bf = new BinaryFormatter();
                    bf.Serialize(fs, appData);
                }
            }
        }


        public static void SavePassword(string password)
        {
            using (StreamWriter sw = new StreamWriter(Constants.PW_FILE_BAK_PATH))
            {
                sw.Write(password);
            }
        }

        private static string GeneraterUUID()
        {
            try
            {
                if (!File.Exists(Constants.UUID_FILE_BAK_PATH) || string.IsNullOrEmpty(GetUniqueUUID()))
                {
                    using (StreamWriter sw = new StreamWriter(Constants.UUID_FILE_BAK_PATH))
                    {
                        string uuid = Guid.NewGuid().ToString() + "-" + Constants.MY_UUID;
                        sw.Write(uuid);
                        return uuid;
                    }
                }
            } catch (Exception) { }
            return "ERROR_UUID_GeneraterUUID_" + Constants.MY_UUID;
        }

        public static string GetUniqueUUID()
        {
            try
            {
                if (File.Exists(Constants.UUID_FILE_BAK_PATH))
                {
                    using (StreamReader reader = new StreamReader(Constants.UUID_FILE_BAK_PATH))
                    {
                        return reader.ReadToEnd().Trim();
                    }
                } else
                {
                    return GeneraterUUID();
                }
            } catch(Exception) { }
            return "ERROR_UUID_GetUniqueUUID_" + Constants.MY_UUID;
        }


        public static void BakAppData()
        {

            SaveFileDialog sfd = new SaveFileDialog
            {
                Title = "备份文件",
                Filter = "bak文件(*.bak)|*.bak",
                FileName = "Data-GD-" + DateTime.Now.ToString("yyMMdd") + ".bak",
            };
            if (sfd.ShowDialog() == true)
            {
                using (FileStream fs = new FileStream(sfd.FileName, FileMode.Create))
                {
                    BinaryFormatter bf = new BinaryFormatter();
                    bf.Serialize(fs, MainWindow.appData);
                }
            }
        }



        /// <summary>
        /// 根据路径获取文件图标等信息
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public static IconInfo GetIconInfoByPath(string path)
        {
            string tempPath = path;

            //string base64 = ImageUtil.FileImageToBase64(path, System.Drawing.Imaging.ImageFormat.Png);
            //string ext = "";
            //if (!ImageUtil.IsSystemItem(path))
            //{
            //    ext = System.IO.Path.GetExtension(path).ToLower();
            //}

            string iconPath;
            //if (".lnk".Equals(ext))
            //{

            string targetPath = FileUtil.GetTargetPathByLnk(path);
            iconPath = FileUtil.GetIconPathByLnk(path);
            if (targetPath != null)
            {
                path = targetPath;
            }
            //}
            if (StringUtil.IsEmpty(iconPath))
            {
                iconPath = path;
            }

            BitmapImage bi = ImageUtil.GetBitmapIconByPath(iconPath);
            IconInfo iconInfo = new IconInfo
            {
                Path_NoWrite = path,
                LnkPath_NoWrite = tempPath,
                BitmapImage_NoWrite = bi,
                StartArg_NoWrite = FileUtil.GetArgByLnk(tempPath)
            };
            iconInfo.DefaultImage_NoWrite = iconInfo.ImageByteArr;
            iconInfo.Name_NoWrite = System.IO.Path.GetFileNameWithoutExtension(tempPath);
            if (StringUtil.IsEmpty(iconInfo.Name))
            {
                iconInfo.Name_NoWrite = path;
            }
            string relativePath = FileUtil.MakeRelativePath(Constants.APP_DIR + "GeekDesk.exe", iconInfo.Path);
            if (!string.IsNullOrEmpty(relativePath) && !relativePath.Equals(iconInfo.Path))
            {
                iconInfo.RelativePath_NoWrite = relativePath;
            }
            return iconInfo;
        }


        public static IconInfo GetIconInfoByPath_NoWrite(string path)
        {
            string tempPath = path;

            //string base64 = ImageUtil.FileImageToBase64(path, System.Drawing.Imaging.ImageFormat.Png);
            string ext = "";
            if (!ImageUtil.IsSystemItem(path))
            {
                ext = System.IO.Path.GetExtension(path).ToLower();
            }

            string iconPath = null;
            if (".lnk".Equals(ext))
            {

                string targetPath = FileUtil.GetTargetPathByLnk(path);
                iconPath = FileUtil.GetIconPathByLnk(path);
                if (targetPath != null)
                {
                    path = targetPath;
                }
            }
            if (StringUtil.IsEmpty(iconPath))
            {
                iconPath = path;
            }

            BitmapImage bi = ImageUtil.GetBitmapIconByPath(iconPath);
            IconInfo iconInfo = new IconInfo
            {
                Path_NoWrite = path,
                LnkPath_NoWrite = tempPath,
                BitmapImage_NoWrite = bi,
                StartArg_NoWrite = FileUtil.GetArgByLnk(tempPath)
            };
            iconInfo.DefaultImage_NoWrite = iconInfo.ImageByteArr;
            iconInfo.Name = System.IO.Path.GetFileNameWithoutExtension(tempPath);
            if (StringUtil.IsEmpty(iconInfo.Name))
            {
                iconInfo.Name_NoWrite = path;
            }
            return iconInfo;
        }






        /// <summary>
        /// 排序图标
        /// </summary>
        public static void SortIconList(bool sort = true)
        {
            try
            {
                if (MainWindow.appData.AppConfig.IconSortType != SortType.CUSTOM && sort)
                {
                    ObservableCollection<MenuInfo> menuList = MainWindow.appData.MenuList;
                    //List<IconInfo> list = new List<IconInfo>(menuList[MainWindow.appData.AppConfig.SelectedMenuIndex].IconList);
                    List<IconInfo> list;
                    foreach (MenuInfo menuInfo in menuList)
                    {
                        list = new List<IconInfo>(menuInfo.IconList);
                        switch (MainWindow.appData.AppConfig.IconSortType)
                        {
                            case SortType.COUNT_UP:
                                list.Sort((x, y) => x.Count.CompareTo(y.Count));
                                break;
                            case SortType.COUNT_LOW:
                                list.Sort((x, y) => y.Count.CompareTo(x.Count));
                                break;
                            case SortType.NAME_UP:
                                list.Sort((x, y) => x.Name.CompareTo(y.Name));
                                break;
                            case SortType.NAME_LOW:
                                list.Sort((x, y) => y.Name.CompareTo(x.Name));
                                break;
                        }
                        menuInfo.IconList = new ObservableCollection<IconInfo>(list);
                    }
                    MainWindow.appData.AppConfig.SelectedMenuIcons = MainWindow.appData.MenuList[MainWindow.appData.AppConfig.SelectedMenuIndex].IconList;
                }
            }
            catch (Exception) { }
            
        }



        /// <summary>
        /// 获取鼠标相对于窗口左上角的 DIP 坐标（即使窗口处于 Collapsed 也能安全换算）
        /// </summary>
        public static bool TryGetMousePositionInWindow(Window window, out Point mouse)
        {
            mouse = default;
            if (window == null) return false;

            Point screenPos = MouseUtil.GetMousePosition();
            try
            {
                if (window.IsLoaded && PresentationSource.FromVisual(window) != null)
                {
                    mouse = window.PointFromScreen(screenPos);
                    return true;
                }
            }
            catch (Exception) { }

            if (double.IsNaN(window.Left) || double.IsNaN(window.Top)) return false;

            ShowWindowFollowMouse.GetDipScale(window, out double scaleX, out double scaleY);
            mouse = new Point(screenPos.X * scaleX - window.Left, screenPos.Y * scaleY - window.Top);
            return true;
        }

        /// <summary>
        /// 判断鼠标是否在窗口内
        /// </summary>
        /// <param name="window"></param>
        /// <returns></returns>
        public static bool MouseInWindow(Window window)
        {
            if (!TryGetMousePositionInWindow(window, out Point mouse)) return false;

            double width = window.ActualWidth > 0 ? window.ActualWidth : window.Width;
            double height = window.ActualHeight > 0 ? window.ActualHeight : window.Height;
            if (double.IsNaN(width) || double.IsNaN(height)) return false;

            return mouse.X >= 0 && mouse.X <= width
                && mouse.Y >= 0 && mouse.Y <= height;
        }

    }
}
