using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Cmp30HxAllInOne
{
    internal sealed class SystemStatus
    {
        public bool GpuFound;
        public string DeviceName = "";
        public string DriverDesc = "";
        public string DriverVersion = "";
        public string DriverDate = "";
        public string ProviderName = "";
        public string InfPath = "";
        public string ClassKey = "";
        public string GpuName = "";
        public string VbiosVersion = "";
        public bool SecureBoot;
        public bool DisplayActive;
        public bool DisplayAttached;
        public long Bar1MiB = -1;
        public string Gen3Status = "";
        public string EfiSummary = "";
        public bool ToolInstalled;
        public string Error = "";
        public string EspRoot = "";

        public bool VbiosSupported
        {
            get { return string.Equals(VbiosVersion, "90.16.58.00.21", StringComparison.OrdinalIgnoreCase); }
        }

    }

    internal static class GpuTools
    {
        private const string DisplayClassRoot = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

        public static string FindClassKey()
        {
            using (RegistryKey root = Registry.LocalMachine.OpenSubKey(DisplayClassRoot, false))
            {
                if (root == null) return null;
                foreach (string name in root.GetSubKeyNames())
                {
                    if (!Regex.IsMatch(name, @"^\d{4}$")) continue;
                    using (RegistryKey k = root.OpenSubKey(name, false))
                    {
                        if (k == null) continue;
                        string mid = k.GetValue("MatchingDeviceId") as string;
                        if (mid != null && mid.IndexOf("VEN_10DE&DEV_2189", StringComparison.OrdinalIgnoreCase) >= 0)
                            return DisplayClassRoot + "\\" + name;
                    }
                }
            }
            return null;
        }

        public static SystemStatus Detect()
        {
            var s = new SystemStatus();
            try
            {
                s.ClassKey = FindClassKey();
                if (s.ClassKey != null)
                {
                    s.GpuFound = true;
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(s.ClassKey, false))
                    {
                        if (k != null)
                        {
                            s.DriverDesc = Convert.ToString(k.GetValue("DriverDesc", ""));
                            s.DriverVersion = Convert.ToString(k.GetValue("DriverVersion", ""));
                            s.DriverDate = Convert.ToString(k.GetValue("DriverDate", ""));
                            s.ProviderName = Convert.ToString(k.GetValue("ProviderName", ""));
                            s.InfPath = Convert.ToString(k.GetValue("InfPath", ""));
                        }
                    }
                }

                using (RegistryKey sb = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", false))
                {
                    if (sb != null)
                    {
                        object v = sb.GetValue("UEFISecureBootEnabled");
                        if (v != null) s.SecureBoot = Convert.ToInt32(v) != 0;
                    }
                }

                string smi = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
                if (File.Exists(smi))
                {
                    ProcResult r = PsUtil.Run(smi, "-q", 20000);
                    if (r.ExitCode == 0 && !string.IsNullOrEmpty(r.StdOut))
                    {
                        string text = r.StdOut.Replace("\r", "");
                        string[] lines = text.Split('\n');
                        bool inBar1 = false;
                        foreach (string rawLine in lines)
                        {
                            string line = rawLine.Trim();
                            if (line.StartsWith("Product Name", StringComparison.OrdinalIgnoreCase))
                            {
                                int idx = line.IndexOf(':');
                                if (idx >= 0) { s.GpuName = line.Substring(idx + 1).Trim(); s.DeviceName = s.GpuName; }
                            }
                            else if (line.StartsWith("VBIOS Version", StringComparison.OrdinalIgnoreCase))
                            {
                                int idx = line.IndexOf(':');
                                if (idx >= 0) s.VbiosVersion = line.Substring(idx + 1).Trim();
                            }
                            else if (line.StartsWith("Display Active", StringComparison.OrdinalIgnoreCase))
                            {
                                int idx = line.IndexOf(':');
                                if (idx >= 0) s.DisplayActive = line.Substring(idx + 1).Trim().Equals("Enabled", StringComparison.OrdinalIgnoreCase);
                            }
                            else if (line.StartsWith("Display Attached", StringComparison.OrdinalIgnoreCase))
                            {
                                int idx = line.IndexOf(':');
                                if (idx >= 0) s.DisplayAttached = line.Substring(idx + 1).Trim().Equals("Yes", StringComparison.OrdinalIgnoreCase);
                            }
                            else if (line.StartsWith("BAR1 Memory Usage", StringComparison.OrdinalIgnoreCase))
                            {
                                inBar1 = true;
                            }
                            else if (inBar1 && line.StartsWith("Total", StringComparison.OrdinalIgnoreCase))
                            {
                                Match m = Regex.Match(line, @"(\d+)\s*MiB", RegexOptions.IgnoreCase);
                                if (m.Success)
                                {
                                    long v;
                                    if (long.TryParse(m.Groups[1].Value, out v)) s.Bar1MiB = v;
                                }
                                inBar1 = false;
                            }
                        }
                    }
                }

                string gen3 = AppPaths.Gen3Exe;
                if (!File.Exists(gen3)) gen3 = @"C:\ProgramData\cmp-display\CMP30HX-Gen3Set.exe";
                if (File.Exists(gen3))
                {
                    ProcResult g = PsUtil.Run(gen3, "--status", 20000);
                    string combined = ((g.StdOut ?? "") + " " + (g.StdErr ?? "")).Replace("\r", " ").Replace("\n", " ");
                    s.Gen3Status = combined.Trim();
                }

                s.EspRoot = PsUtil.MountEsp();
                if (s.EspRoot != null)
                {
                    string logsDir = AppPaths.EspFile(s.EspRoot, "\\EFI\\40HX\\LOGS");
                    string displaySummary = "";
                    if (Directory.Exists(logsDir))
                    {
                        string[] logs = Directory.GetFiles(logsDir, "L*.LOG");
                        Array.Sort(logs, StringComparer.OrdinalIgnoreCase);
                        if (logs.Length > 0)
                        {
                            string latest = logs[logs.Length - 1];
                            string text = "";
                            try { text = File.ReadAllText(latest); } catch { }
                            string sms = "";
                            Match m1 = Regex.Match(text, @"sms=(\d+)");
                            if (m1.Success) sms = m1.Groups[1].Value;
                            if (sms != "")
                                displaySummary = "sms=" + sms +
                                                 (text.IndexOf("FUSE_DISPLAY_V2 READY", StringComparison.OrdinalIgnoreCase) >= 0 ? ", display=ready" : "");
                            else if (text.IndexOf("HANDOFF_READY", StringComparison.OrdinalIgnoreCase) >= 0)
                                displaySummary = "HANDOFF_READY";
                        }
                    }
                    string oldLoader = AppPaths.EspFile(s.EspRoot, "\\loader.log");
                    if (File.Exists(oldLoader))
                    {
                        try
                        {
                            string oldText = File.ReadAllText(oldLoader);
                            var features = new System.Collections.Generic.List<string>();
                            if (oldText.IndexOf("TPC-UNLOCK: POST", StringComparison.OrdinalIgnoreCase) >= 0) features.Add("24SM");
                            if (oldText.IndexOf("MEDIA-TEST: POST", StringComparison.OrdinalIgnoreCase) >= 0) features.Add("NVDEC/NVENC");
                            if (oldText.IndexOf("CMP30HX-GEN3: SUCCESS", StringComparison.OrdinalIgnoreCase) >= 0) features.Add("Gen3");
                            if (features.Count > 0) displaySummary += (displaySummary == "" ? "" : " | ") + "旧EFI: " + string.Join("/", features.ToArray());
                        }
                        catch { }
                    }
                    s.EfiSummary = displaySummary;
                    s.ToolInstalled = File.Exists(AppPaths.InstalledExe) ||
                        (File.Exists(AppPaths.EspFile(s.EspRoot, AppPaths.OldEntryPath)) &&
                         File.Exists(AppPaths.EspFile(s.EspRoot, "\\chain-target.txt")));
                }
            }
            catch (Exception ex)
            {
                s.Error = ex.Message;
            }
            return s;
        }
    }
}
