using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Cmp30HxAllInOne
{
    internal sealed class RemovableDriveInfo
    {
        public char Letter;
        public string Label = "";
        public string FileSystem = "";
        public long CapacityBytes;
        public long FreeBytes;

        public string Display
        {
            get
            {
                string label = string.IsNullOrEmpty(Label) ? "无卷标" : Label;
                string fs = string.IsNullOrEmpty(FileSystem) ? "?" : FileSystem;
                return Letter.ToString() + ":  " + label + "  (" + FormatSize(CapacityBytes) + ", " + fs +
                       ", 可用 " + FormatSize(FreeBytes) + ")";
            }
        }

        public override string ToString()
        {
            return Display;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024L * 1024L)
                return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture) + " GiB";
            if (bytes >= 1024L * 1024L)
                return (bytes / (1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture) + " MiB";
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }
    }

    internal static class UsbRescue
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private const string RescueReadmeName = "USB_RESCUE_README.txt";
        private const string BuildInfoName = "rescue-build-info.txt";
        private const string ToolsDirName = "Tools";
        private const string ToolsExeName = "CMP30HX-Unlocker-AllInOne.exe";

        private static void Log(Action<string> log, string message)
        {
            if (log != null) log(message);
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.AppendAllText(AppPaths.InstallLog,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] [USB] " + message + "\r\n", Utf8NoBom);
            }
            catch { }
        }

        public static List<RemovableDriveInfo> ListRemovableDrives()
        {
            List<RemovableDriveInfo> result = new List<RemovableDriveInfo>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Removable || !d.IsReady) continue;
                    if (string.IsNullOrEmpty(d.Name) || d.Name.Length < 2 || d.Name[1] != ':') continue;
                    RemovableDriveInfo info = new RemovableDriveInfo();
                    info.Letter = char.ToUpperInvariant(d.Name[0]);
                    info.FileSystem = d.DriveFormat;
                    try { info.Label = d.VolumeLabel; } catch { }
                    info.CapacityBytes = d.TotalSize;
                    info.FreeBytes = d.AvailableFreeSpace;
                    result.Add(info);
                }
                catch { }
            }
            result.Sort(delegate(RemovableDriveInfo a, RemovableDriveInfo b) { return a.Letter.CompareTo(b.Letter); });
            return result;
        }

        /// <summary>
        /// Builds the boot-chain files that are independent of the Windows Boot Manager.
        /// The Windows Boot Manager/BCD is written directly to the USB by bcdboot.exe
        /// after this staging tree exists. This method makes no system changes.
        /// </summary>
        public static void PrepareStage(string stageRoot, InstallOptions opt, Action<string> log)
        {
            if (opt == null) opt = new InstallOptions();
            if (string.IsNullOrEmpty(stageRoot)) throw new ArgumentNullException("stageRoot");

            string stage = Path.GetFullPath(stageRoot);
            if (File.Exists(stage)) throw new InvalidOperationException("暂存路径是一个文件：" + stage);
            if (Directory.Exists(stage) && Directory.GetFileSystemEntries(stage).Length > 0)
                throw new InvalidOperationException("暂存目录必须为空：" + stage);
            string stageTrim = stage.TrimEnd('\\');
            string rootTrim = Path.GetPathRoot(stage).TrimEnd('\\');
            if (string.Equals(stageTrim, rootTrim, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("不能使用磁盘根目录作为暂存目录。");

            SystemStatus st = GpuTools.Detect();
            if (!st.GpuFound)
                throw new InvalidOperationException("未检测到 NVIDIA CMP 30HX（10DE:2189）显示设备，无法构建 U 盘救援链。");
            if (st.SecureBoot)
                throw new InvalidOperationException("Secure Boot 处于开启状态。U 盘救援链使用未签名 EFI，必须先关闭 Secure Boot。");

            string work = Path.Combine(Path.GetTempPath(), "CMP30HX-usb-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                string assets = Path.Combine(work, "assets");
                Installer.ExtractAssets(assets);
                string oldEfi = Path.Combine(assets, "old", "CMP30HX.EFI");
                string displayTemplate = Path.Combine(assets, "display", "BOOTX64.EFI");
                if (!File.Exists(oldEfi)) throw new FileNotFoundException("内嵌旧版 CMP30HX EFI 缺失。");
                if (!File.Exists(displayTemplate)) throw new FileNotFoundException("内嵌显示 EFI 缺失。");

                Log(log, "U 盘救援链构建: 设备=" + st.DriverDesc + "，驱动=" + st.DriverVersion + "，VBIOS=" + st.VbiosVersion +
                         "，SecureBoot=0");

                NvVbiosImage nv = NvApiVbios.Read();
                if (!nv.Success)
                    throw new InvalidOperationException("无法从当前显卡提取 VBIOS（需要驱动提供 NvAPI_GPU_GetVbiosImage）：" + nv.Error);
                if (nv.Truncated)
                    throw new InvalidOperationException("NVAPI 返回的 VBIOS 镜像可能被截断，已中止 U 盘链构建。");
                string rawHash = VbiosTools.Sha256Hex(nv.Image);
                Log(log, "VBIOS 提取: running image=" + nv.Image.Length + " B, sha256=" + rawHash +
                         ", device=10DE:2189, bus=" + nv.BusId);

                string normalizeDetail;
                byte[] baseOptionRom = VbiosTools.NormalizeOptionRom(nv.Image, out normalizeDetail);
                Log(log, "VBIOS 镜像: " + normalizeDetail);

                FwsecInfo fwsec = VbiosTools.ExtractFwsec(baseOptionRom);
                Log(log, "FWSEC 提取: " + fwsec.Details);
                if (!fwsec.ExpectedMetadata)
                    throw new InvalidOperationException("提取到的 FWSEC 元数据与显示 EFI 不兼容；已中止 U 盘链构建。");

                VbiosBuildInfo build = VbiosTools.BuildDisplayOverride(baseOptionRom);
                Log(log, "显示覆盖重建: " + build.Details);

                byte[] displayEfiOriginal = File.ReadAllBytes(displayTemplate);
                string efiPatchDetail;
                byte[] displayEfiPatched = VbiosTools.PatchDisplayEfiFwsec(displayEfiOriginal, fwsec.Prod, out efiPatchDetail);
                Log(log, efiPatchDetail);
                string displayOrigHash = VbiosTools.Sha256Hex(displayEfiOriginal);
                string displayPatchedHash = VbiosTools.Sha256Hex(displayEfiPatched);

                Directory.CreateDirectory(stage);

                CopyFile(oldEfi, Path.Combine(stage, "EFI\\CMP30HX\\CMP30HX.EFI"), log);
                // Firmware fallback path on removable media. This makes the USB
                // chain start without creating a persistent firmware boot entry.
                CopyFile(oldEfi, Path.Combine(stage, "EFI\\Boot\\BOOTX64.EFI"), log);
                foreach (string f in AppPaths.OldPayloadFiles)
                {
                    string src = Path.Combine(assets, "old", f);
                    CopyFile(src, Path.Combine(stage, f), log);
                }

                Directory.CreateDirectory(Path.Combine(stage, "EFI\\30HX"));
                File.WriteAllBytes(Path.Combine(stage, "EFI\\30HX\\BOOTX64.EFI"), displayEfiPatched);
                Log(log, "显示 EFI 已写入暂存目录，sha256=" + displayPatchedHash);

                string tx = "# CMP 30HX All-in-One\r\n" +
                            "output = quiet\r\n" +
                            "no_log = false\r\n" +
                            "no_console = true\r\n" +
                            "i_know_what_i_am_doing = 0\r\n" +
                            "reconnect = off\r\n";
                WriteText(Path.Combine(stage, "tx.ini"), tx);
                WriteText(Path.Combine(stage, "chain-target.txt"), AppPaths.DisplayEfiPath + "\r\n");

                WriteMarker(stage, "tu116-gen3.txt", "CMP30HX_TU116_GEN3_V1=1", opt.Gen3);
                WriteMarker(stage, "tu116-rebar.txt", "CMP30HX_TU116_REBAR_8G=1", opt.ReBar);
                WriteMarker(stage, "tu116-tpc-unlock.txt", "CMP30HX_TU116_TPC_DYNAMIC_24SM=1", opt.Sm);
                WriteMarker(stage, "tu116-media.txt", "CMP30HX_TU116_MEDIA_UNLOCK=1", opt.Media);
                WriteText(Path.Combine(stage, "EFI\\30HX\\FEATURES.CFG"), Installer.DisplayFeaturesText(opt));
                // The display EFI's optional ReBAR.CFG would conflict with the old-EFI ReBAR switch.
                string rebarCfg = Path.Combine(stage, "EFI\\40HX\\REBAR.CFG");
                if (File.Exists(rebarCfg)) File.Delete(rebarCfg);
                Directory.CreateDirectory(Path.Combine(stage, "EFI\\40HX\\LOGS"));

                bool toolIncluded = false;
                string self = "";
                try
                {
                    self = Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
                    if (File.Exists(self))
                    {
                        string toolsDir = Path.Combine(stage, ToolsDirName);
                        Directory.CreateDirectory(toolsDir);
                        File.Copy(self, Path.Combine(toolsDir, ToolsExeName), true);
                        toolIncluded = true;
                    }
                }
                catch (Exception ex)
                {
                    Log(log, "警告：未能把本工具复制到 U 盘 Tools 目录（不影响启动链）: " + ex.Message);
                }

                string licensesDir = Path.Combine(assets, "licenses");
                if (toolIncluded && Directory.Exists(licensesDir))
                {
                    try
                    {
                        string dstLicenses = Path.Combine(stage, ToolsDirName, "licenses");
                        CopyTree(licensesDir, dstLicenses);
                        Log(log, "第三方许可证文件已复制到 Tools\\licenses。");
                    }
                    catch (Exception ex)
                    {
                        Log(log, "警告：复制许可证文件失败: " + ex.Message);
                    }
                }

                string toolsPath = Path.Combine(stage, ToolsDirName);
                Directory.CreateDirectory(toolsPath);
                try { File.WriteAllBytes(Path.Combine(toolsPath, "display-override-auto.rom"), build.Output); }
                catch (Exception ex) { Log(log, "警告：未能保存显示覆盖参考文件: " + ex.Message); }

                string info = "CMP30HX All-in-One " + AppPaths.AppVersion + " USB boot/rescue build\r\n" +
                              "created=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                              "gpu=" + st.DriverDesc + "\r\ndriver=" + st.DriverVersion + "\r\nvbios=" + st.VbiosVersion + "\r\n" +
                              "nvapi image bytes=" + nv.Image.Length + " sha256=" + rawHash + "\r\n" +
                              "base option ROM bytes=" + baseOptionRom.Length + " sha256=" + VbiosTools.Sha256Hex(baseOptionRom) + "\r\n" +
                              "display override bytes=" + build.Output.Length + " sha256=" + build.OutputSha256 + "\r\n" +
                              "fwsec bytes=" + fwsec.Prod.Length + " sha256=" + fwsec.ProdSha256 + "\r\n" +
                              fwsec.Details + "\r\n" +
                              build.Details + "\r\n" +
                              "display EFI original sha256=" + displayOrigHash + "\r\n" +
                              "display EFI patched sha256=" + displayPatchedHash + "\r\n" +
                              "options: Gen3=" + opt.Gen3 + " ReBar=" + opt.ReBar + " Sm=" + opt.Sm +
                              " Media=" + opt.Media + " Display=" + opt.Display + "\r\n" +
                              "toolIncluded=" + toolIncluded + "\r\n" +
                              "Windows Boot Manager: added on the USB by bcdboot /s when the drive is written.\r\n" +
                              "Boot entries: no firmware BootXXXX entries were created by this build.\r\n";
                WriteText(Path.Combine(toolsPath, BuildInfoName), info);

                string readme = BuildUsbReadme(opt, toolIncluded);
                WriteText(Path.Combine(stage, RescueReadmeName), readme);

                Log(log, "U 盘启动链暂存文件已生成：" + stage);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(work)) Directory.Delete(work, true);
                }
                catch (Exception ex)
                {
                    Log(log, "临时资源清理失败（不影响 U 盘）: " + ex.Message);
                }
            }
        }

        private static string BuildUsbReadme(InstallOptions opt, bool toolIncluded)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("CMP 30HX 全功能一键解锁 - U 盘启动/救援盘");
            sb.AppendLine("生成版本: v" + AppPaths.AppVersion + "    生成时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            sb.AppendLine("启动方式");
            sb.AppendLine("  1. 请在主板中关闭 Secure Boot。");
            sb.AppendLine("  2. 插入本 U 盘，开机时按主板启动菜单键（常见为 F8 / F11 / F12 / Esc）。");
            sb.AppendLine("  3. 选择 UEFI: <本 U 盘>（不同主板显示名称可能不同）。");
            sb.AppendLine("  4. 启动链：旧版解锁 EFI -> 显示解锁 EFI -> U 盘上的 Windows Boot Manager -> 本机 Windows。");
            sb.AppendLine();
            sb.AppendLine("本次构建选项");
            sb.AppendLine("  Gen3=" + (opt.Gen3 ? "on" : "off") +
                          "，ReBAR=" + (opt.ReBar ? "on" : "off") +
                          "，24SM/TPC=" + (opt.Sm ? "on" : "off") +
                          "，NVDEC/NVENC=" + (opt.Media ? "on" : "off") +
                          "，DP/DVI 显示输出=" + (opt.Display ? "on" : "off") + "。");
            if (!opt.Display)
                sb.AppendLine("  显示输出关闭：从本 U 盘启动时 30HX 不点亮显示器，请使用核显或第二显卡。");
            sb.AppendLine();
            sb.AppendLine("重要说明");
            sb.AppendLine("  - 制作本 U 盘时已将其格式化为 FAT32，U 盘上的原有数据已被清空。");
            sb.AppendLine("  - 本 U 盘启动链使用未签名 EFI，Secure Boot 必须关闭。");
            sb.AppendLine("  - 本功能不会新增或删除固件启动项，不会改写内部 ESP 的现有启动链；");
            sb.AppendLine("    U 盘启动时通过主板启动菜单选择即可。");
            sb.AppendLine("  - U 盘上的 Windows Boot Manager/BCD 由 Windows 的 bcdboot /s 生成，指向本机");
            sb.AppendLine("    已安装的 Windows。它仍要求本机 Windows 分区可用。");
            sb.AppendLine("  - Windows 中的显示 VBIOS 覆盖（注册表 vbios，若内部安装启用了显示输出）和启动任务仍在内部安装中。");
            sb.AppendLine("    如果内部安装已损坏或显示/Gen3 未生效，进入 Windows 后运行");
            sb.AppendLine("    C:\\ProgramData\\CMP30HX-Unlocker\\CMP30HX-Unlocker.exe 并点击“重新部署 / 修复”。");
            if (toolIncluded)
                sb.AppendLine("    本 U 盘 Tools\\" + ToolsExeName + " 也提供一份工具副本用于修复。");
            sb.AppendLine("  - 本盘的启动链是与当前 VBIOS / 当前机器绑定的；更换显卡、刷写 VBIOS 或重装");
            sb.AppendLine("    Windows 后请重新制作。");
            sb.AppendLine("  - BitLocker 系统从本 U 盘启动时，可能因启动介质变化而要求输入恢复密钥。");
            sb.AppendLine("  - 如果本机内部 Windows 也无法启动，本 U 盘不能替代 Windows 修复介质。");
            sb.AppendLine("  - 许可证与第三方声明见 Tools\\licenses 目录。");
            return sb.ToString();
        }

        public static void Create(char letter, InstallOptions opt, Action<string> log)
        {
            CreateCore(letter, opt, log, false);
        }

        /// <summary>
        /// Internal entry point used by tests with a temporary VHD. The public
        /// Create() method always requires a removable drive.
        /// </summary>
        internal static void CreateCore(char letter, InstallOptions opt, Action<string> log, bool allowNonRemovable)
        {
            if (!Installer.IsAdministrator())
                throw new InvalidOperationException("需要管理员权限才能格式化和写入 U 盘。");
            char d = char.ToUpperInvariant(letter);
            if (d < 'A' || d > 'Z') throw new ArgumentException("无效的 U 盘盘符。", "letter");
            if (opt == null) opt = new InstallOptions();

            string root = d + ":\\";
            DriveInfo di = new DriveInfo(root);
            if (!di.IsReady)
                throw new InvalidOperationException("目标 U 盘不可用：" + root);
            if (!allowNonRemovable && di.DriveType != DriveType.Removable)
                throw new InvalidOperationException("只能对可移动 U 盘制作救援盘，已拒绝：" + root);
            string systemRoot = Path.GetPathRoot(Environment.SystemDirectory);
            if (!string.IsNullOrEmpty(systemRoot) && char.ToUpperInvariant(systemRoot[0]) == d)
                throw new InvalidOperationException("不能对 Windows 系统盘制作救援盘：" + root);

            string label = "";
            try { label = di.VolumeLabel; } catch { }
            Log(log, "========== 制作 U 盘启动/救援盘 ==========");
            Log(log, "目标: " + root + " " + label + "，容量=" + di.TotalSize + " B，文件系统=" + di.DriveFormat);

            string work = Path.Combine(Path.GetTempPath(), "CMP30HX-usb-build-" + Guid.NewGuid().ToString("N"));
            string stage = Path.Combine(work, "stage");
            Directory.CreateDirectory(work);
            try
            {
                // Build and validate the complete boot chain before touching the USB.
                PrepareStage(stage, opt, log);

                FormatVolume(d, log);

                // bcdboot /s writes only the Windows boot files/BCD to the USB
                // volume and deliberately does not create a firmware boot entry.
                RunBcdBoot(d, log);

                CopyTree(stage, root);
                Log(log, "启动链文件已复制到 U 盘");

                VerifyTarget(root, stage, log);
                Log(log, "========== U 盘启动/救援盘制作完成 ==========");
                Log(log, "没有新增或删除任何固件启动项；请从主板启动菜单选择该 U 盘的 UEFI 启动项。");
            }
            finally
            {
                try
                {
                    if (Directory.Exists(work)) Directory.Delete(work, true);
                }
                catch (Exception ex)
                {
                    Log(log, "临时目录清理失败（不影响 U 盘）: " + ex.Message);
                }
            }
        }

        private static void FormatVolume(char letter, Action<string> log)
        {
            Log(log, "正在格式化 " + letter + ": 为 FAT32（会清空该 U 盘全部数据）...");
            string script =
                "$v = Get-Volume -DriveLetter '" + letter + "' -ErrorAction Stop; " +
                "if(-not $v){ throw 'volume not found' }; " +
                "Format-Volume -DriveLetter '" + letter + "' -FileSystem FAT32 -NewFileSystemLabel 'CMP30HX' " +
                "-Full:$false -Confirm:$false -Force -ErrorAction Stop | Out-Null; " +
                "Start-Sleep -Seconds 1; " +
                "$v2 = Get-Volume -DriveLetter '" + letter + "' -ErrorAction Stop; " +
                "Write-Output ('volume=' + $v2.DriveLetter + ' fs=' + $v2.FileSystem + ' label=' + $v2.FileSystemLabel + ' size=' + $v2.Size)";
            ProcResult r = PsUtil.RunPS(script, 300000);
            if (r.ExitCode != 0)
                throw new InvalidOperationException("格式化 U 盘为 FAT32 失败。请确认 U 盘未写保护、未被占用，且容量/Windows 版本支持 FAT32。" +
                                                    Environment.NewLine + FirstNonEmpty(r.StdErr, r.StdOut));
            Log(log, "格式化结果: " + FirstNonEmpty(r.StdOut, "(完成)").Trim());

            bool fat32 = false;
            for (int i = 0; i < 30; i++)
            {
                try
                {
                    DriveInfo di = new DriveInfo(letter + ":\\");
                    if (di.IsReady && string.Equals(di.DriveFormat, "FAT32", StringComparison.OrdinalIgnoreCase))
                    {
                        fat32 = true;
                        break;
                    }
                }
                catch { }
                Thread.Sleep(500);
            }
            if (!fat32)
                throw new InvalidOperationException("格式化后未检测到 FAT32 卷：" + letter + ":");
        }

        private static void RunBcdBoot(char letter, Action<string> log)
        {
            Log(log, "正在写入 Windows Boot Manager/BCD（bcdboot /s，不写固件启动项）...");
            string windowsDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (string.IsNullOrEmpty(windowsDir))
                windowsDir = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Windows");
            string bcdboot = Path.Combine(Environment.SystemDirectory, "bcdboot.exe");
            if (!File.Exists(bcdboot))
                bcdboot = Path.Combine(windowsDir, "System32", "bcdboot.exe");
            if (!File.Exists(bcdboot))
                throw new FileNotFoundException("找不到 bcdboot.exe。");

            string args = "\"" + windowsDir + "\" /s " + letter + ": /f UEFI";
            ProcResult r = PsUtil.Run(bcdboot, args, 300000);
            Log(log, "bcdboot: exit=" + r.ExitCode);
            if (r.ExitCode != 0)
                throw new InvalidOperationException("bcdboot 写入 Windows Boot Manager 失败。请确认 U 盘为可用的 FAT32 卷。" +
                                                    Environment.NewLine + "bcdboot exit=" + r.ExitCode);

            string root = letter + ":\\";
            string bootmgr = Path.Combine(root, "EFI\\Microsoft\\Boot\\bootmgfw.efi");
            string bcd = Path.Combine(root, "EFI\\Microsoft\\Boot\\BCD");
            if (!File.Exists(bootmgr) || !File.Exists(bcd))
                throw new InvalidOperationException("bcdboot 返回成功，但 U 盘上缺少 Windows Boot Manager 或 BCD 文件。");
        }

        private static void VerifyTarget(string root, string stage, Action<string> log)
        {
            string[] required = new string[]
            {
                "EFI\\Boot\\BOOTX64.EFI",
                "EFI\\CMP30HX\\CMP30HX.EFI",
                "EFI\\30HX\\BOOTX64.EFI",
                "EFI\\30HX\\FEATURES.CFG",
                "EFI\\Microsoft\\Boot\\bootmgfw.efi",
                "EFI\\Microsoft\\Boot\\BCD",
                "tx.ini",
                "chain-target.txt",
                RescueReadmeName
            };
            foreach (string rel in required)
            {
                string p = Path.Combine(root, rel);
                if (!File.Exists(p) || new FileInfo(p).Length == 0)
                    throw new InvalidOperationException("U 盘救援文件校验失败，缺少: " + rel);
            }
            string chain = File.ReadAllText(Path.Combine(root, "chain-target.txt"), Utf8NoBom).Trim();
            if (!string.Equals(chain, AppPaths.DisplayEfiPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("U 盘上的 chain-target.txt 内容不正确: " + chain);

            string targetBoot = Path.Combine(root, "EFI\\Boot\\BOOTX64.EFI");
            string stageBoot = Path.Combine(stage, "EFI\\Boot\\BOOTX64.EFI");
            if (File.Exists(stageBoot))
            {
                if (new FileInfo(targetBoot).Length != new FileInfo(stageBoot).Length)
                    throw new InvalidOperationException("U 盘默认启动 EFI 未正确替换为解锁链。");
            }
            Log(log, "校验通过：UEFI 链文件、Windows Boot Manager/BCD、说明文件齐全。");
        }

        private static void WriteMarker(string stageRoot, string name, string content, bool enabled)
        {
            string path = Path.Combine(stageRoot, name);
            if (enabled) WriteText(path, content + "\r\n");
            else if (File.Exists(path)) File.Delete(path);
        }

        private static void CopyFile(string source, string dest, Action<string> log)
        {
            if (!File.Exists(source)) throw new FileNotFoundException("Asset missing", source);
            string dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.Copy(source, dest, true);
            Log(log, "复制: " + dest + " (" + new FileInfo(dest).Length + " B)");
        }

        private static void CopyTree(string source, string dest)
        {
            if (!Directory.Exists(source)) throw new DirectoryNotFoundException("Source directory missing: " + source);
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(source.Length).TrimStart('\\');
                string target = Path.Combine(dest, rel);
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.Copy(file, target, true);
            }
        }

        private static void WriteText(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, text, Utf8NoBom);
        }

        private static string FirstNonEmpty(string a, string b)
        {
            if (!string.IsNullOrEmpty(a) && a.Trim().Length > 0) return a;
            if (!string.IsNullOrEmpty(b) && b.Trim().Length > 0) return b;
            return "";
        }
    }
}
