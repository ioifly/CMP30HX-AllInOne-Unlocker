using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("CMP 30HX 全功能一键解锁")]
[assembly: AssemblyDescription("CMP 30HX (TU116) all-in-one unlock: Gen3, ReBAR, SM, NVDEC/NVENC, DP/DVI display")]
[assembly: AssemblyProduct("CMP30HX-Unlocker-AllInOne")]
[assembly: AssemblyCompany("Local")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

namespace Cmp30HxAllInOne
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--boot-task", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/boot-task", StringComparison.OrdinalIgnoreCase))
                        return BootTask.Run();
                }
                if (args.Length > 0 && string.Equals(args[0], "--install-silent", StringComparison.OrdinalIgnoreCase))
                {
                    try { Installer.Install(new InstallOptions(), null); return 0; }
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
    }
}
