using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    internal static class ConflictCleaner
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly UnicodeEncoding UnicodeLeBom = new UnicodeEncoding(false, true);
        private const string BackupFolderName = "conflict-backup";

        public static string ConflictBackupRoot
        {
            get { return Path.Combine(AppPaths.InstallDir, BackupFolderName); }
        }

        private sealed class BackupSession
        {
            public readonly string Dir;
            public readonly List<string> Records = new List<string>();
            private int _fileIndex;
            private int _dirIndex;
            private int _taskIndex;
            private int _regIndex;

            public BackupSession(string dir) { Dir = dir; }

            public string Full(string relative)
            {
                return Path.Combine(Dir, relative.Replace('/', '\\'));
            }

            public void AddMeta(string key, string value)
            {
                Records.Add("meta\t" + B64(key) + "\t" + B64(value));
            }

            public void AddRecord(string line) { Records.Add(line); }

            public bool BackupFile(string scope, string original, string sourceFull, out string rel)
            {
                rel = null;
                try
                {
                    if (!File.Exists(sourceFull)) return false;
                    Directory.CreateDirectory(Path.Combine(Dir, "files"));
                    rel = "files\\" + (_fileIndex++).ToString("D4") + ".bin";
                    File.Copy(sourceFull, Full(rel), true);
                    Records.Add("file\t" + scope + "\t" + B64(original) + "\t" + B64(rel));
                    return true;
                }
                catch { return false; }
            }

            public bool BackupDirectory(string originalFull, out string rel)
            {
                rel = null;
                try
                {
                    if (!Directory.Exists(originalFull)) return false;
                    Directory.CreateDirectory(Path.Combine(Dir, "dirs"));
                    rel = "dirs\\" + (_dirIndex++).ToString("D4");
                    CopyTree(originalFull, Full(rel));
                    Records.Add("dir\tH\t" + B64(originalFull) + "\t" + B64(rel));
                    return true;
                }
                catch { return false; }
            }

            public bool BackupTask(string name, string path, string xml, out string rel)
            {
                rel = null;
                try
                {
                    if (string.IsNullOrEmpty(xml)) return false;
                    Directory.CreateDirectory(Path.Combine(Dir, "tasks"));
                    rel = "tasks\\" + (_taskIndex++).ToString("D4") + ".xml";
                    File.WriteAllText(Full(rel), xml, UnicodeLeBom);
                    Records.Add("task\t" + B64(name) + "\t" + B64(path) + "\t" + B64(rel));
                    return true;
                }
                catch { return false; }
            }

            public bool BackupRegFile(string recordKind, string keyPath, out string rel)
            {
                rel = null;
                try
                {
                    Directory.CreateDirectory(Path.Combine(Dir, "reg"));
                    rel = "reg\\" + (_regIndex++).ToString("D4") + ".reg";
                    string file = Full(rel);
                    string regExe = Path.Combine(Environment.SystemDirectory, "reg.exe");
                    ProcResult r = PsUtil.Run(regExe, "export \"" + keyPath + "\" \"" + file + "\" /y", 30000);
                    if (r.ExitCode != 0 || !File.Exists(file)) return false;
                    if (recordKind == "service")
                        Records.Add("service\t" + B64(keyPath) + "\t" + B64(rel));
                    else
                        Records.Add("regkey\t" + B64(keyPath) + "\t" + B64(rel));
                    return true;
                }
                catch { return false; }
            }

            public bool BackupRegValue(string hive, string subKey, string name, out string kind, out string dataB64)
            {
                kind = "";
                dataB64 = "";
                try
                {
                    using (RegistryKey root = OpenHive(hive))
                    using (RegistryKey k = root.OpenSubKey(subKey, false))
                    {
                        if (k == null) return false;
                        object data = k.GetValue(name, null);
                        if (data == null) return false;
                        RegistryValueKind rk = k.GetValueKind(name);
                        string encoded;
                        if (!EncodeRegistryValue(rk, data, out kind, out encoded)) return false;
                        dataB64 = encoded;
                        Records.Add("regvalue\t" + hive + "\t" + B64(subKey) + "\t" + B64(name) + "\t" + kind + "\t" + dataB64);
                        return true;
                    }
                }
                catch { return false; }
            }

            public bool BackupBootEntry(int slot, out string rel)
            {
                rel = null;
                try
                {
                    byte[] raw = UefiBoot.ReadVar("Boot" + slot.ToString("X4"));
                    if (raw == null) return false;
                    Directory.CreateDirectory(Path.Combine(Dir, "nvram"));
                    rel = "nvram\\Boot" + slot.ToString("X4") + ".bin";
                    File.WriteAllBytes(Full(rel), raw);
                    Records.Add("boot\t" + slot.ToString() + "\t" + B64(rel));
                    return true;
                }
                catch { return false; }
            }

            public bool BackupBootOrderAndNext()
            {
                bool ok = false;
                try
                {
                    Directory.CreateDirectory(Path.Combine(Dir, "nvram"));
                    byte[] order = UefiBoot.ReadVar("BootOrder");
                    if (order != null)
                    {
                        string rel = "nvram\\BootOrder.bin";
                        File.WriteAllBytes(Full(rel), order);
                        Records.Add("bootorder\t1\t" + B64(rel));
                    }
                    else
                    {
                        Records.Add("bootorder\t0\t");
                    }
                    byte[] next = UefiBoot.ReadVar("BootNext");
                    if (next != null)
                    {
                        string rel = "nvram\\BootNext.bin";
                        File.WriteAllBytes(Full(rel), next);
                        Records.Add("bootnext\t1\t" + B64(rel));
                    }
                    else
                    {
                        Records.Add("bootnext\t0\t");
                    }
                    ok = true;
                }
                catch { ok = false; }
                return ok;
            }

            public void WriteManifest()
            {
                try
                {
                    Directory.CreateDirectory(Dir);
                    File.WriteAllText(Full("manifest.txt"), string.Join("\r\n", Records.ToArray()) + "\r\n", Utf8NoBom);
                }
                catch { }
            }
        }

        public static ConflictCleanupResult Clean(IList<ConflictComponent> components, Action<string> log)
        {
            ConflictCleanupResult result = new ConflictCleanupResult();
            if (!Installer.IsAdministrator())
                throw new InvalidOperationException("需要管理员权限才能清除冲突组件。");
            if (components == null || components.Count == 0)
            {
                result.Summary = "没有选中任何组件。";
                return result;
            }
            List<ConflictCleanupOp> ops = CollectOperations(components, result);
            if (ops.Count == 0)
            {
                result.Summary = "选中的组件没有可自动清除的项。";
                return result;
            }

            bool needEsp = false;
            bool needBoot = false;
            foreach (ConflictCleanupOp op in ops)
            {
                if (op.Scope == "E") needEsp = true;
                if (op.Kind == ConflictOpKind.Boot) needBoot = true;
            }

            string esp = needEsp ? PsUtil.MountEsp() : null;
            if (needEsp && esp == null)
                AddMessage(result, log, "无法挂载 ESP；ESP 文件不会被改动。");
            if (needBoot)
            {
                try { UefiBoot.EnablePrivilege(); }
                catch (Exception ex)
                {
                    AddMessage(result, log, "无法启用固件变量权限：" + ex.Message);
                    needBoot = false;
                }
            }

            string backupDir = CreateBackupDirectory();
            if (backupDir == null) throw new InvalidOperationException("无法创建冲突清理备份目录。");
            BackupSession session = new BackupSession(backupDir);
            session.AddMeta("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            session.AddMeta("tool", AppPaths.AppVersion);
            foreach (ConflictComponent c in components) session.AddMeta("component", c.Title);
            if (needBoot)
            {
                bool snapshot = session.BackupBootOrderAndNext();
                if (!snapshot)
                {
                    AddMessage(result, log, "无法备份 BootOrder/BootNext；为保证可还原，将跳过固件启动项清除。");
                    needBoot = false;
                }
            }

            result.BackupDir = backupDir;
            result.ComponentsCleaned = components.Count;
            Log(log, "冲突清理开始，备份目录: " + backupDir);
            int index = 0;
            foreach (ConflictCleanupOp op in ops)
            {
                index++;
                bool ok = false;
                bool skipped = false;
                try
                {
                    switch (op.Kind)
                    {
                        case ConflictOpKind.Task: ok = CleanTask(op, session, esp, result, log); break;
                        case ConflictOpKind.Service: ok = CleanService(op, session, result, log); break;
                        case ConflictOpKind.Boot: ok = CleanBootEntry(op, session, needBoot, result, log); break;
                        case ConflictOpKind.BootFallback: ok = CleanBootFallback(op, session, esp, result, log); break;
                        case ConflictOpKind.File: ok = CleanFile(op, session, esp, result, log); break;
                        case ConflictOpKind.Dir: ok = CleanDirectory(op, session, result, log); break;
                        case ConflictOpKind.RegKey: ok = CleanRegistryKey(op, session, result, log); break;
                        case ConflictOpKind.RegValue: ok = CleanRegistryValue(op, session, result, log); break;
                        default: skipped = true; break;
                    }
                }
                catch (Exception ex)
                {
                    AddMessage(result, log, "操作失败 [" + op.Kind + " " + op.Target + "]: " + ex.Message);
                    result.ItemsFailed++;
                }
                if (ok)
                {
                    result.ItemsRemoved++;
                    Log(log, "已清除 [" + op.Kind + "] " + op.Target);
                }
                else if (!skipped)
                {
                    // Specific methods already reported a reason when they
                    // decided not to touch a missing/locked/invalid item.
                }
            }
            session.WriteManifest();
            result.Success = result.ItemsFailed == 0;
            result.Summary = "已处理 " + result.ItemsRemoved + " 项，失败 " + result.ItemsFailed + " 项。";
            Log(log, "冲突清理结束：" + result.Summary);
            return result;
        }

        public static ConflictCleanupResult RestoreLatest(Action<string> log)
        {
            ConflictBackupInfo latest = GetLatestBackup();
            if (latest == null) throw new InvalidOperationException("没有找到可还原的冲突清理备份。");
            return Restore(latest.Directory, log);
        }

        public static ConflictBackupInfo GetLatestBackup()
        {
            try
            {
                if (!Directory.Exists(ConflictBackupRoot)) return null;
                string[] dirs = Directory.GetDirectories(ConflictBackupRoot);
                Array.Sort(dirs, delegate(string a, string b)
                {
                    return Directory.GetLastWriteTimeUtc(b).CompareTo(Directory.GetLastWriteTimeUtc(a));
                });
                foreach (string dir in dirs)
                {
                    string manifest = Path.Combine(dir, "manifest.txt");
                    if (!File.Exists(manifest)) continue;
                    ConflictBackupInfo info = ReadBackupInfo(dir);
                    if (info != null) return info;
                }
            }
            catch { }
            return null;
        }

        public static ConflictCleanupResult Restore(string backupDir, Action<string> log)
        {
            ConflictCleanupResult result = new ConflictCleanupResult();
            if (!Installer.IsAdministrator())
                throw new InvalidOperationException("需要管理员权限才能还原冲突组件。");
            if (string.IsNullOrEmpty(backupDir) || !Directory.Exists(backupDir))
                throw new DirectoryNotFoundException("冲突清理备份目录不存在: " + backupDir);
            string manifestPath = Path.Combine(backupDir, "manifest.txt");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("冲突清理备份缺少 manifest.txt。", manifestPath);
            result.Restored = true;
            result.BackupDir = backupDir;

            string[] lines = File.ReadAllLines(manifestPath, Utf8NoBom);
            List<string[]> fileRecords = new List<string[]>();
            List<string[]> dirRecords = new List<string[]>();
            List<string[]> taskRecords = new List<string[]>();
            List<string[]> regImportRecords = new List<string[]>();
            List<string[]> regValueRecords = new List<string[]>();
            List<string[]> bootRecords = new List<string[]>();
            string[] bootOrder = null;
            string[] bootNext = null;
            foreach (string line in lines)
            {
                if (string.IsNullOrEmpty(line)) continue;
                string[] f = line.Split('\t');
                if (f.Length < 2 || f[0] == "meta") continue;
                if (f[0] == "file") fileRecords.Add(f);
                else if (f[0] == "dir") dirRecords.Add(f);
                else if (f[0] == "task") taskRecords.Add(f);
                else if (f[0] == "service" || f[0] == "regkey") regImportRecords.Add(f);
                else if (f[0] == "regvalue") regValueRecords.Add(f);
                else if (f[0] == "boot") bootRecords.Add(f);
                else if (f[0] == "bootorder") bootOrder = f;
                else if (f[0] == "bootnext") bootNext = f;
            }

            bool needEsp = false;
            foreach (string[] f in fileRecords) if (f[1] == "E") needEsp = true;
            foreach (string[] f in dirRecords) if (f[1] == "E") needEsp = true;
            string esp = needEsp ? PsUtil.MountEsp() : null;
            if (needEsp && esp == null)
                AddMessage(result, log, "无法挂载 ESP；ESP 文件无法还原。");

            foreach (string[] f in fileRecords)
            {
                try
                {
                    if (f.Length < 4) continue;
                    string scope = f[1];
                    string original = U(f[2]);
                    string rel = U(f[3]);
                    string source = Path.Combine(backupDir, rel);
                    if (!File.Exists(source)) continue;
                    if (scope == "E" && string.IsNullOrEmpty(esp)) { result.ItemsFailed++; continue; }
                    string target = scope == "E" ? AppPaths.EspFile(esp, original) : original;
                    if (target == null) continue;
                    RestoreFile(source, target);
                }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "还原文件失败: " + ex.Message);
                }
            }
            foreach (string[] f in dirRecords)
            {
                try
                {
                    if (f.Length < 4) continue;
                    string scope = f[1];
                    string original = U(f[2]);
                    string rel = U(f[3]);
                    string source = Path.Combine(backupDir, rel);
                    if (!Directory.Exists(source)) continue;
                    if (scope == "E" && string.IsNullOrEmpty(esp)) { result.ItemsFailed++; continue; }
                    string target = scope == "E" ? AppPaths.EspFile(esp, original) : original;
                    if (target == null) continue;
                    CopyTree(source, target);
                }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "还原目录失败: " + ex.Message);
                }
            }
            foreach (string[] f in regImportRecords)
            {
                try
                {
                    if (f.Length < 3) continue;
                    string key = U(f[1]);
                    string rel = U(f[2]);
                    string file = Path.Combine(backupDir, rel);
                    if (!File.Exists(file)) continue;
                    ProcResult r = PsUtil.Run(Path.Combine(Environment.SystemDirectory, "reg.exe"),
                        "import \"" + file + "\"", 60000);
                    if (r.ExitCode != 0) throw new InvalidOperationException("reg import exit=" + r.ExitCode);
                    Log(log, "已还原注册表/服务: " + key);
                }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "还原注册表/服务失败: " + ex.Message);
                }
            }
            foreach (string[] f in regValueRecords)
            {
                try
                {
                    if (f.Length < 6) continue;
                    string hive = f[1];
                    string subKey = U(f[2]);
                    string name = U(f[3]);
                    string kind = f[4];
                    string dataB64 = f[5];
                    string message;
                    if (!RestoreRegistryValue(hive, subKey, name, kind, dataB64, out message))
                        throw new InvalidOperationException(message);
                }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "还原注册表值失败: " + ex.Message);
                }
            }
            foreach (string[] f in taskRecords)
            {
                try
                {
                    if (f.Length < 4) continue;
                    string name = U(f[1]);
                    string path = U(f[2]);
                    string rel = U(f[3]);
                    string file = Path.Combine(backupDir, rel);
                    if (!File.Exists(file)) continue;
                    RestoreTask(name, path, file);
                    Log(log, "已还原计划任务: " + path + name);
                }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "还原计划任务失败: " + ex.Message);
                }
            }

            if (bootRecords.Count > 0 || bootOrder != null || bootNext != null)
            {
                try { UefiBoot.EnablePrivilege(); }
                catch (Exception ex)
                {
                    result.ItemsFailed++;
                    AddMessage(result, log, "无法启用固件变量权限，UEFI 启动项未还原: " + ex.Message);
                }
                foreach (string[] f in bootRecords)
                {
                    try
                    {
                        if (f.Length < 3) continue;
                        int slot = int.Parse(f[1]);
                        string rel = U(f[2]);
                        string file = Path.Combine(backupDir, rel);
                        if (!File.Exists(file)) continue;
                        UefiBoot.WriteVar("Boot" + slot.ToString("X4"), File.ReadAllBytes(file));
                    }
                    catch (Exception ex)
                    {
                        result.ItemsFailed++;
                        AddMessage(result, log, "还原 UEFI 启动项失败: " + ex.Message);
                    }
                }
                if (bootOrder != null)
                {
                    try
                    {
                        if (bootOrder[1] == "1")
                        {
                            string file = Path.Combine(backupDir, U(bootOrder[2]));
                            UefiBoot.WriteVar("BootOrder", File.ReadAllBytes(file));
                        }
                        else UefiBoot.DeleteVar("BootOrder");
                    }
                    catch (Exception ex)
                    {
                        result.ItemsFailed++;
                        AddMessage(result, log, "还原 BootOrder 失败: " + ex.Message);
                    }
                }
                if (bootNext != null)
                {
                    try
                    {
                        if (bootNext[1] == "1")
                        {
                            string file = Path.Combine(backupDir, U(bootNext[2]));
                            UefiBoot.WriteVar("BootNext", File.ReadAllBytes(file));
                        }
                        else UefiBoot.DeleteVar("BootNext");
                    }
                    catch (Exception ex)
                    {
                        result.ItemsFailed++;
                        AddMessage(result, log, "还原 BootNext 失败: " + ex.Message);
                    }
                }
                Log(log, "已还原 UEFI 启动项/BootOrder/BootNext。");
            }

            result.Success = result.ItemsFailed == 0;
            result.Summary = "冲突清理还原完成，失败 " + result.ItemsFailed + " 项。";
            Log(log, result.Summary);
            return result;
        }

        public static bool HasBackup()
        {
            return GetLatestBackup() != null;
        }

        // ------------------------------------------------------------------
        // Operation execution
        // ------------------------------------------------------------------
        private static List<ConflictCleanupOp> CollectOperations(IList<ConflictComponent> components, ConflictCleanupResult result)
        {
            List<ConflictCleanupOp> ops = new List<ConflictCleanupOp>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ConflictComponent c in components)
            {
                if (c == null || !c.CleanSupported) continue;
                foreach (ConflictArtifact a in c.Artifacts)
                {
                    foreach (ConflictCleanupOp op in a.Ops)
                    {
                        string key = op.Kind + "|" + op.Scope + "|" + op.Hive + "|" + op.Target + "|" + op.Target2 + "|" + op.Target3;
                        if (seen.Add(key)) ops.Add(op);
                    }
                }
            }
            ops.Sort(delegate(ConflictCleanupOp a, ConflictCleanupOp b)
            {
                int oa = OperationOrder(a.Kind);
                int ob = OperationOrder(b.Kind);
                if (oa != ob) return oa.CompareTo(ob);
                if (a.Kind == ConflictOpKind.Dir)
                {
                    return b.Target.Length.CompareTo(a.Target.Length);
                }
                return string.Compare(a.Target, b.Target, StringComparison.OrdinalIgnoreCase);
            });
            return ops;
        }

        private static int OperationOrder(string kind)
        {
            if (kind == ConflictOpKind.Task) return 0;
            if (kind == ConflictOpKind.Service) return 1;
            if (kind == ConflictOpKind.BootFallback) return 2;
            if (kind == ConflictOpKind.Boot) return 3;
            if (kind == ConflictOpKind.RegValue) return 4;
            if (kind == ConflictOpKind.RegKey) return 5;
            if (kind == ConflictOpKind.File) return 6;
            if (kind == ConflictOpKind.Dir) return 7;
            return 99;
        }

        private static bool CleanTask(ConflictCleanupOp op, BackupSession session, string esp,
            ConflictCleanupResult result, Action<string> log)
        {
            string name = op.Target;
            string path = op.Target2 ?? "\\";
            string xml;
            if (!TryExportTask(name, path, out xml))
            {
                Log(log, "跳过计划任务（无法导出或不复存在）: " + path + name);
                return false;
            }
            string rel;
            if (!session.BackupTask(name, path, xml, out rel))
            {
                AddMessage(result, log, "无法备份计划任务，未删除: " + path + name);
                result.ItemsFailed++;
                return false;
            }
            string script =
                "$t = Get-ScheduledTask -TaskName " + PsQuote(name) + " -TaskPath " + PsQuote(path) + " -ErrorAction SilentlyContinue; " +
                "if($t){ try { Stop-ScheduledTask -InputObject $t -ErrorAction SilentlyContinue } catch {}; " +
                "Unregister-ScheduledTask -InputObject $t -Confirm:$false -ErrorAction Stop; }";
            ProcResult r = PsUtil.RunPS(script, 60000);
            if (r.ExitCode != 0)
            {
                AddMessage(result, log, "删除计划任务失败: " + path + name + " " + r.StdErr);
                result.ItemsFailed++;
                return false;
            }
            return true;
        }

        private static bool CleanService(ConflictCleanupOp op, BackupSession session,
            ConflictCleanupResult result, Action<string> log)
        {
            string name = op.Target;
            if (!ServiceExists(name))
            {
                Log(log, "跳过服务（不存在）: " + name);
                return false;
            }
            string rel;
            if (!session.BackupRegFile("service", @"HKLM\SYSTEM\CurrentControlSet\Services\" + name, out rel))
            {
                AddMessage(result, log, "无法备份服务注册表键，未删除: " + name);
                result.ItemsFailed++;
                return false;
            }
            string script =
                "$s = Get-Service -Name " + PsQuote(name) + " -ErrorAction SilentlyContinue; " +
                "if($s){ Stop-Service -InputObject $s -Force -ErrorAction SilentlyContinue }; " +
                "$out = & sc.exe delete " + PsQuote(name) + " 2>&1; " +
                "if($LASTEXITCODE -ne 0){ Write-Output ($out -join ' '); exit 1 }";
            ProcResult r = PsUtil.RunPS(script, 60000);
            if (r.ExitCode != 0)
            {
                AddMessage(result, log, "删除服务失败: " + name);
                result.ItemsFailed++;
                return false;
            }
            return true;
        }

        private static bool CleanBootEntry(ConflictCleanupOp op, BackupSession session, bool needBoot,
            ConflictCleanupResult result, Action<string> log)
        {
            if (!needBoot) return false;
            int slot;
            if (!int.TryParse(op.Target, out slot))
            {
                result.ItemsFailed++;
                return false;
            }
            string rel;
            if (!session.BackupBootEntry(slot, out rel))
            {
                Log(log, "跳过 UEFI 启动项（读不到 Boot" + slot.ToString("X4") + "）");
                return false;
            }
            byte[] raw = UefiBoot.ReadVar("Boot" + slot.ToString("X4"));
            if (raw == null) return false;
            UefiBoot.DeleteVar("Boot" + slot.ToString("X4"));
            int[] order = UefiBoot.ReadBootOrder();
            List<int> kept = new List<int>();
            foreach (int s in order) if (s != slot) kept.Add(s);
            UefiBoot.WriteBootOrder(kept.ToArray());
            try
            {
                byte[] bn = UefiBoot.ReadVar("BootNext");
                if (bn != null && bn.Length == 2 && BitConverter.ToUInt16(bn, 0) == slot)
                    UefiBoot.ArmWindowsFallback();
            }
            catch { }
            return true;
        }

        private static bool CleanBootFallback(ConflictCleanupOp op, BackupSession session, string esp,
            ConflictCleanupResult result, Action<string> log)
        {
            if (string.IsNullOrEmpty(esp)) return false;
            string currentRel = op.Target;
            string bakRel = op.Target2 ?? "";
            string installedRel = op.Target3 ?? "";
            string current = AppPaths.EspFile(esp, "\\" + currentRel.TrimStart('\\'));
            string bak = string.IsNullOrEmpty(bakRel) ? null : AppPaths.EspFile(esp, "\\" + bakRel.TrimStart('\\'));
            string installed = string.IsNullOrEmpty(installedRel) ? null : AppPaths.EspFile(esp, "\\" + installedRel.TrimStart('\\'));

            byte[] currentBytes = SafeRead(current);
            byte[] bakBytes = SafeRead(bak);
            byte[] installedBytes = SafeRead(installed);
            if (bakBytes != null)
            {
                if (bakBytes.Length == 0 || LooksLikeUnlockEfi(bakBytes))
                {
                    AddMessage(result, log, "40HX 备用文件无效，未修改默认回退: " + (bakRel ?? ""));
                    result.ItemsFailed++;
                    return false;
                }
                if (currentBytes != null && !BytesEqual(currentBytes, bakBytes) &&
                    (installedBytes == null || !BytesEqual(currentBytes, installedBytes)))
                {
                    AddMessage(result, log, "默认 bootx64.efi 已被其他程序更改，未自动还原（请参考 40HX EFI_RECOVERY.md）。");
                    result.ItemsFailed++;
                    return false;
                }
                string relCurrent;
                if (currentBytes != null && !session.BackupFile("E", currentRel, current, out relCurrent))
                {
                    AddMessage(result, log, "无法备份默认启动回退文件，未修改: " + currentRel);
                    result.ItemsFailed++;
                    return false;
                }
                string relBak;
                if (!session.BackupFile("E", bakRel, bak, out relBak))
                {
                    AddMessage(result, log, "无法备份 40HX 备用文件，未修改: " + bakRel);
                    result.ItemsFailed++;
                    return false;
                }
                if (currentBytes == null || !BytesEqual(currentBytes, bakBytes))
                    File.WriteAllBytes(current, bakBytes);
                try { File.Delete(bak); }
                catch (Exception ex)
                {
                    AddMessage(result, log, "恢复默认启动回退后删除 .40hx.bak 失败: " + ex.Message);
                    result.ItemsFailed++;
                    return false;
                }
                return true;
            }
            if (installedBytes != null && currentBytes != null && BytesEqual(currentBytes, installedBytes))
            {
                string relCurrent;
                if (!session.BackupFile("E", currentRel, current, out relCurrent))
                {
                    AddMessage(result, log, "无法备份 40HX 默认启动回退文件，未删除: " + currentRel);
                    result.ItemsFailed++;
                    return false;
                }
                File.Delete(current);
                return true;
            }
            Log(log, "跳过 40HX 启动回退文件（未发现可验证的回退关系）");
            return false;
        }

        private static bool CleanFile(ConflictCleanupOp op, BackupSession session, string esp,
            ConflictCleanupResult result, Action<string> log)
        {
            string full = ResolvePath(op.Scope, op.Target, esp);
            if (full == null) return false;
            if (!File.Exists(full))
            {
                return false;
            }
            string rel;
            if (!session.BackupFile(op.Scope, op.Target, full, out rel))
            {
                AddMessage(result, log, "无法备份文件，未删除: " + full);
                result.ItemsFailed++;
                return false;
            }
            try { File.Delete(full); }
            catch (Exception ex)
            {
                AddMessage(result, log, "删除文件失败: " + full + " " + ex.Message);
                result.ItemsFailed++;
                return false;
            }
            return true;
        }

        private static bool CleanDirectory(ConflictCleanupOp op, BackupSession session,
            ConflictCleanupResult result, Action<string> log)
        {
            string path = op.Target;
            if (!IsSafeDirectory(path))
            {
                AddMessage(result, log, "拒绝删除不安全目录: " + path);
                result.ItemsFailed++;
                return false;
            }
            if (!Directory.Exists(path)) return false;
            string rel;
            if (!session.BackupDirectory(path, out rel))
            {
                AddMessage(result, log, "无法备份目录，未删除: " + path);
                result.ItemsFailed++;
                return false;
            }
            try
            {
                Directory.Delete(path, true);
                return true;
            }
            catch (Exception ex)
            {
                AddMessage(result, log, "删除目录失败（可能有文件占用，关闭相关程序后重试）: " + path + " " + ex.Message);
                result.ItemsFailed++;
                return false;
            }
        }

        private static bool CleanRegistryKey(ConflictCleanupOp op, BackupSession session,
            ConflictCleanupResult result, Action<string> log)
        {
            string key = op.Target;
            if (string.IsNullOrEmpty(key)) return false;
            string rel;
            if (!session.BackupRegFile("regkey", key, out rel))
            {
                Log(log, "跳过注册表键（不存在或无法备份）: " + key);
                return false;
            }
            ProcResult r = PsUtil.Run(Path.Combine(Environment.SystemDirectory, "reg.exe"),
                "delete \"" + key + "\" /f", 30000);
            if (r.ExitCode != 0)
            {
                AddMessage(result, log, "删除注册表键失败: " + key);
                result.ItemsFailed++;
                return false;
            }
            return true;
        }

        private static bool CleanRegistryValue(ConflictCleanupOp op, BackupSession session,
            ConflictCleanupResult result, Action<string> log)
        {
            string kind;
            string dataB64;
            if (!session.BackupRegValue(op.Hive, op.Target, op.Target2, out kind, out dataB64))
            {
                Log(log, "跳过注册表值（不存在或类型不支持）: " + op.Target + "\\" + op.Target2);
                return false;
            }
            try
            {
                using (RegistryKey root = OpenHive(op.Hive))
                using (RegistryKey k = root.OpenSubKey(op.Target, true))
                {
                    if (k == null) return false;
                    k.DeleteValue(op.Target2, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                AddMessage(result, log, "删除注册表值失败: " + ex.Message);
                result.ItemsFailed++;
                return false;
            }
        }

        // ------------------------------------------------------------------
        // Task/service helpers
        // ------------------------------------------------------------------
        private static bool TryExportTask(string name, string path, out string xml)
        {
            xml = null;
            if (string.IsNullOrEmpty(name)) return false;
            if (string.IsNullOrEmpty(path)) path = "\\";
            string script =
                "$t = Get-ScheduledTask -TaskName " + PsQuote(name) + " -TaskPath " + PsQuote(path) + " -ErrorAction Stop; " +
                "$t | Export-ScheduledTask";
            ProcResult r = PsUtil.RunPS(script, 60000);
            if (r.ExitCode != 0 || string.IsNullOrWhiteSpace(r.StdOut)) return false;
            xml = r.StdOut;
            return true;
        }

        private static void RestoreTask(string name, string path, string xmlFile)
        {
            string script =
                "$xml = Get-Content -LiteralPath " + PsQuote(xmlFile) + " -Raw -Encoding Unicode; " +
                "Register-ScheduledTask -TaskName " + PsQuote(name) + " -TaskPath " + PsQuote(path ?? "\\") +
                " -Xml $xml -Force | Out-Null";
            ProcResult r = PsUtil.RunPS(script, 60000);
            if (r.ExitCode == 0) return;
            string firstError = r.StdErr;
            string xml = "";
            try { xml = File.ReadAllText(xmlFile, UnicodeLeBom); }
            catch (Exception ex) { throw new InvalidOperationException("无法读取计划任务 XML: " + ex.Message); }
            string normalized = NormalizeTaskPrincipalXml(xml);
            if (string.Equals(normalized, xml, StringComparison.Ordinal))
                throw new InvalidOperationException("Register-ScheduledTask exit=" + r.ExitCode + " " + firstError);
            string temp = Path.Combine(Path.GetTempPath(), "cmp-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(temp, normalized, UnicodeLeBom);
                string script2 =
                    "$xml = Get-Content -LiteralPath " + PsQuote(temp) + " -Raw -Encoding Unicode; " +
                    "Register-ScheduledTask -TaskName " + PsQuote(name) + " -TaskPath " + PsQuote(path ?? "\\") +
                    " -Xml $xml -Force | Out-Null";
                ProcResult r2 = PsUtil.RunPS(script2, 60000);
                if (r2.ExitCode != 0)
                    throw new InvalidOperationException("Register-ScheduledTask (normalized principal) exit=" + r2.ExitCode + " " + r2.StdErr);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }

        private static string NormalizeTaskPrincipalXml(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return xml;
            string currentUser = Environment.UserName;
            string machine = Environment.MachineName;
            SecurityIdentifier currentSid = null;
            try { currentSid = WindowsIdentity.GetCurrent().User; } catch { }
            return Regex.Replace(xml, "<UserId>([^<]+)</UserId>", delegate(Match m)
            {
                string value = m.Groups[1].Value.Trim();
                if (value.Length == 0) return m.Value;
                if (value.StartsWith("S-1-", StringComparison.OrdinalIgnoreCase) || value.IndexOf('\\') >= 0)
                    return m.Value;
                SecurityIdentifier sid = null;
                if ((string.Equals(value, currentUser, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(value, machine, StringComparison.OrdinalIgnoreCase)) && currentSid != null)
                {
                    sid = currentSid;
                }
                if (sid == null)
                {
                    try { sid = (SecurityIdentifier)new NTAccount(machine, value).Translate(typeof(SecurityIdentifier)); }
                    catch { }
                }
                if (sid == null)
                {
                    try { sid = (SecurityIdentifier)new NTAccount(value).Translate(typeof(SecurityIdentifier)); }
                    catch { }
                }
                if (sid == null) return m.Value;
                return "<UserId>" + sid.Value + "</UserId>";
            });
        }

        private static bool ServiceExists(string name)
        {
            try
            {
                using (RegistryKey root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", false))
                {
                    return root != null && root.OpenSubKey(name, false) != null;
                }
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------
        // Registry helpers
        // ------------------------------------------------------------------
        private static RegistryKey OpenHive(string hive)
        {
            if (string.Equals(hive, "HKLM", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(hive, "HKEY_LOCAL_MACHINE", StringComparison.OrdinalIgnoreCase))
                return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            if (string.Equals(hive, "HKCU", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(hive, "HKEY_CURRENT_USER", StringComparison.OrdinalIgnoreCase))
                return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
            throw new ArgumentException("Unsupported registry hive: " + hive);
        }

        private static bool EncodeRegistryValue(RegistryValueKind kind, object data, out string shortKind, out string dataB64)
        {
            shortKind = "";
            dataB64 = "";
            if (data == null) return false;
            byte[] bytes;
            if (kind == RegistryValueKind.String) { shortKind = "sz"; bytes = Encoding.UTF8.GetBytes(Convert.ToString(data)); }
            else if (kind == RegistryValueKind.ExpandString) { shortKind = "exp"; bytes = Encoding.UTF8.GetBytes(Convert.ToString(data)); }
            else if (kind == RegistryValueKind.DWord) { shortKind = "dword"; bytes = BitConverter.GetBytes(Convert.ToInt32(data)); }
            else if (kind == RegistryValueKind.QWord) { shortKind = "qword"; bytes = BitConverter.GetBytes(Convert.ToInt64(data)); }
            else if (kind == RegistryValueKind.Binary) { shortKind = "bin"; bytes = (byte[])data; }
            else if (kind == RegistryValueKind.MultiString)
            {
                shortKind = "multi";
                string[] vals = data as string[];
                bytes = Encoding.UTF8.GetBytes(vals == null ? "" : string.Join("\0", vals));
            }
            else return false;
            dataB64 = Convert.ToBase64String(bytes);
            return true;
        }

        private static bool RestoreRegistryValue(string hive, string subKey, string name, string kind, string dataB64, out string message)
        {
            message = "";
            try
            {
                byte[] bytes = Convert.FromBase64String(dataB64);
                using (RegistryKey root = OpenHive(hive))
                using (RegistryKey k = root.CreateSubKey(subKey))
                {
                    if (k == null) { message = "无法打开注册表键"; return false; }
                    if (kind == "sz") k.SetValue(name, Encoding.UTF8.GetString(bytes), RegistryValueKind.String);
                    else if (kind == "exp") k.SetValue(name, Encoding.UTF8.GetString(bytes), RegistryValueKind.ExpandString);
                    else if (kind == "dword") k.SetValue(name, BitConverter.ToInt32(bytes, 0), RegistryValueKind.DWord);
                    else if (kind == "qword") k.SetValue(name, BitConverter.ToInt64(bytes, 0), RegistryValueKind.QWord);
                    else if (kind == "bin") k.SetValue(name, bytes, RegistryValueKind.Binary);
                    else if (kind == "multi")
                    {
                        string s = Encoding.UTF8.GetString(bytes);
                        k.SetValue(name, s.Length == 0 ? new string[0] : s.Split(new string[] { "\0" }, StringSplitOptions.None), RegistryValueKind.MultiString);
                    }
                    else { message = "不支持的注册表类型"; return false; }
                }
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------
        // Misc helpers
        // ------------------------------------------------------------------
        private static string ResolvePath(string scope, string target, string esp)
        {
            if (string.IsNullOrEmpty(target)) return null;
            if (scope == "E")
            {
                if (string.IsNullOrEmpty(esp)) return null;
                if (target.StartsWith("\\", StringComparison.Ordinal) || target.IndexOf("..", StringComparison.Ordinal) >= 0) return null;
                return AppPaths.EspFile(esp, "\\" + target);
            }
            return target;
        }

        private static byte[] SafeRead(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try { return File.ReadAllBytes(path); } catch { return null; }
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static bool LooksLikeUnlockEfi(byte[] data)
        {
            return ContainsAscii(data, "CMPUNLOCKER: BEGIN control=") &&
                   ContainsAscii(data, "CMPUNLOCKER: TRANSACTION ");
        }

        private static bool ContainsAscii(byte[] haystack, string needle)
        {
            if (haystack == null || string.IsNullOrEmpty(needle)) return false;
            byte[] n = Encoding.ASCII.GetBytes(needle);
            if (n.Length > haystack.Length) return false;
            for (int i = 0; i <= haystack.Length - n.Length; i++)
            {
                int j = 0;
                while (j < n.Length && haystack[i + j] == n[j]) j++;
                if (j == n.Length) return true;
            }
            return false;
        }

        private static bool IsSafeDirectory(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            try { full = Path.GetFullPath(path).TrimEnd('\\'); } catch { return false; }
            if (full.Length <= 3) return false;
            string[] protectedPaths = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                AppPaths.InstallDir,
                AppPaths.BackupDir
            };
            foreach (string p in protectedPaths)
            {
                if (string.IsNullOrEmpty(p)) continue;
                string pf = p.TrimEnd('\\');
                if (string.Equals(full, pf, StringComparison.OrdinalIgnoreCase)) return false;
                if (pf.StartsWith(full + "\\", StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        private static void CopyTree(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(source.Length).TrimStart('\\');
                string target = Path.Combine(dest, rel);
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(file, target, true);
            }
            foreach (string dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                string rel = dir.Substring(source.Length).TrimStart('\\');
                Directory.CreateDirectory(Path.Combine(dest, rel));
            }
        }

        private static void RestoreFile(string source, string target)
        {
            string dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.Copy(source, target, true);
        }

        private static string CreateBackupDirectory()
        {
            try
            {
                Directory.CreateDirectory(ConflictBackupRoot);
                string baseName = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string dir = Path.Combine(ConflictBackupRoot, baseName);
                int suffix = 1;
                while (Directory.Exists(dir))
                {
                    dir = Path.Combine(ConflictBackupRoot, baseName + "-" + suffix.ToString());
                    suffix++;
                }
                Directory.CreateDirectory(dir);
                return dir;
            }
            catch { return null; }
        }

        private static ConflictBackupInfo ReadBackupInfo(string dir)
        {
            try
            {
                ConflictBackupInfo info = new ConflictBackupInfo();
                info.Directory = dir;
                foreach (string line in File.ReadAllLines(Path.Combine(dir, "manifest.txt"), Utf8NoBom))
                {
                    string[] f = line.Split('\t');
                    if (f.Length >= 3 && f[0] == "meta" && U(f[1]) == "created") info.Created = U(f[2]);
                    if (f.Length >= 3 && f[0] == "meta" && U(f[1]) == "component") info.Components.Add(U(f[2]));
                }
                return info;
            }
            catch { return null; }
        }

        private static void AddMessage(ConflictCleanupResult result, Action<string> log, string message)
        {
            result.Messages.Add(message);
            Log(log, message);
        }

        private static void Log(Action<string> log, string message)
        {
            if (log != null) log(message);
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.AppendAllText(AppPaths.InstallLog,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] [CONFLICT] " + message + "\r\n", Utf8NoBom);
            }
            catch { }
        }

        private static string B64(string text)
        {
            if (text == null) text = "";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
        }

        private static string U(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return "";
            return Encoding.UTF8.GetString(Convert.FromBase64String(base64));
        }

        private static string PsQuote(string s)
        {
            return "'" + (s ?? "").Replace("'", "''") + "'";
        }
    }
}
