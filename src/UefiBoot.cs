using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Cmp30HxAllInOne
{
    internal sealed class BootEntry
    {
        public int Slot;
        public uint Attributes;
        public string Description;
        public byte[] FilePathList;
        public byte[] Raw;
    }

    internal static class UefiBoot
    {
        private const string EfiGlobalGuid = "{8BE4DF61-93CA-11D2-AA0D-00E098032B8C}";
        private const uint AttrNvBsRt = 0x00000007;
        private const uint LoadOptionActive = 0x00000001;
        private const int EfiErrorNotFound = 203;
        private const int ErrorInsufficientBuffer = 122;
        private static bool _privEnabled;

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LuidAndAttributes
        {
            public Luid Luid;
            public uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TokenPrivileges
        {
            public uint PrivilegeCount;
            public LuidAndAttributes Privileges;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool LookupPrivilegeValue(string systemName, string name, out Luid luid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges,
            ref TokenPrivileges newState, uint bufferLength, IntPtr previousState, IntPtr returnLength);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFirmwareEnvironmentVariable(string name, string guid, byte[] buffer, uint size);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetFirmwareEnvironmentVariableEx(string name, string guid,
            byte[] value, uint size, uint attributes);

        public static void EnablePrivilege()
        {
            if (_privEnabled) return;
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x0028, out token))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "OpenProcessToken failed");
            try
            {
                Luid luid;
                if (!LookupPrivilegeValue(null, "SeSystemEnvironmentPrivilege", out luid))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "LookupPrivilegeValue failed");
                var tp = new TokenPrivileges();
                tp.PrivilegeCount = 1;
                tp.Privileges.Luid = luid;
                tp.Privileges.Attributes = 0x00000002;
                if (!AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "AdjustTokenPrivileges failed");
                int err = Marshal.GetLastWin32Error();
                if (err != 0)
                    throw new Win32Exception(err, "SeSystemEnvironmentPrivilege was not assigned");
            }
            finally
            {
                CloseHandle(token);
            }
            _privEnabled = true;
        }

        public static byte[] ReadVar(string name)
        {
            int size = 16384;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                byte[] buf = new byte[size];
                uint n = GetFirmwareEnvironmentVariable(name, EfiGlobalGuid, buf, (uint)buf.Length);
                if (n > 0)
                {
                    byte[] result = new byte[n];
                    Array.Copy(buf, result, (int)n);
                    return result;
                }
                int err = Marshal.GetLastWin32Error();
                if (err == EfiErrorNotFound) return null;
                if (err == ErrorInsufficientBuffer)
                {
                    if (n > (uint)size && n < 1024 * 1024) { size = (int)n; continue; }
                    size = 65536;
                    continue;
                }
                throw new Win32Exception(err, "GetFirmwareEnvironmentVariable(" + name + ") failed");
            }
            throw new InvalidOperationException("Could not read UEFI variable " + name);
        }

        public static void WriteVar(string name, byte[] data)
        {
            if (data != null && data.Length == 0) data = null;
            uint size = data == null ? 0u : (uint)data.Length;
            if (!SetFirmwareEnvironmentVariableEx(name, EfiGlobalGuid, data, size, AttrNvBsRt))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetFirmwareEnvironmentVariableEx(" + name + ") failed");
        }

        public static void DeleteVar(string name)
        {
            WriteVar(name, new byte[0]);
        }

        public static BootEntry ParseEntry(int slot, byte[] raw)
        {
            if (raw == null || raw.Length < 6) throw new InvalidOperationException("Malformed Boot entry");
            uint attrs = BitConverter.ToUInt32(raw, 0);
            int fplLen = BitConverter.ToUInt16(raw, 4);
            int pos = 6;
            var sb = new StringBuilder();
            while (pos + 2 <= raw.Length)
            {
                char ch = (char)(raw[pos] | (raw[pos + 1] << 8));
                pos += 2;
                if (ch == '\0') break;
                sb.Append(ch);
            }
            if (fplLen < 0 || pos + fplLen > raw.Length) throw new InvalidOperationException("Malformed Boot entry file path");
            byte[] fpl = new byte[fplLen];
            Array.Copy(raw, pos, fpl, 0, fplLen);
            return new BootEntry { Slot = slot, Attributes = attrs, Description = sb.ToString(), FilePathList = fpl, Raw = raw };
        }

        public static byte[] ExtractHdNode(byte[] fpl)
        {
            if (fpl == null) throw new InvalidOperationException("No file path list");
            int pos = 0;
            while (pos + 4 <= fpl.Length)
            {
                byte type = fpl[pos];
                byte sub = fpl[pos + 1];
                int length = BitConverter.ToUInt16(fpl, pos + 2);
                if (length < 4 || pos + length > fpl.Length) break;
                if (type == 0x04 && sub == 0x01 && length == 42)
                {
                    byte[] node = new byte[42];
                    Array.Copy(fpl, pos, node, 0, 42);
                    return node;
                }
                if (type == 0x7F && sub == 0xFF) break;
                pos += length;
            }
            throw new InvalidOperationException("GPT HD Media Device Path not found");
        }

        public static byte[] BuildLoadOption(byte[] hdNode, string description, string efiPath)
        {
            byte[] path = Encoding.Unicode.GetBytes(efiPath + "\0");
            int fileNodeLen = 4 + path.Length;
            if (fileNodeLen > 0xFFFF) throw new InvalidOperationException("EFI path too long");
            byte[] fileNode = new byte[fileNodeLen];
            fileNode[0] = 0x04;
            fileNode[1] = 0x04;
            fileNode[2] = (byte)(fileNodeLen & 0xFF);
            fileNode[3] = (byte)((fileNodeLen >> 8) & 0xFF);
            Array.Copy(path, 0, fileNode, 4, path.Length);
            byte[] endNode = new byte[] { 0x7F, 0xFF, 0x04, 0x00 };
            byte[] fpl = new byte[hdNode.Length + fileNode.Length + endNode.Length];
            Array.Copy(hdNode, 0, fpl, 0, hdNode.Length);
            Array.Copy(fileNode, 0, fpl, hdNode.Length, fileNode.Length);
            Array.Copy(endNode, 0, fpl, hdNode.Length + fileNode.Length, endNode.Length);
            byte[] desc = Encoding.Unicode.GetBytes(description + "\0");
            byte[] result = new byte[6 + desc.Length + fpl.Length];
            Array.Copy(BitConverter.GetBytes(LoadOptionActive), 0, result, 0, 4);
            Array.Copy(BitConverter.GetBytes((ushort)fpl.Length), 0, result, 4, 2);
            Array.Copy(desc, 0, result, 6, desc.Length);
            Array.Copy(fpl, 0, result, 6 + desc.Length, fpl.Length);
            return result;
        }

        public static List<BootEntry> ReadEntries()
        {
            var list = new List<BootEntry>();
            for (int i = 0; i < 0x100; i++)
            {
                byte[] raw;
                try { raw = ReadVar("Boot" + i.ToString("X4")); }
                catch { continue; }
                if (raw == null) continue;
                try { list.Add(ParseEntry(i, raw)); }
                catch { }
            }
            return list;
        }

        public static BootEntry FindEntry(string desc, bool prefix)
        {
            foreach (var e in ReadEntries())
            {
                if (string.IsNullOrEmpty(e.Description)) continue;
                if (prefix)
                {
                    if (e.Description.StartsWith(desc, StringComparison.OrdinalIgnoreCase)) return e;
                }
                else
                {
                    if (string.Equals(e.Description, desc, StringComparison.OrdinalIgnoreCase)) return e;
                }
            }
            return null;
        }

        public static BootEntry FindWindowsEntry()
        {
            return FindEntry(AppPaths.WindowsEntryDesc, true);
        }

        public static BootEntry FindOldEntry()
        {
            return FindEntry(AppPaths.OldEntryDesc, true);
        }

        public static int FindWindowsSlot()
        {
            var e = FindWindowsEntry();
            return e == null ? -1 : e.Slot;
        }

        public static int FindOldSlot()
        {
            var e = FindOldEntry();
            return e == null ? -1 : e.Slot;
        }

        public static bool EnsureOldEntry(out int slot, out bool created)
        {
            var existing = FindOldEntry();
            if (existing != null)
            {
                slot = existing.Slot;
                created = false;
                return true;
            }
            var win = FindWindowsEntry();
            if (win == null)
                throw new InvalidOperationException("Windows Boot Manager firmware entry not found");
            byte[] hdNode = ExtractHdNode(win.FilePathList);
            int free = -1;
            for (int i = 0; i < 0x100; i++)
            {
                if (ReadVar("Boot" + i.ToString("X4")) == null) { free = i; break; }
            }
            if (free < 0) throw new InvalidOperationException("No free BootXXXX slot found");
            byte[] opt = BuildLoadOption(hdNode, AppPaths.OldEntryDesc, AppPaths.OldEntryPath);
            WriteVar("Boot" + free.ToString("X4"), opt);
            byte[] verify = ReadVar("Boot" + free.ToString("X4"));
            if (verify == null || verify.Length != opt.Length)
                throw new InvalidOperationException("Boot entry readback failed");
            slot = free;
            created = true;
            return true;
        }

        public static void SetBootNext(int slot)
        {
            if (slot < 0 || slot > 0xFFFF) throw new ArgumentOutOfRangeException("slot");
            WriteVar("BootNext", new byte[] { (byte)(slot & 0xFF), (byte)((slot >> 8) & 0xFF) });
            byte[] readback = ReadVar("BootNext");
            if (readback == null || readback.Length != 2 || BitConverter.ToUInt16(readback, 0) != slot)
                throw new InvalidOperationException("BootNext readback failed");
        }

        public static void ClearBootNext()
        {
            DeleteVar("BootNext");
        }

        public static void DeleteBootEntry(int slot)
        {
            if (slot < 0 || slot > 0xFFFF) throw new ArgumentOutOfRangeException("slot");
            DeleteVar("Boot" + slot.ToString("X4"));
        }

        public static void ArmWindowsFallback()
        {
            int slot = FindWindowsSlot();
            if (slot >= 0) SetBootNext(slot);
            else ClearBootNext();
        }

        public static int[] ReadBootOrder()
        {
            byte[] raw = ReadVar("BootOrder");
            if (raw == null) return new int[0];
            int count = raw.Length / 2;
            int[] order = new int[count];
            for (int i = 0; i < count; i++) order[i] = BitConverter.ToUInt16(raw, i * 2);
            return order;
        }

        public static void WriteBootOrder(int[] order)
        {
            byte[] raw = new byte[order.Length * 2];
            for (int i = 0; i < order.Length; i++)
            {
                raw[i * 2] = (byte)(order[i] & 0xFF);
                raw[i * 2 + 1] = (byte)((order[i] >> 8) & 0xFF);
            }
            WriteVar("BootOrder", raw);
        }

        public static void RemoveOldBootEntries()
        {
            List<int> slots = new List<int>();
            foreach (var e in ReadEntries())
            {
                if (!string.IsNullOrEmpty(e.Description) &&
                    e.Description.StartsWith(AppPaths.OldEntryDesc, StringComparison.OrdinalIgnoreCase))
                    slots.Add(e.Slot);
            }
            if (slots.Count == 0) return;
            int[] order = ReadBootOrder();
            var kept = new List<int>();
            foreach (int s in order) if (!slots.Contains(s)) kept.Add(s);
            WriteBootOrder(kept.ToArray());
            foreach (int s in slots) DeleteVar("Boot" + s.ToString("X4"));
            byte[] bn = ReadVar("BootNext");
            if (bn != null && bn.Length == 2 && slots.Contains(BitConverter.ToUInt16(bn, 0)))
                ClearBootNext();
        }

        public static bool ProjectBootEntriesPresent()
        {
            for (int i = 0; i < 0x100; i++)
            {
                byte[] raw = null;
                try { raw = ReadVar("Boot" + i.ToString("X4")); }
                catch { continue; }
                if (raw != null && RawContainsProjectMarker(raw)) return true;
            }
            return false;
        }

        public static int RemoveProjectBootEntries()
        {
            int removed = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                List<int> slots = new List<int>();
                for (int i = 0; i < 0x100; i++)
                {
                    byte[] raw = null;
                    try { raw = ReadVar("Boot" + i.ToString("X4")); }
                    catch { continue; }
                    if (raw != null && RawContainsProjectMarker(raw)) slots.Add(i);
                }
                if (slots.Count == 0)
                {
                    if (pass > 0) break;
                    Thread.Sleep(150);
                    continue;
                }
                int[] order = ReadBootOrder();
                var kept = new List<int>();
                foreach (int s in order) if (!slots.Contains(s)) kept.Add(s);
                WriteBootOrder(kept.ToArray());
                foreach (int s in slots)
                {
                    DeleteVar("Boot" + s.ToString("X4"));
                    removed++;
                }
                byte[] bn = ReadVar("BootNext");
                if (bn != null && bn.Length == 2 && slots.Contains(BitConverter.ToUInt16(bn, 0)))
                    ClearBootNext();
                Thread.Sleep(150);
            }
            return removed;
        }

        /// <summary>
        /// Raw BootXXXX deletion alone can be re-created by the firmware from the
        /// BCD firmware application object on the next boot. Ask bcdedit to delete
        /// firmware entries whose description contains CMP30HX as well.
        /// </summary>
        public static int RemoveProjectEntriesWithBcdEdit()
        {
            int removed = 0;
            for (int pass = 0; pass < 3; pass++)
            {
                List<string> guids = FindProjectBcdGuids();
                if (guids.Count == 0) break;
                foreach (string guid in guids)
                {
                    try
                    {
                        int code;
                        RunBcdEdit("/delete " + guid, out code);
                        if (code == 0) removed++;
                    }
                    catch { }
                }
                Thread.Sleep(200);
            }
            return removed;
        }

        public static bool ProjectBcdEntriesPresent()
        {
            return FindProjectBcdGuids().Count > 0;
        }

        private static List<string> FindProjectBcdGuids()
        {
            List<string> result = new List<string>();
            int code;
            string text = RunBcdEdit("/enum firmware", out code);
            if (string.IsNullOrEmpty(text)) return result;
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            List<string> block = new List<string>();
            for (int i = 0; i <= lines.Length; i++)
            {
                string line = i < lines.Length ? lines[i] : "";
                if (line.Trim().Length == 0)
                {
                    InspectBcdBlock(block, result);
                    block.Clear();
                }
                else
                {
                    block.Add(line);
                }
            }
            return result;
        }

        private static void InspectBcdBlock(List<string> block, List<string> result)
        {
            if (block == null || block.Count == 0) return;
            bool hasProject = false;
            string firstGuid = null;
            foreach (string line in block)
            {
                if (line.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0) hasProject = true;
                if (firstGuid == null)
                {
                    int start = line.IndexOf('{');
                    int end = start >= 0 ? line.IndexOf('}', start + 1) : -1;
                    if (start >= 0 && end > start + 1)
                    {
                        string g = line.Substring(start, end - start + 1);
                        Guid parsed;
                        if (Guid.TryParse(g, out parsed)) firstGuid = g;
                    }
                }
            }
            if (!hasProject || firstGuid == null) return;
            if (!result.Contains(firstGuid)) result.Add(firstGuid);
        }

        private static string RunBcdEdit(string args, out int exitCode)
        {
            exitCode = -1;
            string exe = Path.Combine(Environment.SystemDirectory, "bcdedit.exe");
            if (!File.Exists(exe)) return "";
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exe;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = false;
            using (Process p = Process.Start(psi))
            {
                if (p == null) return "";
                byte[] bytes;
                using (MemoryStream ms = new MemoryStream())
                {
                    p.StandardOutput.BaseStream.CopyTo(ms);
                    bytes = ms.ToArray();
                }
                if (!p.WaitForExit(30000))
                {
                    try { p.Kill(); } catch { }
                    return "";
                }
                exitCode = p.ExitCode;
                if (bytes.Length >= 2 && bytes[1] == 0)
                    return Encoding.Unicode.GetString(bytes);
                return Encoding.Default.GetString(bytes);
            }
        }

        private static bool RawContainsProjectMarker(byte[] raw)
        {
            if (raw == null || raw.Length < 2) return false;
            try
            {
                int even = raw.Length & ~1;
                string text = Encoding.Unicode.GetString(raw, 0, even);
                if (text.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            catch { }
            try
            {
                string text = Encoding.ASCII.GetString(raw);
                if (text.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            catch { }
            return false;
        }
    }
}
