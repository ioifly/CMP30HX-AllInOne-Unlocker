using System;
using System.IO;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal static class Diagnostics
    {
        public static int Run()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("CMP30HX All-in-One diagnostics " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("OS=" + Environment.OSVersion.VersionString + " 64bit=" + Environment.Is64BitOperatingSystem +
                          " admin=" + Installer.IsAdministrator());
            try
            {
                UefiBoot.EnablePrivilege();
                sb.AppendLine("SeSystemEnvironmentPrivilege=ok");
                sb.AppendLine("--- Boot entries ---");
                foreach (BootEntry e in UefiBoot.ReadEntries())
                {
                    sb.AppendLine("Boot" + e.Slot.ToString("X4") + " attrs=0x" + e.Attributes.ToString("x") +
                                  " desc=\"" + e.Description + "\" raw=" + e.Raw.Length + " fpl=" + e.FilePathList.Length);
                }
                byte[] bo = UefiBoot.ReadVar("BootOrder");
                sb.AppendLine("BootOrder raw=" + (bo == null ? "(none)" : BitConverter.ToString(bo)));
                byte[] bn = UefiBoot.ReadVar("BootNext");
                sb.AppendLine("BootNext raw=" + (bn == null ? "(none)" : BitConverter.ToString(bn)));
                sb.AppendLine("windowsSlot=" + UefiBoot.FindWindowsSlot());
                sb.AppendLine("oldSlot=" + UefiBoot.FindOldSlot());
                sb.AppendLine("bootOrder=" + string.Join(",", Array.ConvertAll(UefiBoot.ReadBootOrder(), delegate(int x) { return "Boot" + x.ToString("X4"); })));
            }
            catch (Exception ex)
            {
                sb.AppendLine("UEFI ERROR: " + ex.ToString());
            }
            try
            {
                string esp = PsUtil.MountEsp();
                sb.AppendLine("ESP=" + (esp ?? "(mount failed)"));
                if (esp != null)
                {
                    sb.AppendLine("oldEfi=" + File.Exists(AppPaths.EspFile(esp, AppPaths.OldEntryPath)));
                    sb.AppendLine("displayEfi=" + File.Exists(AppPaths.EspFile(esp, AppPaths.DisplayEfiPath)));
                    string featurePath = AppPaths.EspFile(esp, AppPaths.DisplayFeaturesPath);
                    sb.AppendLine("displayFeatures=" + File.Exists(featurePath) +
                                  (File.Exists(featurePath) ? " " + File.ReadAllText(featurePath).Replace("\r", " ").Replace("\n", " | ") : ""));
                    sb.AppendLine("tx.ini=" + File.Exists(AppPaths.EspFile(esp, "\\tx.ini")));
                    sb.AppendLine("chain-target=" + File.Exists(AppPaths.EspFile(esp, "\\chain-target.txt")));
                }
            }
            catch (Exception ex) { sb.AppendLine("ESP ERROR: " + ex.Message); }
            try
            {
                SystemStatus st = GpuTools.Detect();
                sb.AppendLine("gpuFound=" + st.GpuFound + " classKey=" + st.ClassKey);
                sb.AppendLine("driver=" + st.DriverVersion + " desc=" + st.DriverDesc + " inf=" + st.InfPath);
                sb.AppendLine("vbios=" + st.VbiosVersion + " secureBoot=" + st.SecureBoot);
                sb.AppendLine("displayActive=" + st.DisplayActive + " displayAttached=" + st.DisplayAttached + " bar1=" + st.Bar1MiB + "MiB");
                sb.AppendLine("gen3=" + st.Gen3Status);
                sb.AppendLine("efi=" + st.EfiSummary);
                sb.AppendLine("error=" + st.Error);
            }
            catch (Exception ex) { sb.AppendLine("GPU ERROR: " + ex.ToString()); }
            try
            {
                sb.AppendLine("installedExe=" + File.Exists(AppPaths.InstalledExe));
                sb.AppendLine("config=" + (File.Exists(AppPaths.ConfigFile) ? File.ReadAllText(AppPaths.ConfigFile).Replace("\r", " ").Replace("\n", " | ") : "(none)"));
                sb.AppendLine("installTasks=");
                ProcResult r = PsUtil.RunPS("Get-ScheduledTask -TaskName 'CMP30HX*' -ErrorAction SilentlyContinue | ForEach-Object { $_.TaskName + '=' + $_.State }", 30000);
                sb.AppendLine((r.StdOut ?? "").Replace("\r", "").Trim());
            }
            catch (Exception ex) { sb.AppendLine("TASK ERROR: " + ex.Message); }

            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.WriteAllText(AppPaths.DiagFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
            return 0;
        }
    }
}
