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

            BootGuardInfo guardInfo = BootGuardState.Load();
            if (guardInfo.RollbackDone)
            {
                try
                {
                    UefiBoot.ArmWindowsFallback();
                    Log("ROLLBACK_ACTIVE: automatic rollback already recorded; BootNext=Windows, old unlock chain not re-armed.");
                }
                catch (Exception ex)
                {
                    Log("ERROR keeping Windows fallback after rollback: " + ex.Message);
                }
                return 0;
            }

            bool guard = false;
            string reason = "";
            string esp = null;
            string latestDisplayLogPath = null;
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
                                latestDisplayLogPath = latest;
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
                                if (guard && guardInfo.Pending && guardInfo.InstallUtcTicks > 0)
                                {
                                    // The EFI log must have been produced by the boot that followed the
                                    // installation, not by an older boot shortly before it.
                                    DateTime logUtc = DateTime.MinValue;
                                    try { logUtc = File.GetLastWriteTimeUtc(latestDisplayLogPath); } catch { }
                                    if (logUtc.Ticks <= guardInfo.InstallUtcTicks)
                                    {
                                        guard = false;
                                        reason = "guard log is not newer than installation (" +
                                                 logUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") + " <= install)";
                                    }
                                }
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
                    if (guardInfo.Pending)
                    {
                        BootGuardState.MarkBootConfirmed();
                        Log("BOOT-GUARD CONFIRMED: first boot after installation reached Windows; guard counter cleared.");
                    }
                    int oldSlot = UefiBoot.FindOldSlot();
                    if (oldSlot >= 0)
                    {
                        UefiBoot.SetBootNext(oldSlot);
                        Log("ARM old Boot" + oldSlot.ToString("X4") + " (guard=true)");
                        return 0;
                    }
                    reason = "old CMP30HX Unlock boot slot missing";
                }
                if (guardInfo.Pending)
                {
                    PerformAutoRollback(guardInfo, reason);
                    return 0;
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

        private static void PerformAutoRollback(BootGuardInfo info, string reason)
        {
            Log("BOOT-GUARD ROLLBACK: first unlock boot did not complete a valid Windows handoff; reason=" + reason);
            bool regOk = false;
            try { regOk = RollbackTools.RestoreGpuRegistryFromBackup(info.BackupDir, Log); }
            catch (Exception ex) { Log("BOOT-GUARD ROLLBACK: registry restore exception: " + ex.Message); }
            try
            {
                RollbackTools.RestoreBootVarsFromBackup(info.BackupDir, Log);
                RollbackTools.RemoveProjectEntriesFromBootOrder(Log);
                UefiBoot.ArmWindowsFallback();
            }
            catch (Exception ex) { Log("BOOT-GUARD ROLLBACK: boot variable restore exception: " + ex.Message); }
            try { RollbackTools.DeleteBootSlotIfCreated(info, Log); }
            catch (Exception ex) { Log("BOOT-GUARD ROLLBACK: delete created slot exception: " + ex.Message); }
            try { PsUtil.DisableTask(AppPaths.Gen3Task, Log); }
            catch (Exception ex) { Log("BOOT-GUARD ROLLBACK: disable Gen3 task exception: " + ex.Message); }
            try
            {
                BootGuardState.MarkRollback(reason);
                string notice = "自动回滚保护已执行\r\n\r\n" +
                    "检测到安装后的首次解锁启动未能正常进入 Windows，已自动停止解锁启动链。\r\n" +
                    "时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                    "原因：" + reason + "\r\n\r\n" +
                    "已执行：\r\n" +
                    "  • " + (regOk ? "恢复安装前的 GPU 显示/RM 注册表快照（含 vbios/RMPcieLinkSpeed）" : "恢复 GPU 注册表失败或缺少备份，请检查 boot-task.log") + "\r\n" +
                    "  • 从 BootOrder 移除 CMP30HX 解锁/旧显示项，并设置 BootNext=Windows Boot Manager\r\n" +
                    "  • 禁用 CMP30HX-Gen3Speed 任务（ChainBootNext 保留用于回退保护）\r\n" +
                    "  • 安装目录、日志和备份保留，供重新部署或“卸载 / 清理”\r\n\r\n" +
                    "现在重启电脑会直接进入 Windows。请查看 C:\\ProgramData\\CMP30HX-Unlocker\\boot-task.log，" +
                    "确认显示器接口和显卡状态后再重新部署（可先使用“稳定预设（不开核）”）。";
                BootGuardState.WriteNotice(notice);
                Log("BOOT-GUARD ROLLBACK COMPLETE: chain stopped, registryRestored=" + regOk +
                    ", Gen3 task disabled, notice written. Installed files kept for retry/uninstall.");
            }
            catch (Exception ex)
            {
                Log("BOOT-GUARD ROLLBACK: failed to record notice/state: " + ex.Message);
            }
        }
    }
}
