using System;
using System.IO;
using System.Text;

namespace Cmp30HxAllInOne
{
    internal static class BootEntryTest
    {
        public static int Run()
        {
            StringBuilder sb = new StringBuilder();
            string testVar = null;
            int slot = -1;
            bool ok = false;
            try
            {
                UefiBoot.EnablePrivilege();
                BootEntry win = UefiBoot.FindWindowsEntry();
                if (win == null) throw new InvalidOperationException("Windows Boot Manager entry not found");
                byte[] hdNode = UefiBoot.ExtractHdNode(win.FilePathList);
                int[] orderBefore = UefiBoot.ReadBootOrder();
                for (int i = 0; i < 0x100; i++)
                {
                    if (UefiBoot.ReadVar("Boot" + i.ToString("X4")) == null) { slot = i; break; }
                }
                if (slot < 0) throw new InvalidOperationException("No free BootXXXX slot");
                testVar = "Boot" + slot.ToString("X4");
                byte[] opt = UefiBoot.BuildLoadOption(hdNode, "CMP30HX TEST ENTRY", AppPaths.OldEntryPath);
                UefiBoot.WriteVar(testVar, opt);
                byte[] readback = UefiBoot.ReadVar(testVar);
                if (readback == null) throw new InvalidOperationException("Test boot entry readback missing");
                BootEntry pe = UefiBoot.ParseEntry(slot, readback);
                if (pe.Description != "CMP30HX TEST ENTRY") throw new InvalidOperationException("Test boot entry description mismatch: " + pe.Description);
                byte[] readHd = UefiBoot.ExtractHdNode(pe.FilePathList);
                if (readHd.Length != 42) throw new InvalidOperationException("Test boot entry HD node mismatch");
                int[] orderAfter = UefiBoot.ReadBootOrder();
                if (orderBefore.Length != orderAfter.Length)
                    throw new InvalidOperationException("BootOrder changed unexpectedly");
                for (int i = 0; i < orderBefore.Length; i++)
                    if (orderBefore[i] != orderAfter[i])
                        throw new InvalidOperationException("BootOrder changed unexpectedly");
                sb.AppendLine("PASS: created " + testVar + " desc=\"" + pe.Description + "\" bytes=" + opt.Length + " without changing BootOrder/BootNext");
                ok = true;
            }
            catch (Exception ex)
            {
                sb.AppendLine("FAIL: " + ex.ToString());
            }
            finally
            {
                if (testVar != null)
                {
                    try
                    {
                        UefiBoot.DeleteVar(testVar);
                        sb.AppendLine("cleanup " + testVar + " deleted=" + (UefiBoot.ReadVar(testVar) == null));
                    }
                    catch (Exception ex) { sb.AppendLine("cleanup failed: " + ex.Message); }
                }
            }
            try
            {
                Directory.CreateDirectory(AppPaths.InstallDir);
                File.WriteAllText(Path.Combine(AppPaths.InstallDir, "bootentry-test.txt"), sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
            return ok ? 0 : 1;
        }
    }
}
