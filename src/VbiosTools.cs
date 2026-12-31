using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal sealed class VbiosBuildInfo
    {
        public byte[] Output;
        public string InputSha256 = "";
        public string OptionRomSha256 = "";
        public string OutputSha256 = "";
        public int OldPadctlSites;
        public int AlreadyPatchedPadctlSites;
        public bool AlreadyPatched;
        public string Details = "";
    }

    internal sealed class FwsecDescriptor
    {
        public uint VDesc;
        public uint StoredSize;
        public uint UncompressedSize;
        public uint VirtualEntry;
        public uint InterfaceOffset;
        public uint IMEMPhysBase;
        public uint IMEMLoadSize;
        public uint IMEMVirtBase;
        public uint IMEMSecBase;
        public uint IMEMSecSize;
        public uint DMEMOffset;
        public uint DMEMPhysBase;
        public uint DMEMLoadSize;
        public uint AltIMEMLoadSize;
        public uint AltDMEMLoadSize;
    }

    internal sealed class FwsecInfo
    {
        public byte[] Prod;
        public string ProdSha256 = "";
        public bool ExpectedMetadata;
        public FwsecDescriptor Descriptor;
        public string Details = "";
    }

    internal static class VbiosTools
    {
        public const int RomLength = 0x4FE00;
        public const int FullDumpLength = 0xFFA00;
        public const int MinimumRomLength = 0x4E000;
        public const int FwsecLength = 0x9DF0;
        private const string BaseFwsecPrefixHex = "3ec10000d96003000098990bf912c490";
        public const string BaseFwsecSha256 = "f63a4c7bc41b197962b92855d871a1a1723ef37410582e5579504ed1df00727b";
        public const string KnownStockRomSha256 = "107fab88d5c6f51a345bf0fe9ce7b3941631b43ed4ef80b7a7c5ba3e4b3a6d46";
        public const string KnownDisplayOverrideSha256 = "585ecb871016a4f02d64bb7e16bd32ce2f260115bb197c89af4fdc93ecba24cd";

        private static readonly int[] ChecksumBlocks = new int[] { 0x0, 0xF200, 0x20200, 0x2B800, 0x2B800, 0x4E000 };

        private static readonly int[] TmdsOffsets = new int[]
        {
            0x09F, 0x0A0, 0x0B1, 0x0B8, 0x0D2, 0x0D3, 0x0E4, 0x0EB,
            0x105, 0x106, 0x117, 0x11E, 0x137, 0x138, 0x139, 0x14A,
            0x151, 0x165, 0x166, 0x169, 0x16A
        };

        private static readonly byte[] TmdsValues = new byte[]
        {
            0x05, 0x05, 0x58, 0x00, 0x05, 0x05, 0x48, 0x00,
            0x05, 0x05, 0x38, 0x00, 0x03, 0x05, 0x03, 0x38,
            0x00, 0x0C, 0xF0, 0x42, 0x04
        };

        private static readonly byte[] ProgValues = new byte[]
        {
            0x12, 0x93, 0x00, 0x12, 0x44, 0x01, 0x12, 0x95, 0x01, 0x12, 0x1C, 0x02,
            0x12, 0x88, 0x02, 0x12, 0x2A, 0x03, 0x02, 0x01, 0x00, 0x02, 0x02, 0x00,
            0x02, 0x03, 0x00, 0x02, 0x03, 0x00, 0x02, 0x03, 0x00
        };

        private static readonly byte[] Pstate0 = Hex("07000000ff85022c41a10058021c029600950195416500760249829d00930093c024002b021c4292001c021c02870038042a030e010100014000001c021cc28a00");
        private static readonly byte[] Pstate3 = Hex("0c080302ff85022c010d0257035783f60189138953e204570357c310021c029581ca002b021c82e7011c021c02870038042a834c01030003c00000c1021c825101");
        private static readonly byte[] Pstate6 = Hex("0f0c0402ff85022c010d0257035783f601591b595bd606570357c310021c029581ca002b021c82e7011c021c02870038042a834c01030003c00000c1021c825101");

        private static readonly byte[] DpLevels = Hex(
            "1501021b0b032116042b29061e0103230e042d1e062801043013063501061400021909031f13042924061d0003" +
            "220c042919062600042d10063300060b00020f0603130e041818040e0002120703160f041200031609041700040f" +
            "0022170a331e0f44271266170033210944270e661f0144270866270066");

        public static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static byte[] Hex(string text)
        {
            if ((text.Length & 1) != 0) throw new ArgumentException("Invalid hex string length");
            byte[] result = new byte[text.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                int hi = HexDigit(text[i * 2]);
                int lo = HexDigit(text[i * 2 + 1]);
                result[i] = (byte)((hi << 4) | lo);
            }
            return result;
        }

        private static int HexDigit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            throw new ArgumentException("Invalid hex digit");
        }

        private static ushort U16(byte[] data, int offset)
        {
            CheckRange(data, offset, 2);
            return (ushort)(data[offset] | (data[offset + 1] << 8));
        }

        private static uint U32(byte[] data, int offset)
        {
            CheckRange(data, offset, 4);
            return (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));
        }

        private static void CheckRange(byte[] data, int offset, int length)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (offset < 0 || length < 0 || offset > data.Length - length)
                throw new InvalidDataException("VBIOS 数据越界（offset=0x" + offset.ToString("X") + ", length=" + length + "）");
        }

        private static void Put(byte[] data, int offset, string hex)
        {
            byte[] bytes = Hex(hex);
            CheckRange(data, offset, bytes.Length);
            Buffer.BlockCopy(bytes, 0, data, offset, bytes.Length);
        }

        private static void WriteU32(byte[] data, int offset, uint value)
        {
            CheckRange(data, offset, 4);
            data[offset] = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
            data[offset + 2] = (byte)(value >> 16);
            data[offset + 3] = (byte)(value >> 24);
        }

        private static int IndexOf(byte[] data, byte[] pattern, int start)
        {
            if (pattern.Length == 0) return start;
            for (int i = start; i <= data.Length - pattern.Length; i++)
            {
                if (data[i] != pattern[0]) continue;
                bool ok = true;
                for (int j = 1; j < pattern.Length; j++)
                {
                    if (data[i + j] != pattern[j]) { ok = false; break; }
                }
                if (ok) return i;
            }
            return -1;
        }

        private static void ValidateCmp30HxRom(byte[] rom)
        {
            if (rom.Length != RomLength)
                throw new InvalidDataException("不是 327,168 字节的 CMP 30HX Option ROM。");
            if (rom[0] != 0x55 || rom[1] != 0xAA)
                throw new InvalidDataException("VBIOS 缺少 55 AA Option ROM 头。");
            int pcir = U16(rom, 0x18);
            if (pcir < 0 || pcir + 0x10 > rom.Length ||
                rom[pcir] != 'P' || rom[pcir + 1] != 'C' || rom[pcir + 2] != 'I' || rom[pcir + 3] != 'R')
                throw new InvalidDataException("VBIOS 未找到 PCIR 结构。");
            uint vendor = U16(rom, pcir + 4);
            uint device = U16(rom, pcir + 6);
            if (vendor != 0x10DE || device != 0x2189)
                throw new InvalidDataException("VBIOS PCI ID 不是 10DE:2189（实际为 " +
                    vendor.ToString("X4") + ":" + device.ToString("X4") + "）。");
        }

        private static void ValidateChecksumBlocks(byte[] rom)
        {
            for (int b = 0; b < ChecksumBlocks.Length; b += 2)
            {
                int start = ChecksumBlocks[b];
                int end = ChecksumBlocks[b + 1];
                if (start < 0 || end > rom.Length || start >= end)
                    throw new InvalidDataException("VBIOS 校验和块边界异常。");
                int sum = 0;
                for (int i = start; i < end; i++) sum += rom[i];
                if ((sum & 0xFF) != 0)
                    throw new InvalidDataException("VBIOS 校验和块验证失败（0x" + start.ToString("X") + "..0x" + end.ToString("X") + "）。");
            }
        }

        private static bool IsPlausibleOptionRomAt(byte[] image, int offset)
        {
            if (offset < 0 || offset + RomLength > image.Length) return false;
            if (image[offset] != 0x55 || image[offset + 1] != 0xAA) return false;
            int pcir = offset + U16(image, offset + 0x18);
            if (pcir + 0x10 > image.Length) return false;
            if (image[pcir] != 'P' || image[pcir + 1] != 'C' || image[pcir + 2] != 'I' || image[pcir + 3] != 'R')
                return false;
            return U16(image, pcir + 4) == 0x10DE && U16(image, pcir + 6) == 0x2189;
        }

        private static byte[] FindEmbeddedOptionRom(byte[] image, out int foundOffset)
        {
            for (int off = 0; off + RomLength <= image.Length; off += 512)
            {
                if (!IsPlausibleOptionRomAt(image, off)) continue;
                byte[] candidate = new byte[RomLength];
                Buffer.BlockCopy(image, off, candidate, 0, RomLength);
                try
                {
                    ValidateCmp30HxRom(candidate);
                    ValidateChecksumBlocks(candidate);
                    foundOffset = off;
                    return candidate;
                }
                catch { }
            }
            foundOffset = -1;
            return null;
        }

        public static byte[] NormalizeOptionRom(byte[] image, out string details)
        {
            if (image == null) throw new ArgumentNullException("image");
            byte[] rom;
            if (image.Length == RomLength)
            {
                rom = (byte[])image.Clone();
                details = "输入为 327,168 B Option ROM。";
            }
            else if (image.Length == FullDumpLength)
            {
                rom = new byte[RomLength];
                Buffer.BlockCopy(image, 0x28600, rom, 0, RomLength);
                byte[] second = new byte[RomLength];
                Buffer.BlockCopy(image, 0xA1600, second, 0, RomLength);
                bool same = true;
                for (int i = 0; i < RomLength; i++)
                {
                    if (rom[i] != second[i]) { same = false; break; }
                }
                if (!same) throw new InvalidDataException("完整 VBIOS dump 中两份 Option ROM 不一致。");
                details = "输入为 1,047,040 B 完整 dump，已提取 0x28600 处的 Option ROM。";
            }
            else if (image.Length >= MinimumRomLength && image.Length < RomLength)
            {
                if (image[0] != 0x55 || image[1] != 0xAA)
                    throw new InvalidDataException("运行中 VBIOS 镜像缺少 55 AA Option ROM 头。");
                int pad = RomLength - image.Length;
                rom = new byte[RomLength];
                Buffer.BlockCopy(image, 0, rom, 0, image.Length);
                for (int i = image.Length; i < rom.Length; i++) rom[i] = 0xFF;
                details = "输入为 NVAPI 运行镜像链 " + image.Length + " B；已按 30HX Option ROM 布局补齐末尾 " +
                          pad + " B 的 0xFF 填充（补齐后 327,168 B）。";
                if (string.Equals(Sha256Hex(rom), KnownStockRomSha256, StringComparison.OrdinalIgnoreCase))
                    details += " 补齐后匹配 90.16.58.00.21 原厂 Option ROM 哈希。";
            }
            else
            {
                int foundOffset;
                byte[] embedded = FindEmbeddedOptionRom(image, out foundOffset);
                if (embedded == null)
                {
                    throw new InvalidDataException("当前 VBIOS 镜像长度为 " + image.Length + " B；补丁器需要 30HX Option ROM 运行镜像链（" +
                        MinimumRomLength + "–" + RomLength + " B，末尾 0xFF 填充可自动补齐）、1,047,040 B 完整 dump，" +
                        "或在 512 B 对齐位置包含一个通过 PCI ID 和三段校验和验证的 327,168 B 30HX Option ROM 的 GPU-Z/芯片 dump。");
                }
                rom = embedded;
                ValidateCmp30HxRom(rom);
                details = "输入为 " + image.Length + " B 文件，已在 0x" + foundOffset.ToString("X") +
                          " 处定位到通过 PCI ID 与三段校验和的 327,168 B 30HX Option ROM。";
                ValidateChecksumBlocks(rom);
                return rom;
            }
            ValidateCmp30HxRom(rom);
            ValidateChecksumBlocks(rom);
            details += " 三段校验和通过。";
            return rom;
        }

        public static VbiosBuildInfo BuildDisplayOverride(byte[] optionRom)
        {
            ValidateCmp30HxRom(optionRom);
            byte[] r = (byte[])optionRom.Clone();
            VbiosBuildInfo info = new VbiosBuildInfo();
            info.InputSha256 = Sha256Hex(optionRom);
            info.OptionRomSha256 = info.InputSha256;

            Put(r, 0x3CC, "2552");
            Put(r, 0x3CE, "294f000200");
            Put(r, 0x3E1, "0d68");

            Put(r, 0x4BF8, "0e070041bf01");
            Put(r, 0x4C0A, "11520044bf01");
            Put(r, 0x4C10, "125e0045bf01");
            Put(r, 0x4C46, "1b510043bf01");

            r[0x53A2] = 0x10;
            for (int i = 0; i < 16; i++)
            {
                uint w0 = 0x0000000F;
                uint w1 = 0x00000000;
                if (i == 0) { w0 = 0x02800F66; w1 = 0x04600020; }
                else if (i == 1) { w0 = 0x02011F52; w1 = 0x00020010; }
                else if (i == 2) { w0 = 0x04822F76; w1 = 0x04600010; }
                else if (i == 3) { w0 = 0x01033F32; w1 = 0x00020010; }
                WriteU32(r, 0x53C3 + i * 8, w0);
                WriteU32(r, 0x53C3 + i * 8 + 4, w1);
            }

            r[0x55BB] = 0x10;
            WriteU32(r, 0x55BE, 0x00020046);
            WriteU32(r, 0x55C2, 0x00010161);
            WriteU32(r, 0x55C6, 0x01000246);
            WriteU32(r, 0x55CA, 0x00001361);

            for (int i = 0; i < TmdsOffsets.Length; i++)
                r[0x5225 + TmdsOffsets[i]] = TmdsValues[i];

            r[0x6818] = 0x28;
            Buffer.BlockCopy(DpLevels, 0, r, 0x6828, DpLevels.Length);
            Put(r, 0x5D30, "6e38c161400cf0ffff42040000");
            Put(r, 0x5D3D, "7a0cc0614010030505");
            Put(r, 0x5D4F, "7ab8c1614000050038");

            byte[] pattern = Hex("6e30c16160ff0fffff00");
            int oldSites = 0;
            int alreadySites = 0;
            int pos = 0;
            while (true)
            {
                int idx = IndexOf(r, pattern, pos);
                if (idx < 0) break;
                int at = idx + pattern.Length;
                if (at + 2 < r.Length)
                {
                    byte hi = r[at];
                    if ((hi == 0x30 || hi == 0x40 || hi == 0x50) && r[at + 1] == 0 && r[at + 2] == 0)
                    {
                        r[at] = 0x20;
                        oldSites++;
                    }
                    else if (hi == 0x20 && r[at + 1] == 0 && r[at + 2] == 0)
                    {
                        alreadySites++;
                    }
                }
                pos = idx + 1;
            }
            if (oldSites + alreadySites != 25)
                throw new InvalidDataException("VBIOS PADCTL 模式数量异常（待改=" + oldSites + "，已改=" + alreadySites + "），无法安全生成显示覆盖。");
            info.OldPadctlSites = oldSites;
            info.AlreadyPatchedPadctlSites = alreadySites;
            info.AlreadyPatched = oldSites == 0 && alreadySites == 25;

            for (int n = 0; n < 11; n++)
            {
                int off = 0x208B6 + n * 0x1C;
                Buffer.BlockCopy(ProgValues, n * 3, r, off, 3);
            }

            Buffer.BlockCopy(Pstate0, 0, r, 0x2B95F + 0 * 65, 65);
            Buffer.BlockCopy(Pstate3, 0, r, 0x2B95F + 3 * 65, 65);
            Buffer.BlockCopy(Pstate6, 0, r, 0x2B95F + 6 * 65, 65);

            for (int b = 0; b < ChecksumBlocks.Length; b += 2)
            {
                int start = ChecksumBlocks[b];
                int end = ChecksumBlocks[b + 1];
                int sum = 0;
                for (int i = start; i < end - 1; i++) sum += r[i];
                r[end - 1] = (byte)((256 - (sum & 0xFF)) & 0xFF);
                int verify = 0;
                for (int i = start; i < end; i++) verify += r[i];
                if ((verify & 0xFF) != 0)
                    throw new InvalidDataException("显示覆盖校验和块验证失败（0x" + start.ToString("X") + "..0x" + end.ToString("X") + "）。");
            }

            ValidateCmp30HxRom(r);
            info.OutputSha256 = Sha256Hex(r);
            info.Output = r;
            StringBuilder sb = new StringBuilder();
            sb.Append("输入=").Append(info.InputSha256).Append("; 输出=").Append(info.OutputSha256);
            sb.Append("; PADCTL 待改站点=").Append(oldSites).Append(", 已改站点=").Append(alreadySites);
            if (info.AlreadyPatched) sb.Append("（输入已是已覆盖镜像，按幂等方式重建）");
            if (info.OutputSha256 == KnownDisplayOverrideSha256) sb.Append("（结果匹配已验证的显示覆盖）");
            info.Details = sb.ToString();
            return info;
        }

        private sealed class PciImage
        {
            public int Offset;
            public int Size;
        }

        private static List<PciImage> ParsePciImages(byte[] rom)
        {
            List<PciImage> images = new List<PciImage>();
            int curr = 0;
            for (int n = 0; n < 16; n++)
            {
                CheckRange(rom, curr, 0x20);
                if (rom[curr] != 0x55 || rom[curr + 1] != 0xAA) break;
                int pd = curr + U16(rom, curr + 0x18);
                CheckRange(rom, pd, 0x18);
                if (rom[pd] != 'P' || rom[pd + 1] != 'C' || rom[pd + 2] != 'I' || rom[pd + 3] != 'R') break;
                int imgLen = U16(rom, pd + 0x10);
                int dlen = U16(rom, pd + 0x0A);
                bool last = (rom[pd + 0x15] & 0x80) != 0;
                int sub = imgLen;
                int extat = (pd + dlen + 0xF) & ~0xF;
                if (extat >= 0 && extat + 4 <= rom.Length &&
                    rom[extat] == 'N' && rom[extat + 1] == 'P' && rom[extat + 2] == 'D' && rom[extat + 3] == 'E')
                {
                    int rev = U16(rom, extat + 4);
                    if (rev == 0x100 || rev == 0x101)
                    {
                        int elen = U16(rom, extat + 6);
                        sub = U16(rom, extat + 8);
                        if (elen >= 0x0C) last = (rom[extat + 0x0A] & 0x80) != 0;
                        else if (sub < imgLen) last = false;
                    }
                }
                PciImage img = new PciImage();
                img.Offset = curr;
                img.Size = sub * 512;
                images.Add(img);
                if (last) break;
                curr += sub * 512;
            }
            return images;
        }

        private static int FindBitHeader(byte[] rom)
        {
            for (int addr = 0; addr <= rom.Length - 6; addr++)
            {
                if (rom[addr] == 0xFF && rom[addr + 1] == 0xB8 &&
                    rom[addr + 2] == 'B' && rom[addr + 3] == 'I' && rom[addr + 4] == 'T' && rom[addr + 5] == 0)
                {
                    int headerSize = rom[addr + 8];
                    if (headerSize > 0 && addr + headerSize <= rom.Length)
                    {
                        int sum = 0;
                        for (int i = 0; i < headerSize; i++) sum += rom[addr + i];
                        if ((sum & 0xFF) == 0) return addr;
                    }
                }
            }
            throw new InvalidDataException("VBIOS 中找不到有效的 BIT 头。");
        }

        private static int FalconDataPtr(byte[] rom, int bitAddr)
        {
            CheckRange(rom, bitAddr, 12);
            int headerSize = rom[bitAddr + 8];
            int tokenSize = rom[bitAddr + 9];
            int entries = U16(rom, bitAddr + 10);
            for (int i = 0; i < entries; i++)
            {
                int tok = bitAddr + headerSize + i * tokenSize;
                if (tok < 0 || tok + 6 > rom.Length) break;
                if (rom[tok] == 0x70 && rom[tok + 1] == 2 && U16(rom, tok + 2) >= 4)
                {
                    int ptr16 = U16(rom, tok + 4);
                    CheckRange(rom, ptr16, 4);
                    return (int)U32(rom, ptr16);
                }
            }
            throw new InvalidDataException("VBIOS 中找不到 FALCON_DATA v2 token。");
        }

        private static bool ValidFwsecTable(byte[] rom, int baseOff, int tablePtr)
        {
            int t = baseOff + tablePtr;
            if (t < 0 || t + 6 > rom.Length) return false;
            int ver = rom[t];
            int hdr = rom[t + 1];
            int ent = rom[t + 2];
            int cnt = rom[t + 3];
            if (ver != 1 || hdr < 6 || ent < 6 || cnt < 1 || cnt > 32) return false;
            int fwsec = 0;
            for (int e = 0; e < cnt; e++)
            {
                int o = t + hdr + e * ent;
                if (o < 0 || o + 6 > rom.Length) return false;
                int appId = rom[o];
                uint ptr = U32(rom, o + 2);
                if (ptr == 0) continue;
                if (appId != 0x85 && appId != 0x45) continue;
                long d = (long)baseOff + ptr;
                if (d < 0 || d + 4 > rom.Length) return false;
                uint vDesc = U32(rom, (int)d);
                if ((vDesc & 1) == 0 || ((vDesc >> 8) & 0xFF) != 2) return false;
                fwsec++;
            }
            return fwsec > 0;
        }

        private static FwsecDescriptor ParseFwsecDescriptor(byte[] rom, int descOff)
        {
            CheckRange(rom, descOff, 60);
            FwsecDescriptor d = new FwsecDescriptor();
            d.VDesc = U32(rom, descOff + 0);
            d.StoredSize = U32(rom, descOff + 4);
            d.UncompressedSize = U32(rom, descOff + 8);
            d.VirtualEntry = U32(rom, descOff + 12);
            d.InterfaceOffset = U32(rom, descOff + 16);
            d.IMEMPhysBase = U32(rom, descOff + 20);
            d.IMEMLoadSize = U32(rom, descOff + 24);
            d.IMEMVirtBase = U32(rom, descOff + 28);
            d.IMEMSecBase = U32(rom, descOff + 32);
            d.IMEMSecSize = U32(rom, descOff + 36);
            d.DMEMOffset = U32(rom, descOff + 40);
            d.DMEMPhysBase = U32(rom, descOff + 44);
            d.DMEMLoadSize = U32(rom, descOff + 48);
            d.AltIMEMLoadSize = U32(rom, descOff + 52);
            d.AltDMEMLoadSize = U32(rom, descOff + 56);
            return d;
        }

        public static FwsecInfo ExtractFwsec(byte[] optionRom)
        {
            ValidateCmp30HxRom(optionRom);
            List<PciImage> images = ParsePciImages(optionRom);
            int bitAddr = FindBitHeader(optionRom);
            int tablePtr = FalconDataPtr(optionRom, bitAddr);

            List<int> candidates = new List<int>();
            candidates.Add(0);
            foreach (PciImage img in images)
            {
                candidates.Add(img.Offset);
                candidates.Add(img.Size);
                candidates.Add(img.Offset + img.Size);
            }
            candidates.Sort();
            int chosenBase = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (i > 0 && candidates[i] == candidates[i - 1]) continue;
                if (ValidFwsecTable(optionRom, candidates[i], tablePtr)) { chosenBase = candidates[i]; break; }
            }
            if (chosenBase < 0)
                throw new InvalidDataException("VBIOS 的 FALCON_DATA 表无法解析。");

            int table = chosenBase + tablePtr;
            CheckRange(optionRom, table, 6);
            int hdr = optionRom[table + 1];
            int ent = optionRom[table + 2];
            int cnt = optionRom[table + 3];
            int prodDescOff = -1;
            for (int e = 0; e < cnt; e++)
            {
                int o = table + hdr + e * ent;
                CheckRange(optionRom, o, 6);
                int appId = optionRom[o];
                uint ptr = U32(optionRom, o + 2);
                if (ptr == 0) continue;
                if (appId == 0x85) { prodDescOff = chosenBase + (int)ptr; break; }
            }
            if (prodDescOff < 0)
                throw new InvalidDataException("VBIOS 中找不到 FWSEC_PROD（appId 0x85）。");

            FwsecDescriptor desc = ParseFwsecDescriptor(optionRom, prodDescOff);
            int codeOff = prodDescOff + 0x3C;
            int codeLen = checked((int)desc.IMEMLoadSize);
            int dataOff = codeOff + checked((int)desc.DMEMOffset);
            int dataLen = checked((int)desc.DMEMLoadSize);
            CheckRange(optionRom, codeOff, codeLen);
            CheckRange(optionRom, dataOff, dataLen);
            byte[] blob = new byte[codeLen + dataLen];
            Buffer.BlockCopy(optionRom, codeOff, blob, 0, codeLen);
            Buffer.BlockCopy(optionRom, dataOff, blob, codeLen, dataLen);

            FwsecInfo info = new FwsecInfo();
            info.Prod = blob;
            info.Descriptor = desc;
            info.ProdSha256 = Sha256Hex(blob);
            bool expected = desc.StoredSize == 0x9DF0 && desc.UncompressedSize == 0x9DF0 &&
                            desc.IMEMLoadSize == 0x9A00 && desc.DMEMOffset == 0x9A00 &&
                            desc.DMEMLoadSize == 0x3F0 && desc.IMEMSecBase == 0x400 &&
                            desc.IMEMSecSize == 0x9600 && blob.Length == FwsecLength;
            info.ExpectedMetadata = expected;
            info.Details = "FWSEC_PROD=" + blob.Length + " B, base=0x" + chosenBase.ToString("X") +
                           ", desc=0x" + prodDescOff.ToString("X") + ", sha256=" + info.ProdSha256 +
                           (expected ? "（元数据匹配）" : "（元数据与显示 EFI 预期不一致）");
            return info;
        }

        public static byte[] PatchDisplayEfiFwsec(byte[] displayEfi, byte[] fwsecProd, out string details)
        {
            if (displayEfi == null) throw new ArgumentNullException("displayEfi");
            if (fwsecProd == null) throw new ArgumentNullException("fwsecProd");
            if (fwsecProd.Length != FwsecLength)
                throw new InvalidDataException("提取到的 FWSEC 长度为 " + fwsecProd.Length + " B，不是显示 EFI 需要的 " + FwsecLength + " B。");
            int fwsecOffset = FindBaseFwsecOffset(displayEfi);
            if (fwsecOffset < 0)
                throw new InvalidDataException("显示 EFI 中未找到预期的基准 FWSEC（SHA-256 " + BaseFwsecSha256 + "），拒绝修改。");
            string newHash = Sha256Hex(fwsecProd);
            byte[] result = (byte[])displayEfi.Clone();
            Buffer.BlockCopy(fwsecProd, 0, result, fwsecOffset, FwsecLength);
            bool unchanged = string.Equals(newHash, BaseFwsecSha256, StringComparison.OrdinalIgnoreCase);
            details = "显示 EFI FWSEC: " + (unchanged ? "无需修改" : "已用当前显卡 FWSEC 替换") +
                      "；偏移=0x" + fwsecOffset.ToString("X") + "；新 FWSEC sha256=" + newHash;
            return result;
        }

        private static int FindBaseFwsecOffset(byte[] displayEfi)
        {
            byte[] prefix = Hex(BaseFwsecPrefixHex);
            int found = -1;
            for (int i = 0; i <= displayEfi.Length - FwsecLength; i++)
            {
                if (displayEfi[i] != prefix[0]) continue;
                bool prefixOk = true;
                for (int j = 1; j < prefix.Length; j++)
                {
                    if (displayEfi[i + j] != prefix[j]) { prefixOk = false; break; }
                }
                if (!prefixOk) continue;
                byte[] block = new byte[FwsecLength];
                Buffer.BlockCopy(displayEfi, i, block, 0, FwsecLength);
                if (!string.Equals(Sha256Hex(block), BaseFwsecSha256, StringComparison.OrdinalIgnoreCase)) continue;
                if (found >= 0)
                    throw new InvalidDataException("显示 EFI 中存在多个匹配的基准 FWSEC，无法安全定位。");
                found = i;
            }
            return found;
        }
    }
}
