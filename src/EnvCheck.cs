using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    internal static class EnvCheckLevel
    {
        public const string Pass = "pass";
        public const string Warn = "warn";
        public const string Fail = "fail";
    }

    internal sealed class EnvCheckItem
    {
        public string Name = "";
        public string Level = EnvCheckLevel.Pass;
        public string Summary = "";
        public string Advice = "";

        public string Badge
        {
            get
            {
                if (Level == EnvCheckLevel.Fail) return "未通过";
                if (Level == EnvCheckLevel.Warn) return "提醒";
                return "通过";
            }
        }
    }

    internal sealed class EnvReport
    {
        public readonly List<EnvCheckItem> Items = new List<EnvCheckItem>();
        public bool BitLockerProtected;
        public bool BitLockerInProgress;
        public string BitLockerSummary = "";
        public string ConflictSummary = "";
        public string EspRoot = "";

        public bool HasFail
        {
            get
            {
                foreach (EnvCheckItem item in Items)
                    if (item.Level == EnvCheckLevel.Fail) return true;
                return false;
            }
        }

        public bool HasWarn
        {
            get
            {
                foreach (EnvCheckItem item in Items)
                    if (item.Level == EnvCheckLevel.Warn) return true;
                return false;
            }
        }

        public string ToDisplayText()
        {
            StringBuilder sb = new StringBuilder();
            foreach (EnvCheckItem item in Items)
            {
                sb.Append("[").Append(item.Badge).Append("] ").Append(item.Name).Append("：")
                  .Append(item.Summary).Append("\r\n");
                if (!string.IsNullOrEmpty(item.Advice))
                    sb.Append("    处理建议：").Append(item.Advice).Append("\r\n");
                sb.Append("\r\n");
            }
            return sb.ToString();
        }

        public string ToLogText()
        {
            StringBuilder sb = new StringBuilder();
            foreach (EnvCheckItem item in Items)
            {
                if (sb.Length > 0) sb.Append(" ; ");
                sb.Append("[").Append(item.Badge).Append("] ").Append(item.Name).Append("=").Append(item.Summary);
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Read-only environment inspection plus an optional real ESP write/read/delete test.
    /// The test file is unique and removed in a finally block; no persistent system change is made.
    /// </summary>
    internal static class EnvCheck
    {
        [DllImport("kernel32.dll")]
        private static extern bool GetFirmwareType(out uint firmwareType);

        public static EnvReport Run(bool includeEspWriteTest)
        {
            EnvReport report = new EnvReport();

            bool admin = false;
            try { admin = Installer.IsAdministrator(); } catch { }
            report.Items.Add(new EnvCheckItem
            {
                Name = "管理员权限",
                Level = admin ? EnvCheckLevel.Pass : EnvCheckLevel.Fail,
                Summary = admin ? "已以管理员身份运行" : "当前没有管理员权限",
                Advice = admin ? "" : "请右键程序，选择“以管理员身份运行”，并在 UAC 提示中确认。"
            });

            try
            {
                uint fw = 0;
                bool got = GetFirmwareType(out fw);
                if (!got)
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "启动模式（UEFI）",
                        Level = EnvCheckLevel.Warn,
                        Summary = "无法读取固件类型，请自行确认系统为 UEFI 启动",
                        Advice = "本项目只支持 UEFI 启动；Legacy/CSM 启动无法加载未签名解锁 EFI。"
                    });
                }
                else if (fw == 2)
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "启动模式（UEFI）",
                        Level = EnvCheckLevel.Pass,
                        Summary = "UEFI 启动模式正常"
                    });
                }
                else
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "启动模式（UEFI）",
                        Level = EnvCheckLevel.Fail,
                        Summary = "当前不是 UEFI 启动模式（固件类型=" + fw + "）",
                        Advice = "请在 BIOS 中关闭 CSM/Legacy，改为纯 UEFI 启动后重试。"
                    });
                }
            }
            catch (Exception ex)
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "启动模式（UEFI）",
                    Level = EnvCheckLevel.Warn,
                    Summary = "无法读取固件类型：" + ex.Message
                });
            }

            try
            {
                object value = null;
                using (RegistryKey sb = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\SecureBoot\State", false))
                {
                    if (sb != null) value = sb.GetValue("UEFISecureBootEnabled");
                }
                if (value == null)
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "Secure Boot",
                        Level = EnvCheckLevel.Warn,
                        Summary = "无法从注册表确认 Secure Boot 状态",
                        Advice = "请进 BIOS 确认 Secure Boot 为 Disabled；本项目使用的 EFI 未签名，开启时会无法加载。"
                    });
                }
                else if (Convert.ToInt32(value) == 0)
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "Secure Boot",
                        Level = EnvCheckLevel.Pass,
                        Summary = "Secure Boot 已关闭"
                    });
                }
                else
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "Secure Boot",
                        Level = EnvCheckLevel.Fail,
                        Summary = "Secure Boot 处于开启状态",
                        Advice = "请进 BIOS 将 Secure Boot 设为 Disabled 后再安装；否则解锁 EFI 会被固件拒绝。"
                    });
                }
            }
            catch (Exception ex)
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "Secure Boot",
                    Level = EnvCheckLevel.Warn,
                    Summary = "读取 Secure Boot 状态异常：" + ex.Message
                });
            }

            string classKey = null;
            try { classKey = GpuTools.FindClassKey(); } catch { }
            if (!string.IsNullOrEmpty(classKey))
            {
                string desc = "";
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(classKey, false))
                        if (k != null) desc = Convert.ToString(k.GetValue("DriverDesc", ""));
                }
                catch { }
                report.Items.Add(new EnvCheckItem
                {
                    Name = "CMP 30HX 显卡",
                    Level = EnvCheckLevel.Pass,
                    Summary = "已检测到 10DE:2189" + (string.IsNullOrEmpty(desc) ? "" : "（" + desc + "）"),
                    Advice = ""
                });
            }
            else
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "CMP 30HX 显卡",
                    Level = EnvCheckLevel.Fail,
                    Summary = "未检测到 CMP 30HX（10DE:2189）",
                    Advice = "请确认显卡已正确安装并安装了可用的 NVIDIA 驱动。"
                });
            }

            AddBitLockerItem(report);
            AddConflictTaskItem(report);

            if (includeEspWriteTest)
            {
                try
                {
                    string esp = PsUtil.MountEsp();
                    if (string.IsNullOrEmpty(esp))
                    {
                        report.Items.Add(new EnvCheckItem
                        {
                            Name = "ESP 读写测试",
                            Level = EnvCheckLevel.Fail,
                            Summary = "无法挂载 EFI 系统分区（ESP）",
                            Advice = "请确认以管理员身份运行，并检查安全软件是否阻止挂载 ESP；系统部署需要写入 ESP。"
                        });
                    }
                    else
                    {
                        report.EspRoot = esp;
                        long freeMb = -1;
                        try
                        {
                            DriveInfo di = new DriveInfo(esp.Substring(0, 1));
                            freeMb = di.AvailableFreeSpace / 1048576;
                        }
                        catch { }
                        string dir = Path.Combine(esp.TrimEnd('\\'), "EFI");
                        string file = Path.Combine(dir, "cmp30hx_envcheck_" + Guid.NewGuid().ToString("N") + ".tmp");
                        bool wrote = false;
                        bool verified = false;
                        bool deleted = false;
                        try
                        {
                            Directory.CreateDirectory(dir);
                            byte[] probe = Encoding.ASCII.GetBytes("CMP-ENV-WRITE-V1");
                            using (FileStream fs = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            {
                                fs.Write(probe, 0, probe.Length);
                                fs.Flush(true);
                            }
                            wrote = true;
                            byte[] back = File.ReadAllBytes(file);
                            verified = back.Length == probe.Length;
                            if (verified)
                            {
                                for (int i = 0; i < probe.Length; i++)
                                    if (back[i] != probe[i]) { verified = false; break; }
                            }
                            File.Delete(file);
                            deleted = !File.Exists(file);
                        }
                        catch (Exception ex)
                        {
                            report.Items.Add(new EnvCheckItem
                            {
                                Name = "ESP 读写测试",
                                Level = EnvCheckLevel.Fail,
                                Summary = "ESP 写入/读回/删除失败：" + ex.Message,
                                Advice = "请检查管理员权限、ESP 只读/写保护、杀毒软件拦截或磁盘空间；系统部署无法继续。"
                            });
                        }
                        finally
                        {
                            if (File.Exists(file))
                            {
                                try { File.Delete(file); } catch { }
                            }
                        }
                        if (wrote)
                        {
                            if (verified && deleted)
                            {
                                report.Items.Add(new EnvCheckItem
                                {
                                    Name = "ESP 读写测试",
                                    Level = (freeMb >= 0 && freeMb < 64) ? EnvCheckLevel.Fail : EnvCheckLevel.Pass,
                                    Summary = "已实际写入临时文件、读回校验并删除（" + esp +
                                              (freeMb >= 0 ? "，剩余 " + freeMb + " MB" : "") + "）",
                                    Advice = (freeMb >= 0 && freeMb < 64) ? "ESP 可用空间不足 64 MB，请先释放空间。" : ""
                                });
                            }
                            else if (verified && !deleted)
                            {
                                report.Items.Add(new EnvCheckItem
                                {
                                    Name = "ESP 读写测试",
                                    Level = EnvCheckLevel.Fail,
                                    Summary = "ESP 测试文件写入并读回成功，但删除后仍存在",
                                    Advice = "请不要继续部署；检查 ESP 权限或设置，并手动删除测试文件。"
                                });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "ESP 读写测试",
                        Level = EnvCheckLevel.Fail,
                        Summary = "自检异常：" + ex.Message,
                        Advice = "请确认管理员权限和安全软件设置后重试。"
                    });
                }
            }
            else
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "ESP 读写测试",
                    Level = EnvCheckLevel.Pass,
                    Summary = "本次模式不需要写入内部 ESP，未执行写入测试（保持零系统改动）"
                });
            }

            return report;
        }

        private static void AddBitLockerItem(EnvReport report)
        {
            try
            {
                string script =
                    "$found=$false; " +
                    "try { " +
                    "  $vols=Get-CimInstance -Namespace 'root/CIMV2/Security/MicrosoftVolumeEncryption' -ClassName Win32_EncryptableVolume -ErrorAction Stop; " +
                    "  $sys=([string]$env:SystemDrive).TrimEnd(':'); " +
                    "  foreach($v in $vols){ $dl=([string]$v.DriveLetter).TrimEnd(':'); if($dl -eq $sys){ Write-Output ('BLVOL:'+$v.ProtectionStatus+':'+$v.ConversionStatus); $found=$true } } " +
                    "} catch { Write-Output ('BLERR:'+($_.Exception.Message -replace '[\\r\\n]+',' ')) }; " +
                    "if(-not $found){ Write-Output 'NONE' }";
                ProcResult r = PsUtil.RunPS(script, 30000);
                string output = (r.StdOut ?? "").Trim();
                string[] lines = output.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                string vol = "";
                string err = "";
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.StartsWith("BLVOL:", StringComparison.OrdinalIgnoreCase)) vol = line.Substring(6);
                    else if (line.StartsWith("BLERR:", StringComparison.OrdinalIgnoreCase)) err = line.Substring(6);
                }
                if (!string.IsNullOrEmpty(vol))
                {
                    string[] parts = vol.Split(':');
                    int protection = 0;
                    int conversion = 0;
                    if (parts.Length >= 2)
                    {
                        int.TryParse(parts[0], out protection);
                        int.TryParse(parts[1], out conversion);
                    }
                    bool inProgress = conversion == 2 || conversion == 3 || conversion == 5;
                    bool protectedOn = protection == 1;
                    report.BitLockerProtected = protectedOn;
                    report.BitLockerInProgress = inProgress;
                    if (inProgress)
                    {
                        report.BitLockerSummary = "系统盘正在执行 BitLocker 加密/解密（保护=" + protection + "，转换=" + conversion + "）";
                        report.Items.Add(new EnvCheckItem
                        {
                            Name = "BitLocker",
                            Level = EnvCheckLevel.Warn,
                            Summary = report.BitLockerSummary,
                            Advice = "建议等加密/解密完成后再修改 Secure Boot 或启动顺序。"
                        });
                    }
                    else if (protectedOn)
                    {
                        report.BitLockerSummary = "系统盘 BitLocker 保护已开启";
                        report.Items.Add(new EnvCheckItem
                        {
                            Name = "BitLocker",
                            Level = EnvCheckLevel.Warn,
                            Summary = "系统盘 BitLocker 保护已开启，重启可能要求输入 48 位恢复密钥",
                            Advice = "建议先暂停 BitLocker/设备加密保护，或确认已备份 48 位恢复密钥后再继续。"
                        });
                    }
                    else
                    {
                        report.Items.Add(new EnvCheckItem
                        {
                            Name = "BitLocker",
                            Level = EnvCheckLevel.Pass,
                            Summary = "系统盘未启用 BitLocker 保护或保护已暂停"
                        });
                    }
                }
                else if (!string.IsNullOrEmpty(err))
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "BitLocker",
                        Level = EnvCheckLevel.Warn,
                        Summary = "无法查询 BitLocker 状态：" + err,
                        Advice = "若系统盘启用了 BitLocker/设备加密，请自行确认恢复密钥可用。"
                    });
                }
                else
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "BitLocker",
                        Level = EnvCheckLevel.Pass,
                        Summary = "未检测到系统盘 BitLocker 保护"
                    });
                }
            }
            catch (Exception ex)
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "BitLocker",
                    Level = EnvCheckLevel.Warn,
                    Summary = "无法查询 BitLocker 状态：" + ex.Message,
                    Advice = "若系统盘启用了 BitLocker/设备加密，请自行确认恢复密钥可用。"
                });
            }
        }

        private static void AddConflictTaskItem(EnvReport report)
        {
            try
            {
                string script =
                    "$found=@(); " +
                    "Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object { $_.TaskName -match '(?i)40HX|P104|P2UNLOCK|PSeries' -and $_.State -ne 'Disabled' } | ForEach-Object { $found += $_.TaskName }; " +
                    "if($found.Count -gt 0){ Write-Output ('CONFLICT:' + ($found -join ',')) } else { Write-Output 'NONE' }";
                ProcResult r = PsUtil.RunPS(script, 30000);
                string output = (r.StdOut ?? "").Trim();
                string[] lines = output.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                string found = "";
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.StartsWith("CONFLICT:", StringComparison.OrdinalIgnoreCase))
                    {
                        found = line.Substring(9);
                        break;
                    }
                }
                if (!string.IsNullOrEmpty(found))
                {
                    report.ConflictSummary = found;
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "40HX/P104 解锁任务",
                        Level = EnvCheckLevel.Warn,
                        Summary = "检测到已启用的旧调速/解锁任务：" + found,
                        Advice = "请在“冲突检测”中检查并暂停/清除冲突任务；本工具不自动删除第三方任务。"
                    });
                }
                else
                {
                    report.Items.Add(new EnvCheckItem
                    {
                        Name = "40HX/P104 解锁任务",
                        Level = EnvCheckLevel.Pass,
                        Summary = "未检测到已启用的常见旧调速/解锁任务"
                    });
                }
            }
            catch (Exception ex)
            {
                report.Items.Add(new EnvCheckItem
                {
                    Name = "40HX/P104 解锁任务",
                    Level = EnvCheckLevel.Warn,
                    Summary = "无法检查旧调速/解锁任务：" + ex.Message
                });
            }
        }

        public static void ValidateOrThrow(EnvReport report)
        {
            if (report == null) return;
            foreach (EnvCheckItem item in report.Items)
            {
                if (item.Level == EnvCheckLevel.Fail)
                    throw new InvalidOperationException("环境自检未通过（" + item.Name + "）：" + item.Summary + " " + item.Advice);
            }
        }
    }
}
