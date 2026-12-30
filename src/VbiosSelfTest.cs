using System;
using System.IO;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal static class VbiosSelfTest
    {
        public static int Run(string outDir, string inputFile)
        {
            StringBuilder log = new StringBuilder();
            string temp = null;
            try
            {
                if (string.IsNullOrEmpty(outDir))
                    outDir = Path.Combine(Environment.CurrentDirectory, "vbios-selftest");
                Directory.CreateDirectory(outDir);
                log.AppendLine("CMP30HX VBIOS self-test " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                byte[] raw;
                if (!string.IsNullOrEmpty(inputFile))
                {
                    log.AppendLine("source=file " + inputFile);
                    raw = File.ReadAllBytes(inputFile);
                }
                else
                {
                    NvVbiosImage nv = NvApiVbios.Read();
                    log.AppendLine("nvapi.Success=" + nv.Success + " error=" + nv.Error);
                    if (!nv.Success)
                        throw new InvalidOperationException(nv.Error);
                    log.AppendLine("nvapi.DeviceId=0x" + nv.DeviceId.ToString("X8") +
                                   " Subsystem=0x" + nv.SubsystemId.ToString("X8") +
                                   " Bus=" + nv.BusId + " Truncated=" + nv.Truncated);
                    raw = nv.Image;
                }
                log.AppendLine("raw.len=" + raw.Length + " sha256=" + VbiosTools.Sha256Hex(raw));
                File.WriteAllBytes(Path.Combine(outDir, "running-image.bin"), raw);

                string normalizeDetail;
                byte[] optionRom = VbiosTools.NormalizeOptionRom(raw, out normalizeDetail);
                log.AppendLine("normalize: " + normalizeDetail);
                log.AppendLine("optionRom.len=" + optionRom.Length + " sha256=" + VbiosTools.Sha256Hex(optionRom));
                File.WriteAllBytes(Path.Combine(outDir, "option-rom-input.bin"), optionRom);

                VbiosBuildInfo build = VbiosTools.BuildDisplayOverride(optionRom);
                log.AppendLine("build: " + build.Details);
                log.AppendLine("build.AlreadyPatched=" + build.AlreadyPatched +
                               " oldSites=" + build.OldPadctlSites + " alreadySites=" + build.AlreadyPatchedPadctlSites);
                log.AppendLine("build matches known override=" +
                               string.Equals(build.OutputSha256, VbiosTools.KnownDisplayOverrideSha256, StringComparison.OrdinalIgnoreCase));
                File.WriteAllBytes(Path.Combine(outDir, "display-override-built.rom"), build.Output);

                FwsecInfo fw = VbiosTools.ExtractFwsec(optionRom);
                log.AppendLine("fwsec: " + fw.Details);
                log.AppendLine("fwsec.ExpectedMetadata=" + fw.ExpectedMetadata);
                File.WriteAllBytes(Path.Combine(outDir, "fwsec-prod.bin"), fw.Prod);
                if (!fw.ExpectedMetadata)
                    throw new InvalidDataException("FWSEC 元数据与显示 EFI 预期不匹配");

                temp = Path.Combine(Path.GetTempPath(), "CMP30HX-vbios-selftest-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temp);
                Installer.ExtractAssets(temp);
                byte[] efi = File.ReadAllBytes(Path.Combine(temp, "display", "BOOTX64.EFI"));
                string efiDetail;
                byte[] patched = VbiosTools.PatchDisplayEfiFwsec(efi, fw.Prod, out efiDetail);
                log.AppendLine("efi: " + efiDetail);
                log.AppendLine("efi.orig.sha256=" + VbiosTools.Sha256Hex(efi));
                log.AppendLine("efi.patched.sha256=" + VbiosTools.Sha256Hex(patched));
                File.WriteAllBytes(Path.Combine(outDir, "BOOTX64-patched.EFI"), patched);
                log.AppendLine("OK");
                File.WriteAllText(Path.Combine(outDir, "vbios-selftest.txt"), log.ToString(), new UTF8Encoding(false));
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    log.AppendLine("ERROR: " + ex.ToString());
                    if (!string.IsNullOrEmpty(outDir))
                    {
                        Directory.CreateDirectory(outDir);
                        File.WriteAllText(Path.Combine(outDir, "vbios-selftest.txt"), log.ToString(), new UTF8Encoding(false));
                    }
                }
                catch { }
                return 1;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temp))
                {
                    try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
                }
            }
        }
    }
}
