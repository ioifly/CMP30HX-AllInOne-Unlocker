using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal sealed class BootGuardInfo
    {
        public bool Pending;
        public bool RollbackDone;
        public string BackupDir = "";
        public long InstallUtcTicks;
        public int OldSlot = -1;
        public bool OldSlotCreated;
        public string RollbackTime = "";
    }

    /// <summary>
    /// Small, tolerant key=value editor for the installed config.ini used by the
    /// boot task after Windows starts. It preserves comments and unrelated keys.
    /// </summary>
    internal static class BootGuardState
    {
        private static readonly object Sync = new object();

        public static BootGuardInfo Load()
        {
            BootGuardInfo info = new BootGuardInfo();
            Dictionary<string, string> cfg = ReadConfig();
            string value;
            if (cfg.TryGetValue("guard_pending", out value)) info.Pending = value == "1";
            if (cfg.TryGetValue("boot_rollback", out value)) info.RollbackDone = value == "1";
            if (cfg.TryGetValue("guard_backup", out value)) info.BackupDir = value;
            if (cfg.TryGetValue("guard_install_utc_ticks", out value))
            {
                long ticks;
                long.TryParse(value, out ticks);
                info.InstallUtcTicks = ticks;
            }
            if (cfg.TryGetValue("guard_old_slot", out value))
            {
                int slot;
                if (int.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out slot))
                    info.OldSlot = slot;
            }
            if (cfg.TryGetValue("guard_old_slot_created", out value)) info.OldSlotCreated = value == "1";
            if (cfg.TryGetValue("guard_rollback_time", out value)) info.RollbackTime = value;
            return info;
        }

        public static Dictionary<string, string> ReadConfig()
        {
            Dictionary<string, string> cfg = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(AppPaths.ConfigFile)) return cfg;
                foreach (string raw in File.ReadAllLines(AppPaths.ConfigFile))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int split = line.IndexOf('=');
                    if (split <= 0) continue;
                    cfg[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
            }
            catch { }
            return cfg;
        }

        public static void SetValue(string key, string value)
        {
            lock (Sync)
            {
                try
                {
                    Directory.CreateDirectory(AppPaths.InstallDir);
                    List<string> lines = File.Exists(AppPaths.ConfigFile)
                        ? new List<string>(File.ReadAllLines(AppPaths.ConfigFile))
                        : new List<string>();
                    string safe = (value ?? "").Replace("\r", "").Replace("\n", "");
                    bool replaced = false;
                    for (int i = 0; i < lines.Count; i++)
                    {
                        string line = lines[i].TrimStart();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int split = line.IndexOf('=');
                        if (split <= 0) continue;
                        if (string.Equals(line.Substring(0, split).Trim(), key, StringComparison.OrdinalIgnoreCase))
                        {
                            lines[i] = key + "=" + safe;
                            replaced = true;
                            break;
                        }
                    }
                    if (!replaced) lines.Add(key + "=" + safe);
                    File.WriteAllLines(AppPaths.ConfigFile, lines.ToArray(), new UTF8Encoding(false));
                }
                catch { }
            }
        }

        public static void MarkBootConfirmed()
        {
            SetValue("guard_pending", "0");
            SetValue("guard_last_confirm", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            SetValue("boot_rollback", "0");
            try
            {
                if (File.Exists(AppPaths.RollbackNoticeFile)) File.Delete(AppPaths.RollbackNoticeFile);
            }
            catch { }
        }

        public static void MarkRollback(string reason)
        {
            SetValue("guard_pending", "0");
            SetValue("boot_rollback", "1");
            SetValue("guard_rollback_time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            SetValue("guard_rollback_reason", reason);
        }

        public static void WriteNotice(string text)
        {
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.WriteAllText(AppPaths.RollbackNoticeFile, text, new UTF8Encoding(false));
            }
            catch { }
        }

        public static string ConsumeNotice()
        {
            try
            {
                if (!File.Exists(AppPaths.RollbackNoticeFile)) return null;
                string text = File.ReadAllText(AppPaths.RollbackNoticeFile, Encoding.UTF8);
                File.Delete(AppPaths.RollbackNoticeFile);
                return text;
            }
            catch { return null; }
        }
    }
}
