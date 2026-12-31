using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace Cmp30HxAllInOne
{
    /// <summary>
    /// GPU-Z is embedded in the single-file assets zip. The old deployment
    /// placed it in the installation directory; for the GPU-Z VBIOS source
    /// option it must also be available when no system deployment exists
    /// (for example in USB-only mode), so extract it to TEMP on demand.
    /// </summary>
    internal static class GpuZTool
    {
        private static readonly object Sync = new object();

        public static string EnsureExecutable()
        {
            lock (Sync)
            {
                string dir = Path.Combine(Path.GetTempPath(), "CMP30HX-Unlocker-GPUZ");
                Directory.CreateDirectory(dir);
                string dest = Path.Combine(dir, "GPU-Z.exe");
                string tmp = dest + ".new";
                using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(AppPaths.AssetResource))
                {
                    if (resource == null)
                        throw new InvalidOperationException("内嵌资源 " + AppPaths.AssetResource + " 不存在。");
                    using (ZipArchive zip = new ZipArchive(resource, ZipArchiveMode.Read))
                    {
                        ZipArchiveEntry entry = null;
                        foreach (ZipArchiveEntry e in zip.Entries)
                        {
                            string name = e.FullName.Replace('\\', '/').TrimStart('/');
                            if (string.Equals(name, "tools/GPU-Z.exe", StringComparison.OrdinalIgnoreCase))
                            {
                                entry = e;
                                break;
                            }
                        }
                        if (entry == null)
                            throw new FileNotFoundException("内嵌资源中缺少 tools/GPU-Z.exe。");
                        if (File.Exists(dest) && new FileInfo(dest).Length == entry.Length)
                            return dest;
                        if (File.Exists(tmp)) File.Delete(tmp);
                        using (Stream input = entry.Open())
                        using (FileStream output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
                        {
                            input.CopyTo(output);
                        }
                        if (File.Exists(dest)) File.Delete(dest);
                        File.Move(tmp, dest);
                        return dest;
                    }
                }
            }
        }
    }
}
