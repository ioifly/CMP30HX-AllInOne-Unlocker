using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    internal sealed class InstallOptions
    {
        public bool Gen3 = true;
        public bool ReBar = true;
        public bool Sm = true;
        public bool Media = true;
        public bool Display = true;
        // Empty = read the currently running VBIOS through NVAPI.
        // Non-empty = use a VBIOS image exported by GPU-Z (or another tool).
        public string VbiosFilePath = "";
    }

    internal static class Installer
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        private static void Emit(Action<string> log, string message)
        {
            if (log != null) log(message);
        }

        private static void AppendLog(Action<string> log, string message)
        {
            if (log != null) log(message);
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.AppendAllText(AppPaths.InstallLog,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + "\r\n", Utf8NoBom);
            }
            catch { }
        }

        private static void WriteText(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, text, Utf8NoBom);
        }

        private static void CopyFile(string source, string dest, Action<string> log)
        {
            if (!File.Exists(source)) throw new FileNotFoundException("Asset missing: " + source);
            string dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.Copy(source, dest, true);
            Emit(log, "复制: " + dest + " (" + new FileInfo(dest).Length + " B)");
        }

        private static void CopyTree(string source, string dest)
        {
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(source.Length).TrimStart('\\');
                string target = Path.Combine(dest, rel);
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(file, target, true);
            }
        }

        public static void Install(InstallOptions opt, Action<string> log)
        {
            if (!IsAdministrator())
                throw new InvalidOperationException("需要管理员权限。请右键以管理员身份运行。");
            if (!Environment.Is64BitOperatingSystem)
                throw new InvalidOperationException("本工具仅支持 64 位 Windows。");
            if (opt == null) opt = new InstallOptions();

            Directory.CreateDirectory(AppPaths.InstallDir);
            AppendLog(log, "========== CMP 30HX 全功能一键解锁 开始 ==========");
            AppendLog(log, "版本 " + AppPaths.AppVersion + " / " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            AppendLog(log, "选项: Gen3=" + (opt.Gen3 ? "开" : "关") +
                           ", ReBAR=" + (opt.ReBar ? "开" : "关") +
                           ", 24SM/TPC=" + (opt.Sm ? "开" : "关") +
                           ", NVDEC/NVENC=" + (opt.Media ? "开" : "关") +
                           ", 显示输出=" + (opt.Display ? "开" : "关"));
            if (!opt.Display)
                AppendLog(log, "显示输出解锁已关闭：不运行显示 EFI 的显示阶段，不写入 VBIOS 覆盖与显示专用 RM 配置（保留 CPU-RM 和 Gen3 设置）；请确保有核显或第二显卡可用。");

            SystemStatus st = GpuTools.Detect();
            if (!st.GpuFound || string.IsNullOrEmpty(st.ClassKey))
                throw new InvalidOperationException("未检测到 NVIDIA CMP 30HX（10DE:2189）显示设备。请先安装可用的 CMP 30HX 驱动。");
            if (st.SecureBoot)
                throw new InvalidOperationException("Secure Boot 处于开启状态。旧版解锁 EFI 未签名，必须先关闭 Secure Boot。");
            AppendLog(log, "设备: " + st.DriverDesc + " | 驱动 " + st.DriverVersion + " | VBIOS " + st.VbiosVersion + " | SecureBoot=0");
            AppendLog(log, "当前状态: DisplayActive=" + st.DisplayActive + " BAR1=" + st.Bar1MiB + "MiB " + st.Gen3Status);

            if (opt.Sm)
            {
                SmCheckResult smCheck = SmCheck.Detect(st.EspRoot);
                string smSummary = (smCheck.Summary ?? "").Replace("\r\n", " ; ").Replace("\n", " ; ").Replace("\r", " ; ");
                AppendLog(log, "开核前核心屏蔽检测: " + smSummary);
                AppendLog(log, "开核风险警告: " + SafetyWarnings.SmDamageWarning + "（图形界面部署前会要求确认；静默安装请自行确认风险）");
            }
            if (opt.Display)
            {
                AppendLog(log, "显示输出解锁前接口警告: " + SafetyWarnings.DisplayCleaningWarning + "（图形界面部署前会要求确认；静默安装请自行确认接口清洁）");
            }

            // Extract all embedded assets to a staging directory before changing anything.
            Directory.CreateDirectory(AppPaths.StagingDir);
            ExtractAssets(AppPaths.StagingDir);
            string oldEfi = Path.Combine(AppPaths.StagingDir, "old", "CMP30HX.EFI");
            string displayEfi = Path.Combine(AppPaths.StagingDir, "display", "BOOTX64.EFI");
            if (!File.Exists(oldEfi)) throw new FileNotFoundException("Embedded old CMP30HX EFI missing");
            if (!File.Exists(displayEfi)) throw new FileNotFoundException("Embedded display EFI missing");
            AppendLog(log, "内嵌资源: old EFI=" + new FileInfo(oldEfi).Length + " B, display EFI=" + new FileInfo(displayEfi).Length + " B");

            // Use the running VBIOS through NVAPI by default, or the .rom file
            // exported by the built-in GPU-Z when opt.VbiosFilePath is set.
            // Both paths rebuild the display override and replace the FWSEC
            // inside the display EFI using the same VbiosTools validation.
            VbiosSourceImage vbiosSource = VbiosSource.Load(opt);
            byte[] rawImage = vbiosSource.RawImage;
            AppendLog(log, "VBIOS 来源: " + vbiosSource.Description);

            string normalizeDetail;
            byte[] baseOptionRom = VbiosTools.NormalizeOptionRom(rawImage, out normalizeDetail);
            AppendLog(log, "VBIOS 镜像: " + normalizeDetail);

            FwsecInfo fwsec = VbiosTools.ExtractFwsec(baseOptionRom);
            AppendLog(log, "FWSEC 提取: " + fwsec.Details);
            if (!fwsec.ExpectedMetadata)
                throw new InvalidOperationException("提取到的 FWSEC 元数据与当前显示 EFI 不兼容；已中止，未写入系统。");

            VbiosBuildInfo build = VbiosTools.BuildDisplayOverride(baseOptionRom);
            AppendLog(log, "显示覆盖重建: " + build.Details);
            if (build.AlreadyPatched)
                AppendLog(log, "提示：所选 VBIOS 镜像已包含当前显示覆盖；将按幂等方式重建。");

            byte[] displayEfiOriginal = File.ReadAllBytes(displayEfi);
            string efiPatchDetail;
            byte[] displayEfiPatched = VbiosTools.PatchDisplayEfiFwsec(displayEfiOriginal, fwsec.Prod, out efiPatchDetail);
            AppendLog(log, efiPatchDetail);
            File.WriteAllBytes(displayEfi, displayEfiPatched);
            string overrideRom = Path.Combine(AppPaths.StagingDir, "display", "display-override-auto.rom");
            File.WriteAllBytes(overrideRom, build.Output);
            AppendLog(log, "动态显示覆盖: " + overrideRom + " (" + build.Output.Length + " B, sha256=" + build.OutputSha256 + ")");

            string espRoot = PsUtil.MountEsp();
            if (espRoot == null) throw new InvalidOperationException("无法挂载 EFI 系统分区（ESP）。");
            AppendLog(log, "ESP: " + espRoot);
            try
            {
                DriveInfo di = new DriveInfo(espRoot.Substring(0, 1));
                if (di.AvailableFreeSpace < 64L * 1024 * 1024)
                    throw new InvalidOperationException("ESP 可用空间不足 64 MB（当前 " + (di.AvailableFreeSpace / 1048576) + " MB）。");
            }
            catch (ArgumentException) { }

            UefiBoot.EnablePrivilege();
            string backup = BackupConfiguration(st, espRoot, log);
            AppendLog(log, "备份目录: " + backup);
            int oldSlot = -1;
            bool created = false;
            try
            {
                UefiBoot.EnsureOldEntry(out oldSlot, out created);
                AppendLog(log, "旧版解锁 EFI 启动项: Boot" + oldSlot.ToString("X4") + (created ? "（新建）" : "（复用已有）"));
                if (UefiBoot.FindWindowsSlot() < 0)
                    throw new InvalidOperationException("未找到 Windows Boot Manager 固件启动项，无法设置安全回退。");

                SaveVbiosBuildArtifacts(backup, vbiosSource, baseOptionRom, build, fwsec,
                    displayEfiOriginal, displayEfiPatched, log);

                string self = Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
                if (!string.Equals(self, Path.GetFullPath(AppPaths.InstalledExe), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(self, AppPaths.InstalledExe, true);
                    AppendLog(log, "已安装程序到: " + AppPaths.InstalledExe);
                }
                else
                {
                    AppendLog(log, "程序已在安装目录中运行: " + self);
                }
                CopyFile(Path.Combine(AppPaths.StagingDir, "tools", "Gen3Set.exe"), AppPaths.Gen3Exe, log);
                CopyFile(Path.Combine(AppPaths.StagingDir, "tools", "GPU-Z.exe"), AppPaths.GpuZExe, log);
                string licenses = Path.Combine(AppPaths.StagingDir, "licenses");
                if (Directory.Exists(licenses))
                {
                    Directory.CreateDirectory(Path.Combine(AppPaths.InstallDir, "licenses"));
                    foreach (string f in Directory.GetFiles(licenses)) File.Copy(f, Path.Combine(AppPaths.InstallDir, "licenses", Path.GetFileName(f)), true);
                }

                DeployEsp(espRoot, opt, oldEfi, displayEfi, log);
                ApplyRegistry(st.ClassKey, overrideRom, opt, log);
                PsUtil.InstallTasks(AppPaths.InstalledExe, AppPaths.Gen3Exe, opt.Gen3, log);
                WriteConfig(opt, oldSlot, created, build.OptionRomSha256, build.OutputSha256, backup);

                UefiBoot.SetBootNext(oldSlot);
                AppendLog(log, "已挂载一次性 BootNext=Boot" + oldSlot.ToString("X4") + "；重启后生效。");
                try
                {
                    if (File.Exists(AppPaths.RollbackNoticeFile)) File.Delete(AppPaths.RollbackNoticeFile);
                }
                catch { }
                AppendLog(log, "启动守卫: 首次重启若未完成 Windows 握手，会自动恢复显示注册表快照、移除解锁启动项并切回 Windows（详见 boot-task.log）。");
#if CMP30HX_TEST
                if (Environment.GetEnvironmentVariable("CMP30HX_TEST_FAIL_AFTER_BOOTNEXT") == "1")
                    throw new InvalidOperationException("CMP30HX_TEST injected failure after BootNext (test build only)");
#endif
                AppendLog(log, "========== 部署完成 ==========");
            }
            catch (Exception ex)
            {
                AppendLog(log, "部署失败，正在按安装前快照自动回滚: " + ex.Message);
                bool rollbackComplete = false;
                try
                {
                    RollbackFailedInstall(backup, espRoot, oldSlot, created, log);
                    rollbackComplete = true;
                }
                catch (Exception rollbackEx)
                {
                    AppendLog(log, "自动回滚异常: " + rollbackEx);
                }
                try
                {
                    if (Directory.Exists(AppPaths.StagingDir)) Directory.Delete(AppPaths.StagingDir, true);
                }
                catch { }
                throw new InvalidOperationException(
                    "部署失败，已" + (rollbackComplete ? "按安装前快照回滚" : "尝试回滚但出现异常，请检查日志并执行“卸载 / 清理”") +
                    "。原始原因：" + ex.Message, ex);
            }
            try
            {
                if (Directory.Exists(AppPaths.StagingDir))
                {
                    Directory.Delete(AppPaths.StagingDir, true);
                    AppendLog(log, "已清理临时资源目录（启动与运行不依赖它）。");
                }
            }
            catch (Exception ex) { AppendLog(log, "临时资源清理失败（不影响使用）: " + ex.Message); }
        }

        internal static void ExtractAssets(string stagingDir)
        {
            try
            {
                if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true);
            }
            catch { }
            Directory.CreateDirectory(stagingDir);
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(AppPaths.AssetResource))
            {
                if (stream == null) throw new FileNotFoundException("Embedded resource " + AppPaths.AssetResource + " not found");
                using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    string fullRoot = Path.GetFullPath(stagingDir).TrimEnd('\\') + "\\";
                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
                        string target = Path.GetFullPath(Path.Combine(stagingDir, entry.FullName.Replace('/', '\\')));
                        if (!target.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Unsafe asset path: " + entry.FullName);
                        string dir = Path.GetDirectoryName(target);
                        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                        using (Stream input = entry.Open())
                        using (FileStream output = new FileStream(target, FileMode.Create, FileAccess.Write))
                        {
                            input.CopyTo(output);
                        }
                    }
                }
            }
        }

        private static string BackupConfiguration(SystemStatus st, string espRoot, Action<string> log)
        {
            string backup = Path.Combine(AppPaths.BackupDir, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(backup);
            try
            {
                string regFile = Path.Combine(backup, "gpu-class.reg");
                string regExe = Path.Combine(Environment.SystemDirectory, "reg.exe");
                ProcResult r = PsUtil.Run(regExe, "export \"HKLM\\" + st.ClassKey + "\" \"" + regFile + "\" /y", 30000);
                AppendLog(log, "注册表备份: " + regFile + " exit=" + r.ExitCode);
            }
            catch (Exception ex) { AppendLog(log, "注册表备份失败: " + ex.Message); }

            try
            {
                byte[] bo = UefiBoot.ReadVar("BootOrder");
                if (bo != null) File.WriteAllBytes(Path.Combine(backup, "BootOrder.bin"), bo);
                byte[] bn = UefiBoot.ReadVar("BootNext");
                if (bn != null) File.WriteAllBytes(Path.Combine(backup, "BootNext.bin"), bn);
            }
            catch (Exception ex) { AppendLog(log, "BootNext/BootOrder 备份失败: " + ex.Message); }

            string espBackup = Path.Combine(backup, "esp");
            foreach (string rel in AppPaths.ManagedEspFiles)
            {
                try
                {
                    string src = AppPaths.EspFile(espRoot, rel);
                    if (!File.Exists(src)) continue;
                    string dst = Path.Combine(espBackup, rel.TrimStart('\\'));
                    string dir = Path.GetDirectoryName(dst);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.Copy(src, dst, true);
                }
                catch (Exception ex) { AppendLog(log, "ESP 备份失败 " + rel + ": " + ex.Message); }
            }

            string taskBackup = Path.Combine(backup, "tasks");
            Directory.CreateDirectory(taskBackup);
            foreach (string name in new string[] { AppPaths.ChainBootTask, AppPaths.DisplayBootTask, AppPaths.Gen3Task, AppPaths.OldPcieTask })
            {
                try
                {
                    ProcResult r = PsUtil.ExportTask(name);
                    if (r.ExitCode == 0 && !string.IsNullOrWhiteSpace(r.StdOut))
                        File.WriteAllText(Path.Combine(taskBackup, name + ".xml"), r.StdOut, Utf8NoBom);
                }
                catch { }
            }
            try
            {
                File.WriteAllText(Path.Combine(backup, "info.txt"),
                    "CMP30HX All-in-One " + AppPaths.AppVersion + "\r\n" +
                    "time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                    "gpu=" + st.DriverDesc + "\r\ndriver=" + st.DriverVersion + "\r\nvbios=" + st.VbiosVersion + "\r\n" +
                    "classkey=" + st.ClassKey + "\r\nesp=" + espRoot + "\r\n", Utf8NoBom);
            }
            catch { }
            try
            {
                if (File.Exists(AppPaths.ConfigFile))
                    File.Copy(AppPaths.ConfigFile, Path.Combine(backup, "config.ini"), true);
            }
            catch (Exception ex) { AppendLog(log, "旧 config.ini 备份提示: " + ex.Message); }
            try
            {
                if (File.Exists(AppPaths.InstalledExe))
                {
                    string toolDir = Path.Combine(backup, "tool");
                    Directory.CreateDirectory(toolDir);
                    File.Copy(AppPaths.InstalledExe, Path.Combine(toolDir, "CMP30HX-Unlocker.exe"), true);
                }
            }
            catch (Exception ex) { AppendLog(log, "旧安装程序备份提示: " + ex.Message); }
            return backup;
        }

        private static void DeployEsp(string espRoot, InstallOptions opt, string oldEfi, string displayEfi, Action<string> log)
        {
            CopyFile(oldEfi, AppPaths.EspFile(espRoot, AppPaths.OldEntryPath), log);
            foreach (string f in AppPaths.OldPayloadFiles)
            {
                CopyFile(Path.Combine(AppPaths.StagingDir, "old", f), AppPaths.EspFile(espRoot, "\\" + f), log);
            }
            CopyFile(displayEfi, AppPaths.EspFile(espRoot, AppPaths.DisplayEfiPath), log);

            string tx = "# CMP 30HX All-in-One\r\n" +
                        "output = quiet\r\n" +
                        "no_log = false\r\n" +
                        "no_console = true\r\n" +
                        "i_know_what_i_am_doing = 0\r\n" +
                        "reconnect = off\r\n";
            WriteText(AppPaths.EspFile(espRoot, "\\tx.ini"), tx);
            WriteText(AppPaths.EspFile(espRoot, "\\chain-target.txt"), AppPaths.DisplayEfiPath + "\r\n");

            WriteMarker(espRoot, "tu116-gen3.txt", "CMP30HX_TU116_GEN3_V1=1", opt.Gen3);
            WriteMarker(espRoot, "tu116-rebar.txt", "CMP30HX_TU116_REBAR_8G=1", opt.ReBar);
            WriteMarker(espRoot, "tu116-tpc-unlock.txt", "CMP30HX_TU116_TPC_DYNAMIC_24SM=1", opt.Sm);
            WriteMarker(espRoot, "tu116-media.txt", "CMP30HX_TU116_MEDIA_UNLOCK=1", opt.Media);
            WriteText(AppPaths.EspFile(espRoot, AppPaths.DisplayFeaturesPath), DisplayFeaturesText(opt));
            // The display EFI's optional ReBAR.CFG would conflict with the old-EFI ReBAR switch.
            string rebarCfg = AppPaths.EspFile(espRoot, "\\EFI\\40HX\\REBAR.CFG");
            if (File.Exists(rebarCfg)) File.Delete(rebarCfg);
            Directory.CreateDirectory(AppPaths.EspFile(espRoot, "\\EFI\\40HX\\LOGS"));
            AppendLog(log, "ESP 资源部署完成（旧 EFI + 显示 EFI + 功能 marker/开关 + chain-target）。");
        }

        internal static string DisplayFeaturesText(InstallOptions opt)
        {
            if (opt == null) opt = new InstallOptions();
            return "CMP30HX_FEATURES_V1\r\n" +
                   "TPC=" + (opt.Sm ? "1" : "0") + "\r\n" +
                   "MEDIA=" + (opt.Media ? "1" : "0") + "\r\n" +
                   "DISPLAY=" + (opt.Display ? "1" : "0") + "\r\n";
        }

        private static void WriteMarker(string espRoot, string name, string content, bool enabled)
        {
            string path = AppPaths.EspFile(espRoot, "\\" + name);
            if (enabled) WriteText(path, content + "\r\n");
            else if (File.Exists(path)) File.Delete(path);
        }

        private static void ApplyRegistry(string classKey, string overrideRom, InstallOptions opt, Action<string> log)
        {
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey(classKey, true))
            {
                if (k == null) throw new InvalidOperationException("无法打开 GPU 注册表键: " + classKey);
                var dwords = new Dictionary<string, int>();
                dwords["AdapterType"] = 1;
                dwords["EnableMsHybrid"] = 0;
                dwords["EnableGpuFirmware"] = 0;
                dwords["RmDisableGspLoad"] = 1;
                dwords["RmDpuHdcpOffload"] = 0;
                dwords["RmDisableHdcp22"] = 1;
                dwords["RMHdcpOffload"] = 0;
                dwords["RMDisableDispNotifyCfgCmd"] = 1;
                dwords["RMEnableIMP"] = 0;
                dwords["RmDisableDisplayMux"] = 17;
                dwords["RMDisableOptimalPowerForPadlinkPll"] = 1;
                dwords["RMDisableDispClkDisablement"] = 1;
                dwords["RmDispLowPowerFeatures"] = 0;
                dwords["RmDispInitLatencyDispclkOptimization"] = 0;
                dwords["RMI2cValidatedPortMask"] = 0x3ff;
                dwords["RMI2cRevalidateDdcPortWAR"] = 1;
                if (opt.Display)
                {
                    k.SetValue("vbios", File.ReadAllBytes(overrideRom), RegistryValueKind.Binary);
                    foreach (KeyValuePair<string, int> kv in dwords)
                        k.SetValue(kv.Key, kv.Value, RegistryValueKind.DWord);
                    foreach (string name in new string[] { "DevicesConnected", "RmDisableGsp", "RmDisableDisplay", "EdidLock" })
                        k.DeleteValue(name, false);
                }
                else
                {
                    // Turning display output off removes the display VBIOS and
                    // display-only RM profile. Keep CPU-RM/GSP-off and the Gen3
                    // link-speed setting for the remaining unlock features.
                    k.DeleteValue("vbios", false);
                    foreach (string name in AppPaths.DisplayOutputDwords)
                        k.DeleteValue(name, false);
                    k.SetValue("EnableGpuFirmware", 0, RegistryValueKind.DWord);
                    k.SetValue("RmDisableGspLoad", 1, RegistryValueKind.DWord);
                }
                if (opt.Gen3) k.SetValue("RMPcieLinkSpeed", 5, RegistryValueKind.DWord);
                else k.DeleteValue("RMPcieLinkSpeed", false);
                if (opt.Display)
                    AppendLog(log, "显示/RM 注册表 profile 已写入（含 VBIOS 覆盖 " + new FileInfo(overrideRom).Length + " B）。");
                else
                    AppendLog(log, "显示输出关闭：已清除显示 VBIOS 覆盖与显示专用 profile（保留 CPU-RM 与 Gen3 设置）。");
                AppendLog(log, opt.Gen3 ? "PCIe Gen3 注册表策略: RMPcieLinkSpeed=5。" : "PCIe Gen3 关闭：未设置 RMPcieLinkSpeed。");
            }
        }

        private static void WriteConfig(InstallOptions opt, int oldSlot, bool created, string vbiosBaseSha256, string vbiosOverrideSha256, string backup)
        {
            string text = "# CMP30HX All-in-One configuration\r\n" +
                          "version=" + AppPaths.AppVersion + "\r\n" +
                          "installed=1\r\n" +
                          "display=" + (opt.Display ? 1 : 0) + "\r\n" +
                          "gen3=" + (opt.Gen3 ? 1 : 0) + "\r\n" +
                          "rebar=" + (opt.ReBar ? 1 : 0) + "\r\n" +
                          "sm=" + (opt.Sm ? 1 : 0) + "\r\n" +
                          "media=" + (opt.Media ? 1 : 0) + "\r\n" +
                          "old_slot=" + oldSlot.ToString("X4") + "\r\n" +
                          "old_slot_created=" + (created ? 1 : 0) + "\r\n" +
                          "vbios_source=" + (string.IsNullOrEmpty(opt.VbiosFilePath) ? "nvapi" : "gpuz-file") + "\r\n" +
                          (string.IsNullOrEmpty(opt.VbiosFilePath) ? "" : "vbios_source_file=" + opt.VbiosFilePath.Replace("\r", "").Replace("\n", "") + "\r\n") +
                          "vbios_base_sha256=" + vbiosBaseSha256 + "\r\n" +
                          "vbios_override_sha256=" + vbiosOverrideSha256 + "\r\n" +
                          "boot_rollback=0\r\n" +
                          "guard_pending=1\r\n" +
                          "guard_backup=" + (backup ?? "").Replace("\r", "").Replace("\n", "") + "\r\n" +
                          "guard_install_utc_ticks=" + DateTime.UtcNow.Ticks + "\r\n" +
                          "guard_old_slot=" + oldSlot.ToString("X4") + "\r\n" +
                          "guard_old_slot_created=" + (created ? 1 : 0) + "\r\n" +
                          "install_time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n";
            WriteText(AppPaths.ConfigFile, text);
        }

        private static void SaveVbiosBuildArtifacts(string backup, VbiosSourceImage source, byte[] baseOptionRom,
            VbiosBuildInfo build, FwsecInfo fwsec, byte[] displayEfiOriginal, byte[] displayEfiPatched, Action<string> log)
        {
            try
            {
                byte[] rawImage = source.RawImage;
                string rawName = source.Source == "gpuz-file" ? "vbios-gpuz-image.bin" : "vbios-nvapi-image.bin";
                File.WriteAllBytes(Path.Combine(backup, rawName), rawImage);
                File.WriteAllBytes(Path.Combine(backup, "vbios-option-rom.bin"), baseOptionRom);
                File.WriteAllBytes(Path.Combine(backup, "display-override-built.rom"), build.Output);
                File.WriteAllBytes(Path.Combine(backup, "fwsec-prod.bin"), fwsec.Prod);
                File.WriteAllBytes(Path.Combine(backup, "display-efi-original.efi"), displayEfiOriginal);
                File.WriteAllBytes(Path.Combine(backup, "display-efi-patched.efi"), displayEfiPatched);
                string info = "CMP30HX All-in-One " + AppPaths.AppVersion + "\r\n" +
                              "source=" + source.Source + "\r\n" +
                              (string.IsNullOrEmpty(source.FilePath) ? "" : "source file=" + source.FilePath + "\r\n") +
                              "source image: " + rawImage.Length + " B, sha256=" + VbiosTools.Sha256Hex(rawImage) + "\r\n" +
                              "base option ROM: " + baseOptionRom.Length + " B, sha256=" + VbiosTools.Sha256Hex(baseOptionRom) + "\r\n" +
                              build.Details + "\r\n" +
                              fwsec.Details + "\r\n" +
                              "display EFI original sha256=" + VbiosTools.Sha256Hex(displayEfiOriginal) + "\r\n" +
                              "display EFI patched sha256=" + VbiosTools.Sha256Hex(displayEfiPatched) + "\r\n";
                WriteText(Path.Combine(backup, "vbios-build-info.txt"), info);
                AppendLog(log, "VBIOS/FWSEC 重建产物已备份到: " + backup);
            }
            catch (Exception ex)
            {
                AppendLog(log, "VBIOS 重建产物备份失败（不影响部署）: " + ex.Message);
            }
        }

        /// <summary>
        /// Best-effort rollback for a failure after BackupConfiguration was captured.
        /// The full backup directory, install log and VBIOS build artifacts are kept
        /// for diagnosis; this restores the registry, ESP files, tasks, boot variables,
        /// previous config and previous installed exe so boot behavior returns to the
        /// pre-install state.
        /// </summary>
        private static void RollbackFailedInstall(string backup, string espRoot, int oldSlot, bool created, Action<string> log)
        {
            Action<string> rbLog = delegate(string message) { AppendLog(log, message); };
            AppendLog(log, "自动回滚: 配置快照=" + backup);
            try
            {
                bool regOk = RollbackTools.RestoreGpuRegistryFromBackup(backup, rbLog);
                AppendLog(log, "自动回滚: GPU 注册表恢复=" + regOk);
            }
            catch (Exception ex) { AppendLog(log, "自动回滚: GPU 注册表异常: " + ex.Message); }

            try { RollbackTools.RestoreEspFromBackup(espRoot, backup, rbLog); }
            catch (Exception ex) { AppendLog(log, "自动回滚: ESP 恢复异常: " + ex.Message); }

            try { RollbackTools.RestoreTasksFromBackup(backup, rbLog); }
            catch (Exception ex) { AppendLog(log, "自动回滚: 任务恢复异常: " + ex.Message); }

            try
            {
                RollbackTools.RestoreBootVarsFromBackup(backup, rbLog);
                BootGuardInfo info = new BootGuardInfo();
                info.OldSlot = oldSlot;
                info.OldSlotCreated = created;
                RollbackTools.DeleteBootSlotIfCreated(info, rbLog);
            }
            catch (Exception ex) { AppendLog(log, "自动回滚: BootOrder/BootNext 恢复异常: " + ex.Message); }

            try
            {
                string backupConfig = Path.Combine(backup, "config.ini");
                if (File.Exists(backupConfig))
                {
                    File.Copy(backupConfig, AppPaths.ConfigFile, true);
                    AppendLog(log, "自动回滚: 已恢复安装前的 config.ini。");
                }
                else if (File.Exists(AppPaths.ConfigFile))
                {
                    File.Delete(AppPaths.ConfigFile);
                    AppendLog(log, "自动回滚: 安装前没有 config.ini，已删除本次新建的配置。");
                }
            }
            catch (Exception ex) { AppendLog(log, "自动回滚: config.ini 恢复异常: " + ex.Message); }

            try
            {
                string backupTool = Path.Combine(backup, "tool", "CMP30HX-Unlocker.exe");
                if (File.Exists(backupTool))
                {
                    File.Copy(backupTool, AppPaths.InstalledExe, true);
                    AppendLog(log, "自动回滚: 已恢复安装前的已安装程序副本。");
                }
                else if (File.Exists(AppPaths.InstalledExe))
                {
                    try
                    {
                        File.Delete(AppPaths.InstalledExe);
                        AppendLog(log, "自动回滚: 安装前没有已安装副本，已删除本次新建的程序副本。");
                    }
                    catch (Exception ex) { AppendLog(log, "自动回滚: 无法删除新建的程序副本（可能正在运行）: " + ex.Message); }
                }
            }
            catch (Exception ex) { AppendLog(log, "自动回滚: 已安装程序副本恢复异常: " + ex.Message); }

            AppendLog(log, "自动回滚: 已完成（安装目录内日志与备份保留，ESP/注册表/任务/启动变量已尽力恢复）。");
        }

        public static void Uninstall(Action<string> log)
        {
            if (!IsAdministrator()) throw new InvalidOperationException("需要管理员权限。");
            AppendLog(log, "========== 卸载/清理 开始 ==========");
            List<string> failures = new List<string>();
            UefiBoot.EnablePrivilege();
            if (!PsUtil.UninstallTasks(log)) failures.Add("计划任务未能全部移除");
            int bootRemoved = 0;
            try
            {
                bootRemoved = UefiBoot.RemoveProjectBootEntries();
                AppendLog(log, "已移除 CMP30HX 固件启动项 " + bootRemoved + " 个（包括旧显示启动项）并从 BootOrder 删除。");
                int bcdRemoved = 0;
                try { bcdRemoved = UefiBoot.RemoveProjectEntriesWithBcdEdit(); }
                catch (Exception ex)
                {
                    failures.Add("BCD 固件启动项: " + ex.Message);
                    AppendLog(log, "清理 BCD 固件应用条目失败: " + ex.Message);
                }
                if (bcdRemoved > 0)
                    AppendLog(log, "已清理 BCD 固件应用条目 " + bcdRemoved + " 个（bcdedit），避免重启后被固件恢复。");
                if (UefiBoot.ProjectBootEntriesPresent() || UefiBoot.ProjectBcdEntriesPresent())
                {
                    failures.Add("仍有 CMP30HX 固件启动项残留");
                    AppendLog(log, "检查发现仍有 CMP30HX 固件启动项残留。");
                }
            }
            catch (Exception ex)
            {
                failures.Add("UEFI 启动项: " + ex.Message);
                AppendLog(log, "移除固件启动项失败: " + ex.Message);
            }
            try
            {
                UefiBoot.ArmWindowsFallback();
                AppendLog(log, "已设置下次启动回退到 Windows Boot Manager。");
            }
            catch (Exception ex)
            {
                failures.Add("Windows 启动回退: " + ex.Message);
                AppendLog(log, "设置 Windows 回退失败: " + ex.Message);
            }

            string esp = PsUtil.MountEsp();
            if (esp != null)
            {
                foreach (string rel in AppPaths.ManagedEspFiles)
                {
                    // REBAR.CFG is a 40HX tool file, not created by this project.
                    // Leave it for the conflict scanner / 40HX uninstaller.
                    if (rel.Equals("\\EFI\\40HX\\REBAR.CFG", StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        string p = AppPaths.EspFile(esp, rel);
                        if (File.Exists(p)) { File.Delete(p); AppendLog(log, "删除 ESP 文件: " + rel); }
                    }
                    catch (Exception ex)
                    {
                        failures.Add("ESP 文件 " + rel);
                        AppendLog(log, "删除失败 " + rel + ": " + ex.Message);
                    }
                }
                try
                {
                    string loaderLog = AppPaths.EspFile(esp, "\\loader.log");
                    if (File.Exists(loaderLog)) { File.Delete(loaderLog); AppendLog(log, "删除 ESP 文件: \\loader.log"); }
                }
                catch (Exception ex)
                {
                    failures.Add("ESP loader.log");
                    AppendLog(log, "删除 \\loader.log 失败: " + ex.Message);
                }
                try
                {
                    string logsDir = AppPaths.EspFile(esp, "\\EFI\\40HX\\LOGS");
                    if (Directory.Exists(logsDir))
                    {
                        foreach (string logFile in Directory.GetFiles(logsDir, "L*.LOG"))
                        {
                            try
                            {
                                File.Delete(logFile);
                                AppendLog(log, "删除共享显示日志: " + logFile.Substring(esp.TrimEnd('\\').Length));
                            }
                            catch (Exception ex)
                            {
                                failures.Add("ESP 显示日志 " + Path.GetFileName(logFile));
                                AppendLog(log, "删除日志失败 " + logFile + ": " + ex.Message);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    failures.Add("ESP 显示日志目录");
                    AppendLog(log, "清理显示日志失败: " + ex.Message);
                }
                foreach (string dirRel in new string[] { "\\EFI\\CMP30HX", "\\EFI\\30HX" })
                {
                    try
                    {
                        string d = AppPaths.EspFile(esp, dirRel);
                        if (Directory.Exists(d))
                        {
                            Directory.Delete(d, true);
                            AppendLog(log, "删除 ESP 项目目录（含旧备份）: " + dirRel);
                        }
                    }
                    catch (Exception ex)
                    {
                        failures.Add("ESP 目录 " + dirRel);
                        AppendLog(log, "删除 ESP 项目目录失败 " + dirRel + ": " + ex.Message);
                    }
                }
                foreach (string dirRel in new string[] { "\\EFI\\40HX\\LOGS", "\\EFI\\40HX" })
                {
                    try
                    {
                        string d = AppPaths.EspFile(esp, dirRel);
                        if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0)
                        {
                            Directory.Delete(d, false);
                            AppendLog(log, "删除空的 ESP 目录: " + dirRel);
                        }
                    }
                    catch (Exception ex)
                    {
                        failures.Add("ESP 目录 " + dirRel);
                        AppendLog(log, "删除 ESP 目录失败 " + dirRel + ": " + ex.Message);
                    }
                }
            }
            else
            {
                failures.Add("ESP 未挂载");
                AppendLog(log, "ESP 未挂载，无法清理 ESP 文件。");
            }

            SystemStatus st = GpuTools.Detect();
            if (!string.IsNullOrEmpty(st.ClassKey))
            {
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(st.ClassKey, true))
                    {
                        if (k != null)
                        {
                            foreach (string name in AppPaths.DisplayProfileDwords) k.DeleteValue(name, false);
                            k.DeleteValue("vbios", false);
                        }
                    }
                    AppendLog(log, "已移除显示/RM 注册表 profile 与 vbios 覆盖。");
                }
                catch (Exception ex)
                {
                    failures.Add("GPU 注册表 profile");
                    AppendLog(log, "注册表清理失败: " + ex.Message);
                }
            }
            else
            {
                failures.Add("未定位到 30HX 显卡注册表键");
                AppendLog(log, "未定位到 30HX 显卡注册表键，未清理显示 profile。");
            }

            try
            {
                string legacy = Path.Combine(AppPaths.CommonData, "cmp-display");
                if (Directory.Exists(legacy))
                {
                    Directory.Delete(legacy, true);
                    AppendLog(log, "已删除旧版 CMP30HX 显示安装器目录: " + legacy);
                }
            }
            catch (Exception ex)
            {
                failures.Add("旧版 cmp-display 目录");
                AppendLog(log, "删除旧版 cmp-display 目录失败: " + ex.Message);
            }

            if (failures.Count > 0)
            {
                string failed = string.Join("；", failures.ToArray());
                AppendLog(log, "卸载未完成，以下步骤失败: " + failed);
                throw new InvalidOperationException("以下清理步骤失败，未执行自删除：" + failed);
            }

            try
            {
                StartSelfDeleteHelper();
            }
            catch (Exception ex)
            {
                AppendLog(log, "启动自删除辅助进程失败: " + ex.Message);
                throw new InvalidOperationException("启动自删除辅助进程失败：" + ex.Message);
            }
            AppendLog(log, "安装目录将在程序退出后自动删除: " + AppPaths.InstallDir);
            AppendLog(log, "本项目的任务、固件启动项、ESP 文件、注册表 profile、旧版显示目录、日志和备份均已清除。");
            AppendLog(log, "========== 卸载/清理 完成 ==========");
            try { DeleteInstallContentsExceptCurrentExe(); } catch { }
        }

        private static void StartSelfDeleteHelper()
        {
            StartSelfDeleteHelperFor(Process.GetCurrentProcess().Id, AppPaths.InstallDir);
        }

        internal static void StartSelfDeleteHelperFor(int pid, string installDir)
        {
            string dir = installDir.Replace("'", "''");
            string script =
                "Wait-Process -Id " + pid.ToString() + " -ErrorAction SilentlyContinue; " +
                "Start-Sleep -Milliseconds 600; " +
                "for($i=0; $i -lt 120; $i++){ " +
                "  if(-not (Test-Path -LiteralPath '" + dir + "')){ break }; " +
                "  Remove-Item -LiteralPath '" + dir + "' -Recurse -Force -ErrorAction SilentlyContinue; " +
                "  Start-Sleep -Milliseconds 500 " +
                "}";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process p = Process.Start(psi);
            if (p == null) throw new InvalidOperationException("无法启动自删除辅助进程。");
        }

        private static void DeleteInstallContentsExceptCurrentExe()
        {
            string dir = AppPaths.InstallDir;
            if (!Directory.Exists(dir)) return;
            string current = "";
            try { current = Path.GetFullPath(Assembly.GetExecutingAssembly().Location); } catch { }
            foreach (string entry in Directory.GetFileSystemEntries(dir))
            {
                try
                {
                    if (File.Exists(entry))
                    {
                        if (!string.Equals(Path.GetFullPath(entry), current, StringComparison.OrdinalIgnoreCase))
                            File.Delete(entry);
                    }
                    else if (Directory.Exists(entry))
                    {
                        Directory.Delete(entry, true);
                    }
                }
                catch { }
            }
        }
    }
}
