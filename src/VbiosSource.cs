using System;
using System.IO;

namespace Cmp30HxAllInOne
{
    internal sealed class VbiosSourceImage
    {
        public byte[] RawImage;
        public string Source = "nvapi";
        public string SourceLabel = "NVAPI";
        public string FilePath = "";
        public string RawSha256 = "";
        public uint BusId;
        public string Description = "";
    }

    internal sealed class VbiosFileCheck
    {
        public bool Success;
        public string Error = "";
        public int RawLength;
        public string RawSha256 = "";
        public string NormalizeDetail = "";
        public string FwsecDetail = "";
        public string OverrideSha256 = "";
        public string Summary = "";
    }

    /// <summary>
    /// Resolves the VBIOS input for a build. The default path uses the running
    /// driver image through NVAPI; GPU-Z export mode uses the .rom file saved
    /// by the built-in GPU-Z instead. Both paths then go through the same
    /// Option ROM / PADCTL / FWSEC validation and display override rebuild.
    /// </summary>
    internal static class VbiosSource
    {
        public static VbiosSourceImage Load(InstallOptions opt)
        {
            if (opt != null && !string.IsNullOrEmpty(opt.VbiosFilePath))
            {
                string path = opt.VbiosFilePath;
                if (!File.Exists(path))
                    throw new FileNotFoundException("找不到 VBIOS 文件: " + path, path);
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length == 0)
                    throw new InvalidDataException("VBIOS 文件为空: " + path);
                VbiosSourceImage fileImage = new VbiosSourceImage();
                fileImage.RawImage = bytes;
                fileImage.Source = "gpuz-file";
                fileImage.SourceLabel = "GPU-Z 导出文件";
                fileImage.FilePath = path;
                fileImage.RawSha256 = VbiosTools.Sha256Hex(bytes);
                fileImage.Description = "GPU-Z 导出文件 path=" + path + ", bytes=" + bytes.Length +
                                        ", sha256=" + fileImage.RawSha256;
                return fileImage;
            }

            NvVbiosImage nv = NvApiVbios.Read();
            if (!nv.Success)
                throw new InvalidOperationException("无法从当前显卡提取 VBIOS（需要驱动提供 NvAPI_GPU_GetVbiosImage）：" + nv.Error);
            if (nv.Truncated)
                throw new InvalidOperationException("NVAPI 返回的 VBIOS 镜像可能被截断，已中止。");
            VbiosSourceImage image = new VbiosSourceImage();
            image.RawImage = nv.Image;
            image.Source = "nvapi";
            image.SourceLabel = "NVAPI";
            image.RawSha256 = VbiosTools.Sha256Hex(nv.Image);
            image.BusId = nv.BusId;
            image.Description = "NVAPI running image=" + nv.Image.Length + " B, sha256=" + image.RawSha256 +
                                ", device=10DE:2189, bus=" + nv.BusId;
            return image;
        }

        public static VbiosFileCheck CheckFile(string path)
        {
            VbiosFileCheck result = new VbiosFileCheck();
            try
            {
                if (string.IsNullOrEmpty(path)) throw new ArgumentException("未选择 VBIOS 文件。");
                if (!File.Exists(path)) throw new FileNotFoundException("找不到 VBIOS 文件: " + path, path);
                byte[] raw = File.ReadAllBytes(path);
                if (raw.Length == 0) throw new InvalidDataException("VBIOS 文件为空: " + path);
                result.RawLength = raw.Length;
                result.RawSha256 = VbiosTools.Sha256Hex(raw);
                string normalizeDetail;
                byte[] optionRom = VbiosTools.NormalizeOptionRom(raw, out normalizeDetail);
                result.NormalizeDetail = normalizeDetail;
                FwsecInfo fwsec = VbiosTools.ExtractFwsec(optionRom);
                result.FwsecDetail = fwsec.Details;
                if (!fwsec.ExpectedMetadata)
                    throw new InvalidDataException("FWSEC 元数据与当前显示 EFI 不兼容：" + fwsec.Details);
                VbiosBuildInfo build = VbiosTools.BuildDisplayOverride(optionRom);
                result.OverrideSha256 = build.OutputSha256;
                result.Success = true;
                result.Summary = normalizeDetail + " ; " + fwsec.Details +
                                 " ; display override=" + build.OutputSha256;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }
            return result;
        }
    }
}
