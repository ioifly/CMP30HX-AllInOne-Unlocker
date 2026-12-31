using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    /// <summary>
    /// Best-effort restoration helpers shared by the in-process install transaction and
    /// the Windows boot task. Backups are the ordinary per-install snapshots already
    /// created by Installer.BackupConfiguration (registry export, managed ESP files,
    /// task XML and BootOrder/BootNext variables).
    /// </summary>
    internal static class RollbackTools
    {
        public static bool RestoreGpuRegistryFromBackup(string backup, Action<string> log)
        {
            string file = Path.Combine(backup ?? "", "gpu-class.reg");
            // reg import restores existing values but does not delete values that
            // were absent in the snapshot. Remove the project's known display
            // profile values first so an absent-in-snapshot value stays absent.
            DeleteManagedGpuValues(log);
            if (string.IsNullOrEmpty(backup) || !File.Exists(file))
            {
                if (log != null) log("回滚：未找到 GPU 注册表备份 " + file);
                return false;
            }
            string regExe = Path.Combine(Environment.SystemDirectory, "reg.exe");
            ProcResult r = PsUtil.Run(regExe, "import \"" + file + "\"", 60000);
            if (log != null)
                log("回滚：恢复 GPU 类注册表 export=" + file + " exit=" + r.ExitCode);
            return r.ExitCode == 0;
        }

        private static void DeleteManagedGpuValues(Action<string> log)
        {
            try
            {
                string classKey = GpuTools.FindClassKey();
                if (string.IsNullOrEmpty(classKey)) return;
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(classKey, true))
                {
                    if (k == null) return;
                    k.DeleteValue("vbios", false);
                    foreach (string name in AppPaths.DisplayProfileDwords)
                        k.DeleteValue(name, false);
                }
                if (log != null) log("回滚：已清除项目写入的 17 个显示/RM 值与 vbios，随后按快照恢复。");
            }
            catch (Exception ex)
            {
                if (log != null) log("回滚：清除项目显示注册表值提示: " + ex.Message);
            }
        }

        public static void RestoreEspFromBackup(string espRoot, string backup, Action<string> log)
        {
            if (string.IsNullOrEmpty(espRoot) || string.IsNullOrEmpty(backup)) return;
            string backupEsp = Path.Combine(backup, "esp");
            int restored = 0;
            int removed = 0;
            int failed = 0;
            foreach (string rel in AppPaths.ManagedEspFiles)
            {
                try
                {
                    string dest = AppPaths.EspFile(espRoot, rel);
                    string src = Path.Combine(backupEsp, rel.TrimStart('\\'));
                    if (File.Exists(src))
                    {
                        string dir = Path.GetDirectoryName(dest);
                        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                        File.Copy(src, dest, true);
                        restored++;
                    }
                    else if (File.Exists(dest))
                    {
                        File.Delete(dest);
                        removed++;
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    if (log != null) log("回滚：恢复 ESP 文件失败 " + rel + ": " + ex.Message);
                }
            }
            if (log != null)
                log("回滚：ESP 文件恢复完成（还原=" + restored + "，删除新增=" + removed + "，失败=" + failed + "）。");
        }

        public static void RestoreTasksFromBackup(string backup, Action<string> log)
        {
            string backupTasks = Path.Combine(backup ?? "", "tasks");
            string schtasks = Path.Combine(Environment.SystemDirectory, "schtasks.exe");
            int restored = 0;
            int removed = 0;
            int failed = 0;
            foreach (string name in new string[] { AppPaths.ChainBootTask, AppPaths.Gen3Task, AppPaths.DisplayBootTask, AppPaths.OldPcieTask })
            {
                try
                {
                    string xml = Path.Combine(backupTasks, name + ".xml");
                    if (File.Exists(xml))
                    {
                        ProcResult r = PsUtil.Run(schtasks,
                            "/Create /TN \"" + name + "\" /XML \"" + xml + "\" /F", 45000);
                        if (r.ExitCode == 0) restored++;
                        else
                        {
                            failed++;
                            if (log != null) log("回滚：还原计划任务失败 " + name + " exit=" + r.ExitCode + " " + r.StdErr.Trim());
                        }
                    }
                    else
                    {
                        ProcResult q = PsUtil.Run(schtasks, "/Query /TN \"" + name + "\"", 20000);
                        if (q.ExitCode == 0)
                        {
                            ProcResult d = PsUtil.Run(schtasks, "/Delete /TN \"" + name + "\" /F", 30000);
                            if (d.ExitCode == 0) removed++;
                            else
                            {
                                failed++;
                                if (log != null) log("回滚：删除新增计划任务失败 " + name + " exit=" + d.ExitCode);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    if (log != null) log("回滚：处理计划任务失败 " + name + ": " + ex.Message);
                }
            }
            if (log != null)
                log("回滚：计划任务恢复完成（还原=" + restored + "，删除新增=" + removed + "，失败=" + failed + "）。");
        }

        public static void RestoreBootVarsFromBackup(string backup, Action<string> log)
        {
            try { UefiBoot.EnablePrivilege(); } catch { }
            try
            {
                string bo = Path.Combine(backup ?? "", "BootOrder.bin");
                if (File.Exists(bo))
                {
                    UefiBoot.WriteVar("BootOrder", File.ReadAllBytes(bo));
                    if (log != null) log("回滚：已恢复 BootOrder。");
                }
                string bn = Path.Combine(backup ?? "", "BootNext.bin");
                if (File.Exists(bn))
                {
                    UefiBoot.WriteVar("BootNext", File.ReadAllBytes(bn));
                    if (log != null) log("回滚：已恢复原 BootNext。");
                }
                else
                {
                    UefiBoot.ClearBootNext();
                    if (log != null) log("回滚：已删除 BootNext（安装前不存在）。");
                }
            }
            catch (Exception ex)
            {
                if (log != null) log("回滚：恢复 BootOrder/BootNext 失败: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Used after a failed boot attempt: remove every CMP30HX project entry from
        /// BootOrder (keeping Windows Boot Manager present), so the firmware cannot
        /// fall back into the just-failed chain on the next manual retry.
        /// </summary>
        public static void RemoveProjectEntriesFromBootOrder(Action<string> log)
        {
            try
            {
                UefiBoot.EnablePrivilege();
                int windows = UefiBoot.FindWindowsSlot();
                int[] order = UefiBoot.ReadBootOrder();
                List<int> filtered = new List<int>();
                HashSet<int> seen = new HashSet<int>();
                foreach (int slot in order)
                {
                    if (seen.Contains(slot)) continue;
                    seen.Add(slot);
                    filtered.Add(slot);
                }
                List<BootEntry> entries = UefiBoot.ReadEntries();
                Dictionary<int, BootEntry> bySlot = new Dictionary<int, BootEntry>();
                foreach (BootEntry e in entries) bySlot[e.Slot] = e;
                List<int> kept = new List<int>();
                foreach (int slot in filtered)
                {
                    BootEntry e;
                    if (bySlot.TryGetValue(slot, out e) && !string.IsNullOrEmpty(e.Description) &&
                        e.Description.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;
                    kept.Add(slot);
                }
                if (windows >= 0 && !kept.Contains(windows)) kept.Add(windows);
                UefiBoot.WriteBootOrder(kept.ToArray());
                if (log != null)
                    log("回滚：已从 BootOrder 移除 CMP30HX 解锁/旧显示项（保留 Windows=" + windows + "，新顺序项数=" + kept.Count + "）。");
            }
            catch (Exception ex)
            {
                if (log != null) log("回滚：过滤 BootOrder 失败: " + ex.Message);
            }
        }

        public static void DeleteBootSlotIfCreated(BootGuardInfo info, Action<string> log)
        {
            if (info == null || !info.OldSlotCreated || info.OldSlot < 0) return;
            try
            {
                UefiBoot.DeleteBootEntry(info.OldSlot);
                if (log != null) log("回滚：已删除本次新建的 Boot" + info.OldSlot.ToString("X4") + " 固件条目。");
            }
            catch (Exception ex)
            {
                if (log != null) log("回滚：删除新建 Boot" + info.OldSlot.ToString("X4") + " 失败: " + ex.Message);
            }
        }
    }
}
