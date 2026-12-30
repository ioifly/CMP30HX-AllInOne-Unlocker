using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    internal static class ConflictScanner
    {
        private const string DisplayClassRoot = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        private static readonly Regex Rx40 = new Regex(@"40HX|CMP40", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxP104 = new Regex(@"P104|P102|P106|P2UNLOCK|PSeries(Unlock|Native)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxDeviceId = new Regex(@"VEN_10DE&DEV_([0-9A-Fa-f]{4})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private sealed class TaskInfo
        {
            public string Name;
            public string Path;
            public string Actions;
            public string Description;
            public string State;
            public string FullName { get { return (Path ?? "\\") + Name; } }
        }

        private sealed class Ctx
        {
            public readonly ConflictScanReport Report = new ConflictScanReport();
            public readonly Dictionary<string, ConflictComponent> Components =
                new Dictionary<string, ConflictComponent>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, HashSet<string>> ProgramDirs =
                new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            public readonly HashSet<string> EspSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public string EspRoot = "";
            public bool Has40HxActive;
            public bool Has40HxGpu;
            public bool HasP104Gpu;
            public readonly List<string> DisplayNames = new List<string>();

            public ConflictComponent GetComponent(string id, string family, string title)
            {
                ConflictComponent c;
                if (!Components.TryGetValue(id, out c))
                {
                    c = new ConflictComponent();
                    c.Id = id;
                    c.Family = family;
                    c.Title = title;
                    Components[id] = c;
                }
                return c;
            }

            public HashSet<string> GetProgramDirSet(string componentId)
            {
                HashSet<string> set;
                if (!ProgramDirs.TryGetValue(componentId, out set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    ProgramDirs[componentId] = set;
                }
                return set;
            }
        }

        public static ConflictScanReport Scan()
        {
            Ctx ctx = new Ctx();
            ctx.Report.ScannedAt = DateTime.Now;
            ctx.Report.ProjectInstalled = File.Exists(AppPaths.ConfigFile);

            try { ScanHardware(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测显卡信息失败: " + ex.Message); }

            try { UefiBoot.EnablePrivilege(); }
            catch (Exception ex) { ctx.Report.Warnings.Add("无法启用固件变量权限: " + ex.Message); }

            try { ScanBootEntries(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测 UEFI 启动项失败: " + ex.Message); }

            try { ScanEsp(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测 ESP 文件失败: " + ex.Message); }

            try { ScanTasks(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测计划任务失败: " + ex.Message); }

            try { ScanServices(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测 Windows 服务失败: " + ex.Message); }

            try { ScanRunKeys(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测启动项注册表失败: " + ex.Message); }

            try { ScanKnownLocations(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测已知程序/数据目录失败: " + ex.Message); }

            try { ScanProgramDirectories(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("扫描程序目录失败: " + ex.Message); }

            try { ScanProcesses(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测运行中的解锁软件失败: " + ex.Message); }

            try { AddShared40HxLogs(ctx); }
            catch (Exception ex) { ctx.Report.Warnings.Add("检测共享日志目录失败: " + ex.Message); }

            FinalizeComponents(ctx);
            ctx.Report.HardwareSummary = BuildHardwareSummary(ctx);
            return ctx.Report;
        }

        // ------------------------------------------------------------------
        // Hardware and current project context
        // ------------------------------------------------------------------
        private static void ScanHardware(Ctx ctx)
        {
            using (RegistryKey root = Registry.LocalMachine.OpenSubKey(DisplayClassRoot, false))
            {
                if (root == null) return;
                foreach (string name in root.GetSubKeyNames())
                {
                    if (!Regex.IsMatch(name, @"^\d{4}$")) continue;
                    using (RegistryKey k = root.OpenSubKey(name, false))
                    {
                        if (k == null) continue;
                        string mid = Convert.ToString(k.GetValue("MatchingDeviceId", ""));
                        string desc = Convert.ToString(k.GetValue("DriverDesc", ""));
                        Match m = RxDeviceId.Match(mid ?? "");
                        if (!m.Success) continue;
                        string dev = m.Groups[1].Value.ToUpperInvariant();
                        if (!string.IsNullOrEmpty(desc) && !ctx.DisplayNames.Contains(desc)) ctx.DisplayNames.Add(desc);
                        if (dev == "2189") { /* the current 30HX target */ }
                        else if (dev == "1F0B" || dev == "1F06" || dev == "1F07") ctx.Has40HxGpu = true;
                        else if (dev == "1B87" || dev == "1BC7" || dev == "1B07" || dev == "1C07" || dev == "1C09") ctx.HasP104Gpu = true;
                    }
                }
            }
        }

        private static string BuildHardwareSummary(Ctx ctx)
        {
            StringBuilder sb = new StringBuilder();
            if (ctx.DisplayNames.Count > 0)
                sb.Append("本机显示设备: ").Append(string.Join(" / ", ctx.DisplayNames.ToArray()));
            else
                sb.Append("未读取到 NVIDIA 显示设备信息");
            sb.Append("。");
            if (ctx.Has40HxGpu || ctx.HasP104Gpu)
            {
                sb.Append(" 已检测到: ");
                if (ctx.Has40HxGpu) sb.Append("CMP 40HX 系列");
                if (ctx.Has40HxGpu && ctx.HasP104Gpu) sb.Append("、");
                if (ctx.HasP104Gpu) sb.Append("P104/P102/P106 系列");
                sb.Append("。");
            }
            else
            {
                sb.Append("未检测到 CMP 40HX 或 P104/P102/P106 系列显卡。");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // UEFI boot entries
        // ------------------------------------------------------------------
        private static void ScanBootEntries(Ctx ctx)
        {
            foreach (BootEntry e in UefiBoot.ReadEntries())
            {
                string desc = e.Description ?? "";
                if (string.IsNullOrEmpty(desc)) continue;
                if (desc.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    desc.IndexOf("30HX", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!Rx40.IsMatch(desc) && !RxP104.IsMatch(desc)) continue;

                string componentId;
                bool p104 = RxP104.IsMatch(desc);
                if (p104)
                {
                    componentId = ClassifyP104Text(desc, desc);
                }
                else
                {
                    componentId = "40hx";
                }
                ConflictComponent c = GetP104Component(ctx, componentId);
                ConflictCleanupOp op = new ConflictCleanupOp();
                op.Kind = ConflictOpKind.Boot;
                op.Target = e.Slot.ToString(CultureInfo.InvariantCulture);
                op.Note = desc;
                AddArtifact(c, "UEFI 启动项", desc, "Boot" + e.Slot.ToString("X4"), true,
                    false,
                    p104 ? "占用 UEFI 启动项，与本项目启动链竞争" : "40HX 解锁启动项；与本项目同处启动阶段",
                    op);
            }
        }

        // ------------------------------------------------------------------
        // ESP files
        // ------------------------------------------------------------------
        private static void ScanEsp(Ctx ctx)
        {
            string esp = PsUtil.MountEsp();
            if (string.IsNullOrEmpty(esp))
            {
                ctx.Report.Warnings.Add("无法挂载 EFI 系统分区（ESP）；未检查 ESP 上的 40HX/P104 文件。");
                return;
            }
            ctx.EspRoot = esp;

            string[] known40 = new string[]
            {
                "\\EFI\\40HX\\40HXUNLK.EFI",
                "\\EFI\\40HX\\REBAR.CFG",
                "\\EFI\\40HX\\GEN3.CFG",
                "\\EFI\\40HX\\DEVID.CFG",
                "\\EFI\\40HX\\DISPLAY.CFG",
                "\\40hx_log.txt"
            };
            foreach (string rel in known40)
            {
                string full = AppPaths.EspFile(esp, rel);
                if (!File.Exists(full)) continue;
                ConflictComponent c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                bool isEfi = rel.EndsWith("40HXUNLK.EFI", StringComparison.OrdinalIgnoreCase);
                if (isEfi) ctx.Has40HxActive = true;
                AddEspFileArtifact(ctx, c, rel, "40HX EFI" + (isEfi ? "" : " / 策略 / 日志文件"),
                    isEfi ? "与本项目共享 \\EFI\\40HX 目录；可被启动/日志逻辑误读" : "与本项目共享 \\EFI\\40HX 资源路径",
                    true, false, null);
            }

            // The 40HX installer replaces the generic fallback \EFI\Boot\bootx64.efi
            // and stores the original as bootx64.efi.40hx.bak.
            string fallbackRel = "EFI\\Boot\\bootx64.efi";
            string bakRel = "EFI\\Boot\\bootx64.efi.40hx.bak";
            string installedRel = "EFI\\40HX\\40HXUNLK.EFI";
            string fallbackAbs = AppPaths.EspFile(esp, "\\" + fallbackRel);
            string bakAbs = AppPaths.EspFile(esp, "\\" + bakRel);
            string installedAbs = AppPaths.EspFile(esp, "\\" + installedRel);
            bool hasBak = File.Exists(bakAbs);
            bool currentIs40 = false;
            if (File.Exists(fallbackAbs) && File.Exists(installedAbs))
            {
                try { currentIs40 = BytesEqual(File.ReadAllBytes(fallbackAbs), File.ReadAllBytes(installedAbs)); }
                catch { }
            }
            if (hasBak || currentIs40)
            {
                ConflictComponent c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                ConflictCleanupOp op = new ConflictCleanupOp();
                op.Kind = ConflictOpKind.BootFallback;
                op.Scope = "E";
                op.Target = fallbackRel;
                op.Target2 = bakRel;
                op.Target3 = installedRel;
                op.Note = hasBak ? "40HX 的 bootx64.efi 备用/回退链" : "40HX 覆盖了默认启动回退文件";
                AddArtifact(c, "ESP 回退文件",
                    hasBak ? "bootx64.efi.40hx.bak / bootx64.efi" : "bootx64.efi（40HX EFI）",
                    "\\" + fallbackRel, false, true,
                    "共享 Windows UEFI 默认回退路径；40HX 工具的回退链", op);
                ctx.EspSeen.Add(fallbackRel);
                ctx.EspSeen.Add(bakRel);
                if (currentIs40) ctx.Has40HxActive = true;
            }

            // Generic ESP scan for P104/P2UNLOCK/other 40HX files. Known 40HX
            // paths and the shared log directory are handled explicitly above /
            // below so our own display-EFI logs are not misidentified.
            try
            {
                foreach (string file in Directory.GetFiles(AppPaths.EspFile(esp, "\\EFI"), "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(AppPaths.EspFile(esp, "\\").Length).TrimStart('\\');
                    if (rel.StartsWith("EFI\\Microsoft\\", StringComparison.OrdinalIgnoreCase)) continue;
                    if (rel.StartsWith("EFI\\40HX\\LOGS\\", StringComparison.OrdinalIgnoreCase)) continue;
                    if (rel.StartsWith("EFI\\CMP30HX\\", StringComparison.OrdinalIgnoreCase) ||
                        rel.StartsWith("EFI\\30HX\\", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!Rx40.IsMatch(rel) && !RxP104.IsMatch(rel)) continue;
                    if (ctx.EspSeen.Contains(rel)) continue;
                    string cid = ClassifyP104Text(rel, rel);
                    ConflictComponent c;
                    bool p104 = RxP104.IsMatch(rel);
                    if (p104) c = GetP104Component(ctx, cid);
                    else
                    {
                        c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                        if (rel.EndsWith(".EFI", StringComparison.OrdinalIgnoreCase)) ctx.Has40HxActive = true;
                    }
                    AddEspFileArtifact(ctx, c, rel, "ESP 文件", p104 ? "P104 系列解锁工具文件" : "40HX 相关 ESP 文件",
                        true, false, null);
                }
                foreach (string file in Directory.GetFiles(esp + "\\", "*", SearchOption.TopDirectoryOnly))
                {
                    string rel = Path.GetFileName(file);
                    if (!Rx40.IsMatch(rel) && !RxP104.IsMatch(rel)) continue;
                    if (ctx.EspSeen.Contains(rel)) continue;
                    ConflictComponent c;
                    bool p104 = RxP104.IsMatch(rel);
                    if (p104) c = GetP104Component(ctx, ClassifyP104Text(rel, rel));
                    else
                    {
                        c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                        if (rel.EndsWith(".EFI", StringComparison.OrdinalIgnoreCase)) ctx.Has40HxActive = true;
                    }
                    AddEspFileArtifact(ctx, c, rel, "ESP 根文件", p104 ? "P104 系列解锁工具文件" : "40HX 相关 ESP 文件",
                        true, false, null);
                }
            }
            catch (Exception ex)
            {
                ctx.Report.Warnings.Add("扫描 ESP 文件夹时出错: " + ex.Message);
            }
        }

        private static void AddEspFileArtifact(Ctx ctx, ConflictComponent c, string relative, string kind,
            string note, bool direct, bool potential, string conflictNote)
        {
            string rel = relative.TrimStart('\\');
            if (ctx.EspSeen.Contains(rel)) return;
            ctx.EspSeen.Add(rel);
            ConflictCleanupOp op = new ConflictCleanupOp();
            op.Kind = ConflictOpKind.File;
            op.Scope = "E";
            op.Target = rel;
            AddArtifact(c, kind, relative, "\\" + rel, direct, potential,
                string.IsNullOrEmpty(conflictNote) ? note : conflictNote, op);
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ------------------------------------------------------------------
        // Scheduled tasks
        // ------------------------------------------------------------------
        private static void ScanTasks(Ctx ctx)
        {
            string script =
                "try { " +
                "Get-ScheduledTask -ErrorAction SilentlyContinue | ForEach-Object { " +
                "  $t = $_; " +
                "  $acts = @(); " +
                "  foreach($a in @($t.Actions)){ $e=[string]$a.Execute; $g=[string]$a.Arguments; $acts += (($e + ' ' + $g).Trim()) }; " +
                "  $as = ($acts -join ' ;; '); " +
                "  $n=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$t.TaskName)); " +
                "  $p=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$t.TaskPath)); " +
                "  $a=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($as)); " +
                "  $d=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$t.Description)); " +
                "  $s=[string]$t.State; " +
                "  Write-Output ($n + '|' + $p + '|' + $a + '|' + $d + '|' + $s) " +
                "} } catch { }";
            ProcResult r = PsUtil.RunPS(script, 90000);
            if (r.ExitCode != 0 && string.IsNullOrWhiteSpace(r.StdOut))
            {
                ctx.Report.Warnings.Add("读取计划任务失败 (exit=" + r.ExitCode + ")。");
                return;
            }
            foreach (string raw in r.StdOut.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = raw.Split('|');
                if (f.Length < 5) continue;
                TaskInfo t = new TaskInfo();
                try
                {
                    t.Name = Encoding.UTF8.GetString(Convert.FromBase64String(f[0]));
                    t.Path = Encoding.UTF8.GetString(Convert.FromBase64String(f[1]));
                    t.Actions = Encoding.UTF8.GetString(Convert.FromBase64String(f[2]));
                    t.Description = Encoding.UTF8.GetString(Convert.FromBase64String(f[3]));
                    t.State = f[4];
                }
                catch { continue; }
                if (IsCurrentProjectTask(t.Name)) continue;
                string text = (t.Name ?? "") + " " + (t.Actions ?? "") + " " + (t.Description ?? "");
                bool p104 = RxP104.IsMatch(text);
                bool h40 = Rx40.IsMatch(text);
                if (!p104 && !h40) continue;
                string componentId;
                if (p104) componentId = ClassifyP104Text(t.Name, t.Actions);
                else
                {
                    componentId = "40hx";
                }
                ConflictComponent c = GetP104Component(ctx, componentId);
                ConflictCleanupOp op = new ConflictCleanupOp();
                op.Kind = ConflictOpKind.Task;
                op.Target = t.Name;
                op.Target2 = t.Path;
                op.Note = t.Actions;
                AddArtifact(c, "计划任务", t.Name, t.FullName + " " + t.State, false, true,
                    p104 ? "P104 解锁软件的开机/登录任务" : "40HX 解锁软件的开机/登录任务（启动期共存）", op);
                TryAddProgramDirFromText(ctx, componentId, t.Actions);
                TryAddProgramDirFromText(ctx, componentId, t.Description);
            }
        }

        private static bool IsCurrentProjectTask(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.Equals(AppPaths.ChainBootTask, StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(AppPaths.Gen3Task, StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(AppPaths.DisplayBootTask, StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(AppPaths.OldPcieTask, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------
        // Windows services (including legacy 40HX drivers)
        // ------------------------------------------------------------------
        private static void ScanServices(Ctx ctx)
        {
            using (RegistryKey root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", false))
            {
                if (root == null) return;
                foreach (string name in root.GetSubKeyNames())
                {
                    string image = "";
                    string display = "";
                    int start = -1;
                    int type = -1;
                    try
                    {
                        using (RegistryKey k = root.OpenSubKey(name, false))
                        {
                            if (k == null) continue;
                            image = Convert.ToString(k.GetValue("ImagePath", ""));
                            display = Convert.ToString(k.GetValue("DisplayName", ""));
                            object sv = k.GetValue("Start");
                            object tv = k.GetValue("Type");
                            if (sv != null) start = Convert.ToInt32(sv);
                            if (tv != null) type = Convert.ToInt32(tv);
                        }
                    }
                    catch { continue; }
                    string text = name + " " + image + " " + display;
                    bool p104 = RxP104.IsMatch(text);
                    bool h40 = Rx40.IsMatch(text);
                    if (!p104 && !h40) continue;
                    string componentId;
                    if (p104) componentId = ClassifyP104Text(name, image);
                    else
                    {
                        componentId = "40hx";
                    }
                    ConflictComponent c = GetP104Component(ctx, componentId);
                    ConflictCleanupOp op = new ConflictCleanupOp();
                    op.Kind = ConflictOpKind.Service;
                    op.Target = name;
                    op.Note = image;
                    string state = start == 4 ? "disabled" : "start=" + start;
                    AddArtifact(c, "Windows 服务/驱动", name, image + " [" + state + "]", false, true,
                        p104 ? "P104 解锁软件的常驻服务/驱动" : "40HX 旧版/当前驱动服务", op);
                    TryAddProgramDirFromText(ctx, componentId, image);
                }
            }

            string sysDrivers = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Windows\\System32\\drivers");
            string[] legacyDrivers = new string[] { "40hx_bridge.sys", "40hx_early.sys", "40hx_early-d.sys" };
            foreach (string file in legacyDrivers)
            {
                string p = Path.Combine(sysDrivers, file);
                if (!File.Exists(p)) continue;
                ConflictComponent c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                ConflictCleanupOp op = new ConflictCleanupOp();
                op.Kind = ConflictOpKind.File;
                op.Scope = "H";
                op.Target = p;
                AddArtifact(c, "驱动文件", file, p, false, true, "40HX 旧版驱动服务文件", op);
            }
        }

        // ------------------------------------------------------------------
        // Run keys
        // ------------------------------------------------------------------
        private static void ScanRunKeys(Ctx ctx)
        {
            string[] subkeys = new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                @"Software\Microsoft\Windows\CurrentVersion\RunOnce"
            };
            RegistryHive[] hives = new RegistryHive[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine };
            foreach (RegistryHive hive in hives)
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64))
                {
                    foreach (string sub in subkeys)
                    {
                        using (RegistryKey k = baseKey.OpenSubKey(sub, false))
                        {
                            if (k == null) continue;
                            foreach (string valueName in k.GetValueNames())
                            {
                                string data = "";
                                try { data = Convert.ToString(k.GetValue(valueName, "")); } catch { }
                                string text = valueName + " " + data;
                                bool p104 = RxP104.IsMatch(text);
                                bool h40 = Rx40.IsMatch(text);
                                if (!p104 && !h40) continue;
                                string componentId;
                                if (p104) componentId = ClassifyP104Text(valueName, data);
                                else
                                {
                                    componentId = "40hx";
                                }
                                ConflictComponent c = GetP104Component(ctx, componentId);
                                ConflictCleanupOp op = new ConflictCleanupOp();
                                op.Kind = ConflictOpKind.RegValue;
                                op.Hive = hive == RegistryHive.CurrentUser ? "HKCU" : "HKLM";
                                op.Target = sub;
                                op.Target2 = valueName;
                                AddArtifact(c, "启动注册表项", valueName, data, false, true,
                                    "解锁软件登录启动项", op);
                            }
                        }
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // Known directories and policy keys
        // ------------------------------------------------------------------
        private static void ScanKnownLocations(Ctx ctx)
        {
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            AddDirectoryIfPresent(ctx, "40hx", "ProgramData", Path.Combine(pd, "40HXUnlock"), "40HXUnlock 诊断/驱动备份目录", false);
            AddDirectoryIfPresent(ctx, "p104unlock", "ProgramData", Path.Combine(pd, "PSeriesUnlockNative"), "P104Unlock 寄存器原值备份目录", false);
            if (Directory.Exists(Path.Combine(pd, "PSeriesUnlockNative")))
            {
                ConflictComponent pu = ctx.GetComponent("p104unlock", "P104", "P104Unlock (P102/P104/P106)");
                pu.Warnings.Add("PSeriesUnlockNative 中的 *.state 是寄存器原值备份；P104Unlock 文档建议保留这些文件用于异常后的 PCIe 恢复。清除该组件会先备份整个目录，然后删除。");
                try
                {
                    string[] states = Directory.GetFiles(Path.Combine(pd, "PSeriesUnlockNative"), "*.state");
                    if (states.Length > 0)
                    {
                        Array.Sort(states, StringComparer.OrdinalIgnoreCase);
                        List<string> names = new List<string>();
                        for (int i = 0; i < states.Length && i < 12; i++) names.Add(Path.GetFileName(states[i]));
                        if (states.Length > 12) names.Add("…");
                        pu.Warnings.Add("已发现的状态备份: " + string.Join(", ", names.ToArray()));
                    }
                }
                catch { }
            }
            AddDirectoryIfPresent(ctx, "p104gen2x4", "ProgramData", Path.Combine(pd, "P104Gen2x4"), "P104Gen2x4 状态/快照目录", false);
            AddDirectoryIfPresent(ctx, "p2unlock", "ProgramData", Path.Combine(pd, "P2UNLOCK"), "P2UNLOCK 驱动/状态目录", false);
            AddDirectoryIfPresent(ctx, "p104gen2x4", "Program Files", Path.Combine(pf, "P104Gen2x4"), "P104Gen2x4 安装目录", false);
            AddDirectoryIfPresent(ctx, "p2unlock", "Program Files", Path.Combine(pf, "P2UNLOCK"), "P2UNLOCK 安装目录", false);

            using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\40HXUnlock", false))
            {
                if (k != null)
                {
                    ConflictComponent c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
                    ConflictCleanupOp op = new ConflictCleanupOp();
                    op.Kind = ConflictOpKind.RegKey;
                    op.Target = @"HKLM\SOFTWARE\40HXUnlock";
                    AddArtifact(c, "策略注册表键", "HKLM\\SOFTWARE\\40HXUnlock", @"HKLM\SOFTWARE\40HXUnlock", false, true,
                        "40HX 解锁工具策略配置", op);
                }
            }
        }

        private static void AddDirectoryIfPresent(Ctx ctx, string componentId, string kind, string path,
            string description, bool potential)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;
            string normalized = Path.GetFullPath(path);
            if (IsUnsafeDirectory(normalized)) return;
            ConflictComponent c = GetP104Component(ctx, componentId);
            HashSet<string> set = ctx.GetProgramDirSet(componentId);
            if (!set.Add(normalized)) return;
            ConflictCleanupOp op = new ConflictCleanupOp();
            op.Kind = ConflictOpKind.Dir;
            op.Scope = "H";
            op.Target = normalized;
            string label = Path.GetFileName(normalized);
            try
            {
                int count = Directory.GetFiles(normalized, "*", SearchOption.AllDirectories).Length;
                if (count > 0) label += " (" + count.ToString() + " 个文件)";
            }
            catch { }
            AddArtifact(c, kind, label, normalized, false, potential, description, op);
        }

        // ------------------------------------------------------------------
        // Program directories found via markers or task/service actions
        // ------------------------------------------------------------------
        private static void ScanProgramDirectories(Ctx ctx)
        {
            List<string> roots = new List<string>();
            AddExisting(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            AddExisting(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            AddExisting(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
            string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            AddExisting(roots, Path.Combine(user, "Desktop"));
            AddExisting(roots, Path.Combine(user, "Downloads"));
            AddExisting(roots, Path.Combine(user, "Documents"));
            AddExisting(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));
            AddExisting(roots, Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments));
            string drive = Path.GetPathRoot(Environment.SystemDirectory);
            AddExisting(roots, drive);

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string root in roots)
            {
                bool isDriveRoot = string.Equals(root.TrimEnd('\\') + "\\", drive, StringComparison.OrdinalIgnoreCase);
                ScanProgramDirTree(ctx, root, isDriveRoot, isDriveRoot ? 2 : 2, seen);
            }
        }

        private static void AddExisting(List<string> list, string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) list.Add(path);
        }

        private static void ScanProgramDirTree(Ctx ctx, string dir, bool isDriveRoot, int depth, HashSet<string> seen)
        {
            if (depth < 0) return;
            string full;
            try { full = Path.GetFullPath(dir); } catch { return; }
            if (seen.Contains(full)) return;
            seen.Add(full);
            CheckProgramDirMarkers(ctx, full);
            if (depth == 0) return;
            string[] subs;
            try { subs = Directory.GetDirectories(full); } catch { return; }
            foreach (string sub in subs)
            {
                try
                {
                    FileAttributes attrs = File.GetAttributes(sub);
                    if ((attrs & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch { continue; }
                string name = Path.GetFileName(sub);
                if (isDriveRoot && IsDriveRootSkipName(name)) continue;
                if (IsAlwaysSkipDirectory(name)) continue;
                ScanProgramDirTree(ctx, sub, false, depth - 1, seen);
            }
        }

        private static bool IsDriveRootSkipName(string name)
        {
            string[] skip = new string[]
            {
                "Windows", "Program Files", "Program Files (x86)", "ProgramData", "Users",
                "Recovery", "$Recycle.Bin", "System Volume Information", "PerfLogs",
                "Config.Msi", "Documents and Settings"
            };
            foreach (string s in skip) if (string.Equals(s, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static bool IsAlwaysSkipDirectory(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals("node_modules", StringComparison.OrdinalIgnoreCase) ||
                   name.Equals(".git", StringComparison.OrdinalIgnoreCase);
        }

        private static void CheckProgramDirMarkers(Ctx ctx, string dir)
        {
            try
            {
                if (File.Exists(Path.Combine(dir, "40HXInstaller.exe")) ||
                    File.Exists(Path.Combine(dir, "40HXUninstaller.exe")) ||
                    File.Exists(Path.Combine(dir, "40HXCheck.exe")))
                {
                    AddProgramDirectory(ctx, "40hx", dir, "40HX 安装器/检查器");
                }
                if (File.Exists(Path.Combine(dir, "unlock-x16.ps1")) &&
                    File.Exists(Path.Combine(dir, "launch-hidden.vbs")) &&
                    File.Exists(Path.Combine(dir, "engine\\PSeriesUnlock.exe")))
                {
                    AddProgramDirectory(ctx, "p104unlock", dir, "P104Unlock 工具/引擎");
                }
                if (File.Exists(Path.Combine(dir, "P104Gen2x4.exe")))
                    AddProgramDirectory(ctx, "p104gen2x4", dir, "P104Gen2x4 程序");
                if (File.Exists(Path.Combine(dir, "P2UNLOCK.exe")))
                    AddProgramDirectory(ctx, "p2unlock", dir, "P2UNLOCK 程序");
            }
            catch { }
        }

        private static void AddProgramDirectory(Ctx ctx, string componentId, string dir, string why)
        {
            string full;
            try { full = Path.GetFullPath(dir); } catch { return; }
            if (IsUnsafeDirectory(full)) return;
            HashSet<string> set = ctx.GetProgramDirSet(componentId);
            if (!set.Add(full)) return;
            ConflictComponent c = GetP104Component(ctx, componentId);
            ConflictCleanupOp op = new ConflictCleanupOp();
            op.Kind = ConflictOpKind.Dir;
            op.Scope = "H";
            op.Target = full;
            AddArtifact(c, "程序目录", Path.GetFileName(full.TrimEnd('\\')), full, false, false,
                why + "；清除时会备份后删除该目录", op);
        }

        private static void TryAddProgramDirFromText(Ctx ctx, string componentId, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (string candidate in ExtractCandidatePaths(text))
            {
                string dir = candidate;
                try
                {
                    if (File.Exists(dir)) dir = Path.GetDirectoryName(dir);
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                    dir = Path.GetFullPath(dir);
                }
                catch { continue; }
                if (IsUnsafeDirectory(dir)) continue;
                bool matches = false;
                if (componentId == "40hx")
                {
                    matches = File.Exists(Path.Combine(dir, "40HXInstaller.exe")) ||
                              File.Exists(Path.Combine(dir, "40HXUninstaller.exe")) ||
                              File.Exists(Path.Combine(dir, "40HXCheck.exe"));
                }
                else if (componentId == "p104unlock")
                {
                    matches = File.Exists(Path.Combine(dir, "unlock-x16.ps1")) &&
                              File.Exists(Path.Combine(dir, "launch-hidden.vbs")) &&
                              File.Exists(Path.Combine(dir, "engine\\PSeriesUnlock.exe"));
                }
                else if (componentId == "p104gen2x4")
                {
                    matches = File.Exists(Path.Combine(dir, "P104Gen2x4.exe"));
                }
                else if (componentId == "p2unlock")
                {
                    matches = File.Exists(Path.Combine(dir, "P2UNLOCK.exe"));
                }
                if (matches) AddProgramDirectory(ctx, componentId, dir, "从任务/服务动作发现");
            }
        }

        private static IEnumerable<string> ExtractCandidatePaths(string text)
        {
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in Regex.Matches(text, "\"([^\"]+)\""))
                paths.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(text, @"[A-Za-z]:\\(?:[^""*?<>|\r\n]+?\.(?:exe|vbs|ps1|cmd|bat|sys))", RegexOptions.IgnoreCase))
                paths.Add(m.Value);
            foreach (Match m in Regex.Matches(text, @"\\SystemRoot\\[^\s""]+", RegexOptions.IgnoreCase))
            {
                string p = m.Value.Replace(@"\SystemRoot", Environment.GetEnvironmentVariable("SystemRoot") ?? "C:\\Windows");
                paths.Add(p);
            }
            return paths;
        }

        // ------------------------------------------------------------------
        // Running processes (informational)
        // ------------------------------------------------------------------
        private static void ScanProcesses(Ctx ctx)
        {
            string[] names = new string[] { "40HXInstaller", "40HXUninstaller", "40HXCheck", "P104Gen2x4", "P2UNLOCK", "PSeriesUnlock" };
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    string n = p.ProcessName;
                    if (!Array.Exists(names, delegate(string x) { return string.Equals(x, n, StringComparison.OrdinalIgnoreCase); })) continue;
                    string componentId = "40hx";
                    if (n.StartsWith("P104", StringComparison.OrdinalIgnoreCase)) componentId = "p104gen2x4";
                    else if (n.StartsWith("P2UNLOCK", StringComparison.OrdinalIgnoreCase)) componentId = "p2unlock";
                    else if (n.StartsWith("PSeries", StringComparison.OrdinalIgnoreCase)) componentId = "p104unlock";
                    ConflictComponent c = GetP104Component(ctx, componentId);
                    AddArtifact(c, "运行中的进程", n, "PID " + p.Id, false, true,
                        "检测到该解锁软件正在运行；清除其文件前应先关闭该程序", null);
                }
                catch { }
            }
        }

        // ------------------------------------------------------------------
        // Shared 40HX log directory
        // ------------------------------------------------------------------
        private static void AddShared40HxLogs(Ctx ctx)
        {
            if (!ctx.Has40HxActive || string.IsNullOrEmpty(ctx.EspRoot)) return;
            string logsDir = AppPaths.EspFile(ctx.EspRoot, "\\EFI\\40HX\\LOGS");
            if (!Directory.Exists(logsDir)) return;
            string[] logs;
            try { logs = Directory.GetFiles(logsDir, "L*.LOG"); } catch { return; }
            if (logs.Length == 0) return;
            ConflictComponent c = ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
            ConflictArtifact a = new ConflictArtifact();
            a.KindLabel = "共享 ESP 日志";
            a.Description = "\\EFI\\40HX\\LOGS\\L*.LOG (" + logs.Length + " 个)";
            a.Location = "\\EFI\\40HX\\LOGS";
            a.DirectConflict = true;
            a.ConflictNote = "本项目显示 EFI 和启动守卫也读写该目录；40HX EFI 日志可能被误读为 30HX 交接日志";
            foreach (string log in logs)
            {
                ConflictCleanupOp op = new ConflictCleanupOp();
                op.Kind = ConflictOpKind.File;
                op.Scope = "E";
                op.Target = "EFI\\40HX\\LOGS\\" + Path.GetFileName(log);
                a.Ops.Add(op);
            }
            c.Artifacts.Add(a);
            c.Warnings.Add("清除 40HX 会同时移除共享的 \\EFI\\40HX\\LOGS\\L*.LOG（已先备份）；本项目显示 EFI 会在下次启动时重新生成自己的日志。");
        }

        // ------------------------------------------------------------------
        // Finalization
        // ------------------------------------------------------------------
        private static void FinalizeComponents(Ctx ctx)
        {
            List<ConflictComponent> list = new List<ConflictComponent>();
            foreach (ConflictComponent c in ctx.Components.Values)
            {
                if (c.Artifacts.Count == 0) continue;
                if (c.HasDirectConflict) { c.ConflictLevel = "direct"; c.ConflictText = "直接冲突"; }
                else if (c.HasPotentialConflict) { c.ConflictLevel = "potential"; c.ConflictText = "潜在冲突"; }
                else { c.ConflictLevel = "none"; c.ConflictText = "无直接冲突"; }
                c.CleanSupported = c.HasOperations;
                c.SelectedByDefault = c.CleanSupported && c.ConflictLevel == "direct";
                c.PresenceText = c.ConflictLevel == "none" ? "仅发现文件残留" : "检测到组件";
                c.ConflictReason = BuildConflictReason(ctx, c);
                if (c.Family == "CMP 40HX")
                {
                    c.Warnings.Add("本工具不会自动清除 40HX 显卡的显示/电源注册表 profile；如需彻底恢复，请使用 40HXInstaller.exe -display-disable / -gen3-disable 等原工具选项。");
                }
                list.Add(c);
            }
            list.Sort(delegate(ConflictComponent a, ConflictComponent b)
            {
                return ComponentOrder(a.Id).CompareTo(ComponentOrder(b.Id));
            });
            foreach (ConflictComponent c in list) ctx.Report.Components.Add(c);
        }

        private static int ComponentOrder(string id)
        {
            switch (id)
            {
                case "40hx": return 0;
                case "p104unlock": return 1;
                case "p104gen2x4": return 2;
                case "p2unlock": return 3;
                case "40hxother": return 4;
                case "p104other": return 5;
                default: return 9;
            }
        }

        private static string BuildConflictReason(Ctx ctx, ConflictComponent c)
        {
            StringBuilder sb = new StringBuilder();
            if (c.Id == "40hx")
            {
                if (c.ConflictLevel == "direct")
                    sb.Append("与本项目共享 \\EFI\\40HX 目录、显示日志读取路径和/或启动/回退资源，存在直接覆盖或日志误读风险。");
                else if (c.ConflictLevel == "potential")
                    sb.Append("检测到 40HX 的启动服务/任务/回退组件；未发现共享 EFI/配置/日志文件。");
                else
                    sb.Append("仅发现 40HX 程序文件或配置残留，未发现与本项目共享的启动项、ESP 文件或服务。");
                if (ctx.Has40HxGpu) sb.Append(" 本机存在 40HX 系列显卡，组件可能仍在被使用。");
                else sb.Append(" 本机未检测到 40HX 系列显卡，相关组件更可能是旧残留。");
            }
            else if (c.Id == "p104unlock" || c.Id == "p104gen2x4" || c.Id == "p2unlock" || c.Id == "p104other")
            {
                if (c.ConflictLevel == "direct")
                    sb.Append("检测到与当前 UEFI 启动链/ESP 重叠的 P104 解锁项。");
                else if (c.ConflictLevel == "potential")
                    sb.Append("未发现与本项目共享的文件；检测到 P104 启动任务/服务/驱动，会与本项目一样修改 GPU/PCIe 启动状态，存在运行期共存风险。");
                else
                    sb.Append("仅发现 P104 程序文件或状态数据，未发现与本项目共享的启动项、服务或 ESP 文件。");
                if (ctx.HasP104Gpu) sb.Append(" 本机存在 P104/P102/P106 系列显卡，组件可能仍在被使用。");
                else sb.Append(" 本机未检测到 P104/P102/P106 系列显卡，相关组件更可能是旧残留。");
            }
            else
            {
                sb.Append("检测到其他解锁相关残留。");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private static ConflictComponent GetP104Component(Ctx ctx, string id)
        {
            if (string.Equals(id, "40hx", StringComparison.OrdinalIgnoreCase))
                return ctx.GetComponent("40hx", "CMP 40HX", "CMP 40HX Unlock (cmpunlocker / PZH1gdmu)");
            if (string.Equals(id, "p104unlock", StringComparison.OrdinalIgnoreCase))
                return ctx.GetComponent("p104unlock", "P104", "P104Unlock (P102/P104/P106)");
            if (string.Equals(id, "p104gen2x4", StringComparison.OrdinalIgnoreCase))
                return ctx.GetComponent("p104gen2x4", "P104", "P104Gen2x4 / P104-2.0x16");
            if (string.Equals(id, "p2unlock", StringComparison.OrdinalIgnoreCase))
                return ctx.GetComponent("p2unlock", "P104", "P2UNLOCK");
            if (string.Equals(id, "40hxother", StringComparison.OrdinalIgnoreCase))
                return ctx.GetComponent("40hxother", "CMP 40HX", "其他 40HX 解锁残留");
            return ctx.GetComponent("p104other", "P104", "其他 P104 解锁残留");
        }

        private static string ClassifyP104Text(string primary, string secondary)
        {
            string text = (primary ?? "") + " " + (secondary ?? "");
            if (text.IndexOf("P104Unlock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("PSeriesUnlock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("PSeriesNative", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("unlock-x16.ps1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("launch-hidden.vbs", StringComparison.OrdinalIgnoreCase) >= 0)
                return "p104unlock";
            if (text.IndexOf("P104Gen2x4", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("P104 PCIe Gen2x4", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("P104-2.0x16", StringComparison.OrdinalIgnoreCase) >= 0)
                return "p104gen2x4";
            if (text.IndexOf("P2UNLOCK", StringComparison.OrdinalIgnoreCase) >= 0)
                return "p2unlock";
            return "p104other";
        }

        private static void AddArtifact(ConflictComponent c, string kind, string description, string location,
            bool direct, bool potential, string conflictNote, ConflictCleanupOp op)
        {
            ConflictArtifact a = new ConflictArtifact();
            a.KindLabel = kind;
            a.Description = description ?? "";
            a.Location = location ?? "";
            a.DirectConflict = direct;
            a.PotentialConflict = potential;
            a.ConflictNote = conflictNote ?? "";
            if (op != null) a.Ops.Add(op);
            c.Artifacts.Add(a);
        }

        private static bool IsUnsafeDirectory(string path)
        {
            if (string.IsNullOrEmpty(path)) return true;
            string full;
            try { full = Path.GetFullPath(path).TrimEnd('\\'); } catch { return true; }
            if (full.Length <= 3) return true;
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
                AppPaths.InstallDir
            };
            foreach (string p in protectedPaths)
            {
                if (string.IsNullOrEmpty(p)) continue;
                string pf = p.TrimEnd('\\');
                if (string.Equals(full, pf, StringComparison.OrdinalIgnoreCase)) return true;
            }
            if (AppPaths.InstallDir.StartsWith(full + "\\", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
