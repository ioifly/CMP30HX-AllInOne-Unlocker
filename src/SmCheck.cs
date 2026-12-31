using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Cmp30HxAllInOne
{
    internal sealed class SmCheckResult
    {
        public bool Success;
        public int CudaSmCount = -1;
        public int EfiSmCount = -1;
        public int TargetSmCount = 24;
        public int DisabledTpcCount = -1;
        public int DisabledSmFromLog = -1;
        public string DisabledMaskText = "";
        public bool TpcUnlockActive;
        public bool TpcStateKnown;
        public string Error = "";
        public string Summary = "";
    }

    /// <summary>
    /// Read-only preflight check for the 24 SM TPC unlock:
    ///   1. query the CMP 30HX SM count through the installed CUDA driver;
    ///   2. read the most recent EFI logs for the fused-off TPC mask.
    /// It never writes to the GPU.
    /// </summary>
    internal static class SmCheck
    {
        private const int CuDeviceAttributeMultiprocessorCount = 16;
        private const int TargetSmCount = 24;

        private static readonly Regex EfiSms = new Regex(
            @"FUSE_SHADOWS[^\r\n]*\bsms=(\d+)", RegexOptions.CultureInvariant);
        private static readonly Regex EfiTpc = new Regex(
            @"FUSE_FEATURES[^\r\n]*\btpc=(true|false)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex TpcMask = new Regex(
            @"TPC-UNLOCK:\s*GPC(\d+)\s+detected disabled TPC mask=0x([0-9A-Fa-f]+)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex TpcUnlockPost = new Regex(
            @"TPC-UNLOCK:\s*POST", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport("kernel32.dll")]
        private static extern bool FreeLibrary(IntPtr hModule);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CuInitFn(uint flags);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CuDeviceGetCountFn(out int count);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CuDeviceGetFn(out int device, int ordinal);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CuDeviceGetNameFn(IntPtr name, int length, int device);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CuDeviceGetAttributeFn(out int value, int attribute, int device);

        private static T Resolve<T>(IntPtr module, string name) where T : class
        {
            IntPtr ptr = GetProcAddress(module, name);
            if (ptr == IntPtr.Zero) return null;
            return (T)(object)Marshal.GetDelegateForFunctionPointer(ptr, typeof(T));
        }

        private static bool TryReadCuda(out int smCount, out string error)
        {
            smCount = -1;
            error = "";
            if (IntPtr.Size != 8)
            {
                error = "当前进程不是 64 位";
                return false;
            }

            string path = Path.Combine(Environment.SystemDirectory, "nvcuda.dll");
            if (!File.Exists(path))
            {
                error = "找不到 nvcuda.dll";
                return false;
            }

            IntPtr module = LoadLibrary(path);
            if (module == IntPtr.Zero)
            {
                error = "无法加载 nvcuda.dll（Win32 错误 " + Marshal.GetLastWin32Error() + "）";
                return false;
            }

            try
            {
                CuInitFn init = Resolve<CuInitFn>(module, "cuInit");
                CuDeviceGetCountFn getCount = Resolve<CuDeviceGetCountFn>(module, "cuDeviceGetCount");
                CuDeviceGetFn getDevice = Resolve<CuDeviceGetFn>(module, "cuDeviceGet");
                CuDeviceGetNameFn getName = Resolve<CuDeviceGetNameFn>(module, "cuDeviceGetName");
                CuDeviceGetAttributeFn getAttribute = Resolve<CuDeviceGetAttributeFn>(module, "cuDeviceGetAttribute");
                if (init == null || getCount == null || getDevice == null || getName == null || getAttribute == null)
                {
                    error = "nvcuda.dll 缺少必要的 CUDA Driver API 导出";
                    return false;
                }

                int status = init(0);
                if (status != 0)
                {
                    error = "cuInit 失败（CUDA 状态 " + status + "）";
                    return false;
                }

                int count;
                status = getCount(out count);
                if (status != 0)
                {
                    error = "cuDeviceGetCount 失败（CUDA 状态 " + status + "）";
                    return false;
                }
                if (count <= 0)
                {
                    error = "CUDA 未枚举到任何 NVIDIA GPU";
                    return false;
                }

                int target = -1;
                int first = -1;
                string firstName = "";
                for (int i = 0; i < count; i++)
                {
                    int device;
                    status = getDevice(out device, i);
                    if (status != 0) continue;
                    string name = "";
                    IntPtr buffer = Marshal.AllocHGlobal(256);
                    try
                    {
                        for (int j = 0; j < 256; j++) Marshal.WriteByte(buffer, j, 0);
                        status = getName(buffer, 256, device);
                        if (status == 0) name = Marshal.PtrToStringAnsi(buffer) ?? "";
                    }
                    finally { Marshal.FreeHGlobal(buffer); }
                    if (first < 0)
                    {
                        first = device;
                        firstName = name;
                    }
                    if (name.IndexOf("CMP 30HX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("CMP30HX", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        target = device;
                        break;
                    }
                }
                if (target < 0)
                {
                    if (count == 1)
                    {
                        target = first;
                    }
                    else
                    {
                        error = "找到 " + count + " 个 CUDA 设备，但未找到 CMP 30HX" +
                            (firstName == "" ? "" : "（首个设备: " + firstName + "）");
                        return false;
                    }
                }

                int value;
                status = getAttribute(out value, CuDeviceAttributeMultiprocessorCount, target);
                if (status != 0 || value < 0)
                {
                    error = "cuDeviceGetAttribute(MULTIPROCESSOR_COUNT) 失败（CUDA 状态 " + status + "）";
                    return false;
                }
                smCount = value;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                try { FreeLibrary(module); } catch { }
            }
        }

        private static int PopCount(uint value)
        {
            int count = 0;
            while (value != 0)
            {
                value &= (value - 1);
                count++;
            }
            return count;
        }

        private static void ParseEfiLogs(string espRoot, SmCheckResult result)
        {
            if (string.IsNullOrEmpty(espRoot)) return;
            try
            {
                if (!Directory.Exists(espRoot)) return;

                string logsDir = Path.Combine(espRoot.TrimEnd('\\'), "EFI", "40HX", "LOGS");
                if (Directory.Exists(logsDir))
                {
                    string latest = null;
                    DateTime latestTime = DateTime.MinValue;
                    foreach (string file in Directory.GetFiles(logsDir, "L*.LOG"))
                    {
                        try
                        {
                            DateTime time = File.GetLastWriteTimeUtc(file);
                            if (latest == null || time > latestTime || (time == latestTime && string.Compare(file, latest, StringComparison.OrdinalIgnoreCase) > 0))
                            {
                                latest = file;
                                latestTime = time;
                            }
                        }
                        catch { }
                    }
                    if (latest != null)
                    {
                        string text = File.ReadAllText(latest);
                        Match sms = EfiSms.Match(text);
                        int parsed;
                        if (sms.Success && int.TryParse(sms.Groups[1].Value, out parsed)) result.EfiSmCount = parsed;
                        Match tpc = EfiTpc.Match(text);
                        if (tpc.Success)
                        {
                            result.TpcStateKnown = true;
                            if (tpc.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase))
                                result.TpcUnlockActive = true;
                        }
                    }
                }

                string loader = Path.Combine(espRoot.TrimEnd('\\'), "loader.log");
                if (File.Exists(loader))
                {
                    string text = File.ReadAllText(loader);
                    if (text.IndexOf("TPC-UNLOCK:", StringComparison.OrdinalIgnoreCase) >= 0)
                        result.TpcStateKnown = true;
                    if (TpcUnlockPost.IsMatch(text)) result.TpcUnlockActive = true;
                    HashSet<int> seenGpc = new HashSet<int>();
                    List<string> parts = new List<string>();
                    int disabledTpc = 0;
                    foreach (Match match in TpcMask.Matches(text))
                    {
                        int gpc;
                        uint mask;
                        if (!int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out gpc))
                            continue;
                        if (!uint.TryParse(match.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out mask))
                            continue;
                        if (!seenGpc.Add(gpc)) continue;
                        int bits = PopCount(mask);
                        disabledTpc += bits;
                        parts.Add("GPC" + gpc + " mask=0x" + match.Groups[2].Value +
                                  "（" + bits + " 个 TPC，" + (bits * 2) + " 个 SM）");
                    }
                    if (parts.Count > 0)
                    {
                        result.DisabledTpcCount = disabledTpc;
                        result.DisabledSmFromLog = disabledTpc * 2;
                        result.DisabledMaskText = string.Join("；", parts.ToArray());
                    }
                }
            }
            catch
            {
                // Detection is best-effort; the runtime SM count remains the primary result.
            }
        }

        private static string BuildSummary(SmCheckResult result)
        {
            StringBuilder sb = new StringBuilder();
            int observed = result.CudaSmCount >= 0 ? result.CudaSmCount : result.EfiSmCount;

            if (result.CudaSmCount >= 0)
            {
                sb.Append("当前 CUDA 可用 SM 数：").Append(result.CudaSmCount).Append(" / ").Append(TargetSmCount).Append("。");
            }
            else if (result.EfiSmCount >= 0)
            {
                sb.Append("当前无法读取 CUDA SM 数（").Append(result.Error).Append("）；EFI 日志记录 SM 数：")
                  .Append(result.EfiSmCount).Append(" / ").Append(TargetSmCount).Append("。");
            }
            else
            {
                sb.Append("当前无法读取 CUDA SM 数（").Append(result.Error).Append("），也未找到 EFI SM 记录。");
            }
            sb.AppendLine();

            if (observed >= 0)
            {
                if (observed < TargetSmCount)
                {
                    sb.Append("检测结论：检测到 ").Append(TargetSmCount - observed)
                      .Append(" 个被屏蔽/不可用的 SM（当前 ").Append(observed).Append(" SM，目标 ")
                      .Append(TargetSmCount).Append(" SM）；开核后由 EFI 按实际屏蔽掩码执行。");
                }
                else if (observed == TargetSmCount)
                {
                    if (result.DisabledSmFromLog > 0)
                    {
                        sb.Append("检测结论：当前为 ").Append(TargetSmCount)
                          .Append(" SM；最近 EFI 日志检测到 ").Append(result.DisabledSmFromLog)
                          .Append(" 个被屏蔽的 SM，说明该卡有屏蔽核心且当前处于开核状态。");
                    }
                    else if (result.TpcUnlockActive)
                    {
                        sb.Append("检测结论：当前为 ").Append(TargetSmCount)
                          .Append(" SM，本次启动启用了 TPC 开核；但 EFI 日志中没有明确的屏蔽掩码记录，无法确认原本是否还有可解锁的屏蔽核心。");
                    }
                    else if (!result.TpcStateKnown)
                    {
                        sb.Append("检测结论：当前为 ").Append(TargetSmCount)
                          .Append(" SM，但无法读取 EFI 日志，无法确认本次启动是否已启用 TPC 开核；可能该卡原本没有屏蔽核心，也可能当前已被开核。");
                    }
                    else
                    {
                        sb.Append("检测结论：当前为 ").Append(TargetSmCount)
                          .Append(" SM，本次启动未启用 TPC 开核，也未找到屏蔽核心记录；继续选择开核通常不会增加 SM（除非该卡已被其他工具解锁）。");
                    }
                }
                else
                {
                    sb.Append("检测结论：当前报告 ").Append(observed)
                      .Append(" SM，与 30HX 的 ").Append(TargetSmCount).Append(" SM 目标不一致；请确认驱动和设备。");
                }
            }
            else
            {
                sb.Append("检测结论：检测失败，无法确认核心是否被屏蔽。开核仍会由 EFI 按实际屏蔽情况执行。");
            }

            if (result.DisabledTpcCount > 0)
            {
                sb.AppendLine();
                sb.Append("最近 EFI 屏蔽记录：").Append(result.DisabledMaskText).Append("。");
            }
            return sb.ToString();
        }

        public static SmCheckResult Detect(string espRoot)
        {
            SmCheckResult result = new SmCheckResult();
            result.TargetSmCount = TargetSmCount;
            int sm;
            string error;
            if (TryReadCuda(out sm, out error))
            {
                result.CudaSmCount = sm;
                result.Success = true;
            }
            else
            {
                result.Error = error;
            }
            ParseEfiLogs(espRoot, result);
            if (!result.Success && result.EfiSmCount >= 0) result.Success = true;
            result.Summary = BuildSummary(result);
            return result;
        }
    }
}
