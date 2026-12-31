using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("CMP 30HX 全功能一键解锁")]
[assembly: AssemblyDescription("CMP 30HX (TU116) all-in-one unlock with NVAPI or built-in GPU-Z VBIOS input, environment preflight checks, stable presets, install and boot-failure auto rollback, pre-unlock SM/TPC mask checks and safety warnings, optional Gen3/ReBAR/24 SM/NVDEC-NVENC/DP-DVI display, system-free USB boot mode, USB boot/rescue builder, 40HX/P104 conflict detection and cleanup")]
[assembly: AssemblyProduct("CMP30HX-Unlocker-AllInOne")]
[assembly: AssemblyCompany("CMP30HX-AllInOne contributors")]
[assembly: AssemblyCopyright("Copyright (C) 2026 CMP30HX-AllInOne contributors")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]

namespace Cmp30HxAllInOne
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null)
            {
                if (args.Length > 0 && string.Equals(args[0], "--vbios-selftest", StringComparison.OrdinalIgnoreCase))
                {
                    string outDir = args.Length > 1 ? args[1] : Path.Combine(Environment.CurrentDirectory, "vbios-selftest");
                    string inputFile = args.Length > 2 ? args[2] : null;
                    return VbiosSelfTest.Run(outDir, inputFile);
                }
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--boot-task", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/boot-task", StringComparison.OrdinalIgnoreCase))
                        return BootTask.Run();
                }
                if (args.Length > 0 && string.Equals(args[0], "--install-silent", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        EnvReport env = EnvCheck.Run(true);
                        EnvCheck.ValidateOrThrow(env);
                        InstallOptions opt = new InstallOptions();
                        opt.VbiosFilePath = GetOptionValue(args, "--vbios-file");
                        Installer.Install(opt, null);
                        return 0;
                    }
                    catch (Exception ex)
                    {
                        try { Directory.CreateDirectory(AppPaths.InstallDir); File.AppendAllText(AppPaths.InstallLog, ex.ToString() + "\r\n"); } catch { }
                        return 1;
                    }
                }
                if (args.Length > 0 && string.Equals(args[0], "--uninstall-silent", StringComparison.OrdinalIgnoreCase))
                {
                    try { Installer.Uninstall(null); return 0; }
                    catch (Exception ex)
                    {
                        try { Directory.CreateDirectory(AppPaths.InstallDir); File.AppendAllText(AppPaths.InstallLog, ex.ToString() + "\r\n"); } catch { }
                        return 1;
                    }
                }
                if (args.Length > 0 && string.Equals(args[0], "--usb-build-silent", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        if (args.Length < 2) throw new ArgumentException("用法: --usb-build-silent E [gen3=1,rebar=1,sm=1,media=1,display=1]");
                        EnvReport env = EnvCheck.Run(false);
                        EnvCheck.ValidateOrThrow(env);
                        string letterText = args[1].Trim().TrimEnd(':').Trim();
                        if (letterText.Length != 1) throw new ArgumentException("无效的 U 盘盘符: " + args[1]);
                        char letter = char.ToUpperInvariant(letterText[0]);
                        InstallOptions opt = new InstallOptions();
                        for (int i = 2; i < args.Length; i++)
                        {
                            string arg = args[i];
                            if (string.Equals(arg, "--vbios-file", StringComparison.OrdinalIgnoreCase))
                            {
                                if (i + 1 >= args.Length) throw new ArgumentException("--vbios-file 缺少文件路径");
                                opt.VbiosFilePath = args[++i];
                            }
                            else if (arg.StartsWith("--vbios-file=", StringComparison.OrdinalIgnoreCase))
                            {
                                opt.VbiosFilePath = arg.Substring("--vbios-file=".Length);
                            }
                            else
                            {
                                ParseUsbOptions(arg, opt);
                            }
                        }
                        UsbRescue.Create(letter, opt, null);
                        return 0;
                    }
                    catch (Exception ex)
                    {
                        // Never create C:\ProgramData in USB-only mode. A failed
                        // silent build leaves a short diagnostic in TEMP only.
                        try
                        {
                            File.AppendAllText(Path.Combine(Path.GetTempPath(), "CMP30HX-usb-build-error.txt"),
                                "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + ex + "\r\n");
                        }
                        catch { }
                        return 1;
                    }
                }
                if (args.Length > 0 && string.Equals(args[0], "--diag", StringComparison.OrdinalIgnoreCase))
                {
                    return Diagnostics.Run();
                }
                if (args.Length > 0 && string.Equals(args[0], "--test-bootentry", StringComparison.OrdinalIgnoreCase))
                {
                    return BootEntryTest.Run();
                }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static void ParseUsbOptions(string text, InstallOptions opt)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (string token in text.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = token.Split(new char[] { '=' }, 2);
                if (kv.Length != 2) throw new ArgumentException("无效的选项: " + token);
                string key = kv[0].Trim().ToLowerInvariant();
                string value = kv[1].Trim();
                if (value != "0" && value != "1") throw new ArgumentException("选项值必须是 0 或 1: " + token);
                bool on = value == "1";
                if (key == "gen3") opt.Gen3 = on;
                else if (key == "rebar") opt.ReBar = on;
                else if (key == "sm") opt.Sm = on;
                else if (key == "media") opt.Media = on;
                else if (key == "display") opt.Display = on;
                else throw new ArgumentException("未知选项: " + key);
            }
        }

        private static string GetOptionValue(string[] args, string name)
        {
            if (args == null) return "";
            for (int i = 1; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    if (i + 1 >= args.Length) throw new ArgumentException(name + " 缺少文件路径");
                    return args[i + 1];
                }
                if (args[i].StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
                    return args[i].Substring(name.Length + 1);
            }
            return "";
        }
    }
}
