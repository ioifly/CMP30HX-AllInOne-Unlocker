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
            if (!opt.Display)
                throw new InvalidOperationException("当前版本固定启用显示输出解锁（DP/DVI）。请使用旧版 CMP30HXUnlocker 处理仅算力场景。");
            if (!opt.Sm || !opt.Media)
                throw new InvalidOperationException("显示输出解锁会同时启用 24 SM 开核与 NVDEC/NVENC 视频编解码，不能单独关闭。");

            Directory.CreateDirectory(AppPaths.InstallDir);
            AppendLog(log, "========== CMP 30HX 全功能一键解锁 开始 ==========");
            AppendLog(log, "版本 " + AppPaths.AppVersion + " / " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            SystemStatus st = GpuTools.Detect();
            if (!st.GpuFound || string.IsNullOrEmpty(st.ClassKey))
                throw new InvalidOperationException("未检测到 NVIDIA CMP 30HX（10DE:2189）显示设备。请先安装可用的 CMP 30HX 驱动。");
            if (st.SecureBoot)
                throw new InvalidOperationException("Secure Boot 处于开启状态。旧版解锁 EFI 未签名，必须先关闭 Secure Boot。");
            AppendLog(log, "设备: " + st.DriverDesc + " | 驱动 " + st.DriverVersion + " | VBIOS " + st.VbiosVersion + " | SecureBoot=0");
            AppendLog(log, "当前状态: DisplayActive=" + st.DisplayActive + " BAR1=" + st.Bar1MiB + "MiB " + st.Gen3Status);

            // Extract all embedded assets to a staging directory before changing anything.
            Directory.CreateDirectory(AppPaths.StagingDir);
            ExtractAssets(AppPaths.StagingDir);
            string oldEfi = Path.Combine(AppPaths.StagingDir, "old", "CMP30HX.EFI");
            string displayEfi = Path.Combine(AppPaths.StagingDir, "display", "BOOTX64.EFI");
            if (!File.Exists(oldEfi)) throw new FileNotFoundException("Embedded old CMP30HX EFI missing");
            if (!File.Exists(displayEfi)) throw new FileNotFoundException("Embedded display EFI missing");
            AppendLog(log, "内嵌资源: old EFI=" + new FileInfo(oldEfi).Length + " B, display EFI=" + new FileInfo(displayEfi).Length + " B");

            // Extract the VBIOS the driver is running now, rebuild the display
            // override from that image, and replace the FWSEC inside the display
            // EFI with the FWSEC extracted from the same VBIOS.
            NvVbiosImage nv = NvApiVbios.Read();
            if (!nv.Success)
                throw new InvalidOperationException("无法从当前显卡提取 VBIOS（需要驱动提供 NvAPI_GPU_GetVbiosImage）：" + nv.Error);
            if (nv.Truncated)
                throw new InvalidOperationException("NVAPI 返回的 VBIOS 镜像可能被截断，已中止部署。");
            string rawHash = VbiosTools.Sha256Hex(nv.Image);
            AppendLog(log, "VBIOS 提取: NVAPI running image=" + nv.Image.Length + " B, sha256=" + rawHash +
                            ", device=10DE:2189, bus=" + nv.BusId);

            string normalizeDetail;
            byte[] baseOptionRom = VbiosTools.NormalizeOptionRom(nv.Image, out normalizeDetail);
            AppendLog(log, "VBIOS 镜像: " + normalizeDetail);

            FwsecInfo fwsec = VbiosTools.ExtractFwsec(baseOptionRom);
            AppendLog(log, "FWSEC 提取: " + fwsec.Details);
            if (!fwsec.ExpectedMetadata)
                throw new InvalidOperationException("提取到的 FWSEC 元数据与当前显示 EFI 不兼容；已中止，未写入系统。");

            VbiosBuildInfo build = VbiosTools.BuildDisplayOverride(baseOptionRom);
            AppendLog(log, "显示覆盖重建: " + build.Details);
            if (build.AlreadyPatched)
                AppendLog(log, "提示：NVAPI 提取到的镜像已包含当前显示覆盖；将按幂等方式重建。");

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
            int oldSlot;
            bool created;
            UefiBoot.EnsureOldEntry(out oldSlot, out created);
            AppendLog(log, "旧版解锁 EFI 启动项: Boot" + oldSlot.ToString("X4") + (created ? "（新建）" : "（复用已有）"));
            if (UefiBoot.FindWindowsSlot() < 0)
                throw new InvalidOperationException("未找到 Windows Boot Manager 固件启动项，无法设置安全回退。");

            string backup = BackupConfiguration(st, espRoot, log);
            AppendLog(log, "备份目录: " + backup);
            SaveVbiosBuildArtifacts(backup, nv.Image, baseOptionRom, build, fwsec,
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
            WriteConfig(opt, oldSlot, created, build.OptionRomSha256, build.OutputSha256);

            UefiBoot.SetBootNext(oldSlot);
            AppendLog(log, "已挂载一次性 BootNext=Boot" + oldSlot.ToString("X4") + "；重启后生效。");
            AppendLog(log, "========== 部署完成 ==========");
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
            // The display EFI's optional ReBAR.CFG would conflict with the old-EFI ReBAR switch.
            string rebarCfg = AppPaths.EspFile(espRoot, "\\EFI\\40HX\\REBAR.CFG");
            if (File.Exists(rebarCfg)) File.Delete(rebarCfg);
            Directory.CreateDirectory(AppPaths.EspFile(espRoot, "\\EFI\\40HX\\LOGS"));
            AppendLog(log, "ESP 资源部署完成（旧 EFI + 显示 EFI + 功能 marker + chain-target）。");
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
                k.SetValue("vbios", File.ReadAllBytes(overrideRom), RegistryValueKind.Binary);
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
                foreach (KeyValuePair<string, int> kv in dwords)
                    k.SetValue(kv.Key, kv.Value, RegistryValueKind.DWord);
                if (opt.Gen3) k.SetValue("RMPcieLinkSpeed", 5, RegistryValueKind.DWord);
                else k.DeleteValue("RMPcieLinkSpeed", false);
                foreach (string name in new string[] { "DevicesConnected", "RmDisableGsp", "RmDisableDisplay", "EdidLock" })
                    k.DeleteValue(name, false);
            }
            AppendLog(log, "显示/RM 注册表 profile 已写入（含 VBIOS 覆盖 327168 B）。");
        }

        private static void WriteConfig(InstallOptions opt, int oldSlot, bool created, string vbiosBaseSha256, string vbiosOverrideSha256)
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
                          "vbios_source=nvapi\r\n" +
                          "vbios_base_sha256=" + vbiosBaseSha256 + "\r\n" +
                          "vbios_override_sha256=" + vbiosOverrideSha256 + "\r\n" +
                          "install_time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n";
            WriteText(AppPaths.ConfigFile, text);
        }

        private static void SaveVbiosBuildArtifacts(string backup, byte[] rawImage, byte[] baseOptionRom,
            VbiosBuildInfo build, FwsecInfo fwsec, byte[] displayEfiOriginal, byte[] displayEfiPatched, Action<string> log)
        {
            try
            {
                File.WriteAllBytes(Path.Combine(backup, "vbios-nvapi-image.bin"), rawImage);
                File.WriteAllBytes(Path.Combine(backup, "vbios-option-rom.bin"), baseOptionRom);
                File.WriteAllBytes(Path.Combine(backup, "display-override-built.rom"), build.Output);
                File.WriteAllBytes(Path.Combine(backup, "fwsec-prod.bin"), fwsec.Prod);
                File.WriteAllBytes(Path.Combine(backup, "display-efi-original.efi"), displayEfiOriginal);
                File.WriteAllBytes(Path.Combine(backup, "display-efi-patched.efi"), displayEfiPatched);
                string info = "CMP30HX All-in-One " + AppPaths.AppVersion + "\r\n" +
                              "NVAPI image: " + rawImage.Length + " B, sha256=" + VbiosTools.Sha256Hex(rawImage) + "\r\n" +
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

        public static void Uninstall(Action<string> log)
        {
            if (!IsAdministrator()) throw new InvalidOperationException("需要管理员权限。");
            AppendLog(log, "========== 卸载/清理 开始 ==========");
            UefiBoot.EnablePrivilege();
            PsUtil.UninstallTasks(log);
            try { UefiBoot.RemoveOldBootEntries(); AppendLog(log, "已移除旧版 CMP30HX Unlock 固件启动项。"); }
            catch (Exception ex) { AppendLog(log, "移除固件启动项失败: " + ex.Message); }
            try { UefiBoot.ArmWindowsFallback(); AppendLog(log, "已设置下次启动回退到 Windows Boot Manager。"); }
            catch (Exception ex) { AppendLog(log, "设置 Windows 回退失败: " + ex.Message); }

            string esp = PsUtil.MountEsp();
            if (esp != null)
            {
                foreach (string rel in AppPaths.ManagedEspFiles)
                {
                    try
                    {
                        string p = AppPaths.EspFile(esp, rel);
                        if (File.Exists(p)) { File.Delete(p); AppendLog(log, "删除 ESP 文件: " + rel); }
                    }
                    catch (Exception ex) { AppendLog(log, "删除失败 " + rel + ": " + ex.Message); }
                }
            }
            else AppendLog(log, "ESP 未挂载，跳过 ESP 清理。");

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
                catch (Exception ex) { AppendLog(log, "注册表清理失败: " + ex.Message); }
            }

            foreach (string f in new string[] { AppPaths.Gen3Exe, AppPaths.GpuZExe, AppPaths.ConfigFile })
            {
                try { if (File.Exists(f)) File.Delete(f); } catch { }
            }
            try { if (Directory.Exists(AppPaths.StagingDir)) Directory.Delete(AppPaths.StagingDir, true); } catch { }
            AppendLog(log, "已清理本工具文件和启动项。备份/日志保留在 " + AppPaths.InstallDir);
            AppendLog(log, "========== 卸载/清理 完成 ==========");
        }
    }
}
