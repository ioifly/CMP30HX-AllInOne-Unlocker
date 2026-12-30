using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Cmp30HxAllInOne
{
    internal static class BootTask
    {
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        private static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + "\r\n";
                File.AppendAllText(AppPaths.BootTaskLog, line, new System.Text.UTF8Encoding(false));
            }
            catch { }
        }

        public static int Run()
        {
            try
            {
                UefiBoot.EnablePrivilege();
            }
            catch (Exception ex)
            {
                Log("ERROR enable privilege: " + ex.Message);
                return 1;
            }

            bool guard = false;
            string reason = "";
            string esp = null;
            try
            {
                if (!File.Exists(AppPaths.ConfigFile))
                {
                    reason = "config.ini missing";
                }
                else
                {
                    esp = PsUtil.MountEsp();
                    if (esp == null) reason = "ESP mount failed";
                    else
                    {
                        string displayEfi = AppPaths.EspFile(esp, AppPaths.DisplayEfiPath);
                        string oldEfi = AppPaths.EspFile(esp, AppPaths.OldEntryPath);
                        string txPath = AppPaths.EspFile(esp, "\\tx.ini");
                        string chainPath = AppPaths.EspFile(esp, "\\chain-target.txt");
                        string chainText = "";
                        try { chainText = File.ReadAllText(chainPath).Trim(); } catch { }
                        bool filesOk = File.Exists(displayEfi) && File.Exists(oldEfi) && File.Exists(txPath) &&
                                       string.Equals(chainText, AppPaths.DisplayEfiPath, StringComparison.OrdinalIgnoreCase);
                        if (!filesOk)
                        {
                            reason = "chain files missing/incorrect";
                        }
                        else
                        {
                            string logsDir = AppPaths.EspFile(esp, "\\EFI\\40HX\\LOGS");
                            string[] logs = Directory.Exists(logsDir) ? Directory.GetFiles(logsDir, "L*.LOG") : new string[0];
                            Array.Sort(logs, StringComparer.OrdinalIgnoreCase);
                            if (logs.Length > 20)
                            {
                                for (int i = 0; i < logs.Length - 20; i++)
                                {
                                    try { File.Delete(logs[i]); } catch { }
                                }
                            }
                            if (logs.Length == 0)
                            {
                                reason = "no display EFI log";
                            }
                            else
                            {
                                string latest = logs[logs.Length - 1];
                                string text = "";
                                try { text = File.ReadAllText(latest); } catch { }
                                bool hasHandoff = text.IndexOf("HANDOFF_READY", StringComparison.OrdinalIgnoreCase) >= 0;
                                ulong uptimeMs = GetTickCount64();
                                DateTime bootLocal = DateTime.Now.AddMilliseconds(-(double)uptimeMs);
                                DateTime limit = bootLocal.AddMinutes(-5);
                                DateTime logTime = File.GetLastWriteTime(latest);
                                bool fresh = logTime >= limit;
                                if (hasHandoff && fresh) guard = true;
                                else reason = "handoff=" + hasHandoff + " fresh=" + fresh +
                                              " log=" + logTime.ToString("yyyy-MM-dd HH:mm:ss") +
                                              " boot=" + bootLocal.ToString("yyyy-MM-dd HH:mm:ss");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                reason = "guard error: " + ex.Message;
            }

            try
            {
                if (guard)
                {
                    int oldSlot = UefiBoot.FindOldSlot();
                    if (oldSlot >= 0)
                    {
                        UefiBoot.SetBootNext(oldSlot);
                        Log("ARM old Boot" + oldSlot.ToString("X4") + " (guard=true)");
                        return 0;
                    }
                    reason = "old CMP30HX Unlock boot slot missing";
                }
                UefiBoot.ArmWindowsFallback();
                Log("FALLBACK Windows Boot Manager (guard=false; " + reason + ")");
                return guard ? 2 : 0;
            }
            catch (Exception ex)
            {
                Log("ERROR arming BootNext: " + ex.Message);
                return 3;
            }
        }
    }
}
