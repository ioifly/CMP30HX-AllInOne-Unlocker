using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal sealed class NvVbiosImage
    {
        public bool Success;
        public byte[] Image;
        public uint DeviceId;
        public uint SubsystemId;
        public uint BusId;
        public bool Truncated;
        public string Error = "";
    }

    /// <summary>
    /// Reads the VBIOS image the NVIDIA driver is currently running through
    /// NvAPI_GPU_GetVbiosImage. The DLL is loaded from System32 only.
    /// </summary>
    internal static class NvApiVbios
    {
        private const uint FnInitialize = 0x0150E828;
        private const uint FnUnload = 0xD22BDD7E;
        private const uint FnGetErrorMessage = 0x6C2D048C;
        private const uint FnEnumPhysicalGpus = 0xE5AC921F;
        private const uint FnGetBusId = 0x1BE0B8E5;
        private const uint FnGetPciIdentifiers = 0x2DDFB66E;
        private const uint FnGetVbiosImage = 0xFC13EE11;
        private const uint ImageVersionV2 = 0x00020010;
        private const uint ImageVersionV1 = 0x00010010;
        private const uint ImageMaxSize = 0xFA000;
        private const int MaxGpus = 64;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string procName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr QueryInterfaceFn(uint id);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int InitializeFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int UnloadFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int EnumPhysicalGpusFn([Out] IntPtr[] handles, out uint count);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetBusIdFn(IntPtr handle, out uint busId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetPciIdsFn(IntPtr handle, out uint deviceId, out uint subsystemId, out uint revisionId, out uint extDeviceId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetErrorMessageFn(int status, IntPtr buffer);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetVbiosImageFn(IntPtr handle, ref NvGpuVbiosImage request);

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuVbiosImage
        {
            public uint Version;
            public uint Size;
            public IntPtr Buffer;
        }

        private static T Resolve<T>(QueryInterfaceFn query, uint id, string name) where T : class
        {
            IntPtr ptr = query(id);
            if (ptr == IntPtr.Zero)
                throw new InvalidOperationException("NvAPI_" + name + " 不可用（当前驱动未实现该接口）。");
            return (T)(object)Marshal.GetDelegateForFunctionPointer(ptr, typeof(T));
        }

        private static string ErrorText(GetErrorMessageFn getError, int status)
        {
            try
            {
                IntPtr buffer = Marshal.AllocHGlobal(64);
                try
                {
                    Marshal.WriteByte(buffer, 0);
                    if (getError != null && getError(status, buffer) == 0)
                    {
                        string text = Marshal.PtrToStringAnsi(buffer);
                        if (!string.IsNullOrEmpty(text)) return text + " (" + status + ")";
                    }
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            catch { }
            return "NvAPI status " + status;
        }

        public static NvVbiosImage Read()
        {
            NvVbiosImage result = new NvVbiosImage();
            if (IntPtr.Size != 8)
            {
                result.Error = "当前进程不是 64 位，无法调用 System32\\nvapi64.dll。";
                return result;
            }

            string nvapiPath = Path.Combine(Environment.SystemDirectory, "nvapi64.dll");
            if (!File.Exists(nvapiPath))
            {
                result.Error = "找不到 " + nvapiPath + "；请确认 NVIDIA 驱动已正确安装。";
                return result;
            }

            IntPtr module = LoadLibrary(nvapiPath);
            if (module == IntPtr.Zero)
            {
                result.Error = "无法加载 NVIDIA NVAPI（错误 " + Marshal.GetLastWin32Error() + "）。";
                return result;
            }

            QueryInterfaceFn query = null;
            try
            {
                IntPtr qi = GetProcAddress(module, "nvapi_QueryInterface");
                if (qi == IntPtr.Zero)
                {
                    result.Error = "NVAPI 缺少 nvapi_QueryInterface 导出。";
                    return result;
                }
                query = (QueryInterfaceFn)Marshal.GetDelegateForFunctionPointer(qi, typeof(QueryInterfaceFn));

                GetErrorMessageFn getError = Resolve<GetErrorMessageFn>(query, FnGetErrorMessage, "GetErrorMessage");
                InitializeFn init = Resolve<InitializeFn>(query, FnInitialize, "Initialize");
                int status = init();
                if (status != 0)
                {
                    result.Error = "NvAPI_Initialize 失败: " + ErrorText(getError, status);
                    return result;
                }

                try
                {
                    EnumPhysicalGpusFn enumGpus = Resolve<EnumPhysicalGpusFn>(query, FnEnumPhysicalGpus, "EnumPhysicalGPUs");
                    IntPtr[] handles = new IntPtr[MaxGpus];
                    uint count;
                    status = enumGpus(handles, out count);
                    if (status != 0)
                    {
                        result.Error = "NvAPI_EnumPhysicalGPUs 失败: " + ErrorText(getError, status);
                        return result;
                    }
                    if (count == 0)
                    {
                        result.Error = "NVAPI 未枚举到任何 NVIDIA 物理 GPU。";
                        return result;
                    }

                    GetPciIdsFn getPci = Resolve<GetPciIdsFn>(query, FnGetPciIdentifiers, "GPU_GetPCIIdentifiers");
                    GetVbiosImageFn getImage = Resolve<GetVbiosImageFn>(query, FnGetVbiosImage, "GPU_GetVbiosImage");
                    GetBusIdFn getBus = null;
                    try { getBus = Resolve<GetBusIdFn>(query, FnGetBusId, "GPU_GetBusId"); }
                    catch { }

                    IntPtr target = IntPtr.Zero;
                    uint targetDevice = 0;
                    uint targetSub = 0;
                    uint targetBus = 0;
                    bool foundOurCard = false;
                    for (int i = 0; i < count && i < handles.Length; i++)
                    {
                        uint dev, sub, rev, ext;
                        if (getPci(handles[i], out dev, out sub, out rev, out ext) != 0) continue;
                        if ((dev & 0xFFFF) != 0x10de || ((dev >> 16) & 0xFFFF) != 0x2189) continue;
                        if (!foundOurCard)
                        {
                            target = handles[i];
                            targetDevice = dev;
                            targetSub = sub;
                            if (getBus != null)
                            {
                                uint bus;
                                if (getBus(handles[i], out bus) == 0) targetBus = bus;
                            }
                            foundOurCard = true;
                        }
                    }
                    if (!foundOurCard)
                    {
                        result.Error = "NVAPI 中未找到 CMP 30HX（10DE:2189）物理 GPU。";
                        return result;
                    }

                    uint[] versions = new uint[] { ImageVersionV2, ImageVersionV1 };
                    uint[] sizes = new uint[] { ImageMaxSize, 0x200000, 0x100000, 0x80000, 0x40000, 0x20000 };
                    int lastStatus = 0;
                    for (int vi = 0; vi < versions.Length && result.Image == null; vi++)
                    {
                        for (int si = 0; si < sizes.Length; si++)
                        {
                            uint size = sizes[si];
                            IntPtr buffer = Marshal.AllocHGlobal((int)size);
                            try
                            {
                                NvGpuVbiosImage req = new NvGpuVbiosImage();
                                req.Version = versions[vi];
                                req.Size = size;
                                req.Buffer = buffer;
                                status = getImage(target, ref req);
                                lastStatus = status;
                                if (status != 0)
                                {
                                    if (status == -3) { vi = versions.Length; break; }
                                    continue;
                                }
                                if (req.Size == 0 || req.Size > size)
                                {
                                    result.Error = "NvAPI_GPU_GetVbiosImage 返回了无效的大小: " + req.Size;
                                    return result;
                                }
                                byte[] image = new byte[req.Size];
                                Marshal.Copy(buffer, image, 0, image.Length);
                                result.Image = image;
                                result.Success = true;
                                result.DeviceId = targetDevice;
                                result.SubsystemId = targetSub;
                                result.BusId = targetBus;
                                result.Truncated = (req.Size == size && (size == ImageMaxSize || size > ImageMaxSize));
                                break;
                            }
                            finally { Marshal.FreeHGlobal(buffer); }
                        }
                    }

                    if (result.Image == null)
                    {
                        result.Error = "NvAPI_GPU_GetVbiosImage 失败: " + ErrorText(getError, lastStatus);
                        return result;
                    }
                    return result;
                }
                finally
                {
                    try
                    {
                        UnloadFn unload = Resolve<UnloadFn>(query, FnUnload, "Unload");
                        unload();
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                return result;
            }
        }
    }
}
