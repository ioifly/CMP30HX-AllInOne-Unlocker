using System;
using System.IO;

namespace Cmp30HxAllInOne
{
    internal static class AppPaths
    {
        public const string AppVersion = "1.2.0";

        public static readonly string CommonData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        public static readonly string InstallDir = Path.Combine(CommonData, "CMP30HX-Unlocker");
        public static readonly string InstalledExe = Path.Combine(InstallDir, "CMP30HX-Unlocker.exe");
        public static readonly string Gen3Exe = Path.Combine(InstallDir, "Gen3Set.exe");
        public static readonly string GpuZExe = Path.Combine(InstallDir, "GPU-Z.exe");
        public static readonly string InstallLog = Path.Combine(InstallDir, "install.log");
        public static readonly string BootTaskLog = Path.Combine(InstallDir, "boot-task.log");
        public static readonly string DiagFile = Path.Combine(InstallDir, "diag.txt");
        public static readonly string ConfigFile = Path.Combine(InstallDir, "config.ini");
        public static readonly string BackupDir = Path.Combine(InstallDir, "backup");
        public static readonly string StagingDir = Path.Combine(InstallDir, "staging");

        public const string OldEntryDesc = "CMP30HX Unlock";
        public const string OldEntryPath = "\\EFI\\CMP30HX\\CMP30HX.EFI";
        public const string DisplayEntryDesc = "CMP30HX NOFLR Display";
        public const string DisplayEfiPath = "\\EFI\\30HX\\BOOTX64.EFI";
        public const string WindowsEntryDesc = "Windows Boot Manager";
        public const string ChainBootTask = "CMP30HX-ChainBootNext";
        public const string DisplayBootTask = "CMP30HX-DisplayBootNext";
        public const string Gen3Task = "CMP30HX-Gen3Speed";
        public const string OldPcieTask = "CMP30HX-PCIe-Speed";

        public const string AssetResource = "CMP30HX.assets.zip";

        public static readonly string[] OldPayloadFiles = new string[]
        {
            "booter_load_tu11x.bin",
            "fwimage_tu11x.bin",
            "fwsignature_tu11x.bin",
            "gsp_boot_desc_tu11x.bin",
            "gsp_boot_tu11x.bin",
            "sec2_bl_tu11x.bin",
            "v67-tu11x-four-plm.bin"
        };

        public static readonly string[] ManagedEspFiles = new string[]
        {
            "\\EFI\\CMP30HX\\CMP30HX.EFI",
            "\\EFI\\30HX\\BOOTX64.EFI",
            "\\EFI\\40HX\\REBAR.CFG",
            "\\tx.ini",
            "\\chain-target.txt",
            "\\tu116-gen3.txt",
            "\\tu116-media.txt",
            "\\tu116-rebar.txt",
            "\\tu116-tpc-unlock.txt",
            "\\booter_load_tu11x.bin",
            "\\fwimage_tu11x.bin",
            "\\fwsignature_tu11x.bin",
            "\\gsp_boot_desc_tu11x.bin",
            "\\gsp_boot_tu11x.bin",
            "\\sec2_bl_tu11x.bin",
            "\\v67-tu11x-four-plm.bin"
        };

        public static readonly string[] DisplayProfileDwords = new string[]
        {
            "AdapterType", "EnableMsHybrid", "EnableGpuFirmware", "RmDisableGspLoad",
            "RmDpuHdcpOffload", "RmDisableHdcp22", "RMHdcpOffload", "RMDisableDispNotifyCfgCmd",
            "RMEnableIMP", "RmDisableDisplayMux", "RMDisableOptimalPowerForPadlinkPll",
            "RMDisableDispClkDisablement", "RmDispLowPowerFeatures",
            "RmDispInitLatencyDispclkOptimization", "RMI2cValidatedPortMask",
            "RMI2cRevalidateDdcPortWAR", "RMPcieLinkSpeed"
        };

        public static string EspFile(string espRoot, string relative)
        {
            if (espRoot == null) throw new ArgumentNullException("espRoot");
            return Path.Combine(espRoot.TrimEnd('\\'), relative.TrimStart('\\'));
        }
    }
}
