using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Cmp30HxAllInOne
{
    internal sealed class ProcResult
    {
        public int ExitCode;
        public string StdOut = "";
        public string StdErr = "";
    }

    internal static class PsUtil
    {
        public static ProcResult Run(string file, string arguments, int timeoutMs)
        {
            var psi = new ProcessStartInfo();
            psi.FileName = file;
            psi.Arguments = arguments ?? "";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            var p = new Process();
            p.StartInfo = psi;
            p.Start();
            Task<string> outTask = Task.Factory.StartNew(() => p.StandardOutput.ReadToEnd());
            Task<string> errTask = Task.Factory.StartNew(() => p.StandardError.ReadToEnd());
            bool exited = p.WaitForExit(timeoutMs);
            if (!exited)
            {
                try { p.Kill(); } catch { }
                try { p.WaitForExit(2000); } catch { }
            }
            var res = new ProcResult();
            try { res.StdOut = outTask.Result ?? ""; } catch { }
            try { res.StdErr = errTask.Result ?? ""; } catch { }
            res.ExitCode = exited ? p.ExitCode : -999;
            p.Dispose();
            return res;
        }

        public static ProcResult RunPS(string script, int timeoutMs)
        {
            string prefix = "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; [Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false); ";
            string full = prefix + "\r\n" + (script ?? "");
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
            string ps = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell\\v1.0\\powershell.exe");
            if (!File.Exists(ps)) ps = "powershell.exe";
            string args = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
            return Run(ps, args, timeoutMs);
        }

        public static string MountEsp()
        {
            try
            {
                foreach (char c in new char[] { 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z' })
                {
                    string root = c + ":\\";
                    try
                    {
                        if (File.Exists(Path.Combine(root, "EFI\\Microsoft\\Boot\\bootmgfw.efi")))
                            return c + ":";
                    }
                    catch { }
                }
                string script =
                    "$esp = Get-Partition -ErrorAction Stop | Where-Object { $_.GptType -eq '{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}' } | Select-Object -First 1; " +
                    "if(-not $esp){ throw 'ESP not found' }; " +
                    "foreach($L in @('Q','R','S','T','U','V','W','X','Y','Z')){ " +
                    "  $p = Get-Partition -DriveLetter $L -ErrorAction SilentlyContinue; " +
                    "  if($p -and $p.DiskNumber -eq $esp.DiskNumber -and $p.PartitionNumber -eq $esp.PartitionNumber){ if(Test-Path ($L + ':\\EFI')){ Write-Output ($L + ':'); exit 0 } } " +
                    "}; " +
                    "foreach($L in @('Q','R','S','T','U','V','W','X','Y','Z')){ " +
                    "  $p = Get-Partition -DriveLetter $L -ErrorAction SilentlyContinue; " +
                    "  if($p){ continue }; " +
                    "  try { $esp | Add-PartitionAccessPath -AccessPath ($L + ':\\') -ErrorAction Stop | Out-Null } catch { continue }; " +
                    "  Start-Sleep -Milliseconds 400; " +
                    "  if(Test-Path ($L + ':\\EFI')){ Write-Output ($L + ':'); exit 0 } " +
                    "}; throw 'Unable to mount ESP'";
                var r = RunPS(script, 30000);
                if (r.ExitCode != 0) return null;
                string[] lines = r.StdOut.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = lines.Length - 1; i >= 0; i--)
                {
                    string s = lines[i].Trim();
                    if (s.Length == 2 && s[1] == ':' && char.IsLetter(s[0])) return s;
                }
                return null;
            }
            catch { return null; }
        }

        private static string Q(string s)
        {
            return "'" + (s ?? "").Replace("'", "''") + "'";
        }

        public static void InstallTasks(string installExe, string gen3Exe, bool gen3, Action<string> log)
        {
            string script =
                "function Reg($name,$exe,$arg,$delay,$desc){ " +
                "  $action = New-ScheduledTaskAction -Execute $exe -Argument $arg; " +
                "  $trigger = New-ScheduledTaskTrigger -AtStartup; " +
                "  if($delay){ $trigger.Delay = $delay }; " +
                "  $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest; " +
                "  $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 5); " +
                "  Register-ScheduledTask -TaskName $name -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force -Description $desc | Out-Null; " +
                "}; " +
                "Reg " + Q(AppPaths.ChainBootTask) + " " + Q(installExe) + " '--boot-task' 'PT8S' " + Q("CMP 30HX all-in-one boot chain guard") + "; " +
                (gen3
                    ? "Reg " + Q(AppPaths.Gen3Task) + " " + Q(gen3Exe) + " '--gen 3 --wait 30' $null " + Q("CMP 30HX PCIe Gen3 link setter") + "; "
                    : "Unregister-ScheduledTask -TaskName " + Q(AppPaths.Gen3Task) + " -Confirm:$false -ErrorAction SilentlyContinue; ") +
                "foreach($n in @(" + Q(AppPaths.DisplayBootTask) + "," + Q(AppPaths.OldPcieTask) + ")){ " +
                "  $t = Get-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue; " +
                "  if($t -and $t.State -ne 'Disabled'){ Disable-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue | Out-Null; Write-Output ('disabled ' + $n) } " +
                "}; Write-Output 'tasks installed'";
            var r = RunPS(script, 60000);
            if (log != null)
            {
                log("注册计划任务: exit=" + r.ExitCode + " " + r.StdOut.Trim().Replace("\r", " ").Replace("\n", " "));
                if (!string.IsNullOrEmpty(r.StdErr)) log("PS stderr: " + r.StdErr.Trim());
            }
            if (r.ExitCode != 0) throw new InvalidOperationException("Failed to register scheduled tasks: " + r.StdErr);
        }

        public static bool UninstallTasks(Action<string> log)
        {
            string script =
                "foreach($n in @(" + Q(AppPaths.ChainBootTask) + "," + Q(AppPaths.Gen3Task) + "," +
                Q(AppPaths.DisplayBootTask) + "," + Q(AppPaths.OldPcieTask) + ")){ " +
                "  $t = Get-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue; " +
                "  if($t){ Unregister-ScheduledTask -TaskName $n -Confirm:$false -ErrorAction SilentlyContinue; Write-Output ('removed ' + $n) } " +
                "}; Start-Sleep -Milliseconds 300; " +
                "$left = @(); foreach($n in @(" + Q(AppPaths.ChainBootTask) + "," + Q(AppPaths.Gen3Task) + "," +
                Q(AppPaths.DisplayBootTask) + "," + Q(AppPaths.OldPcieTask) + ")){ " +
                "  if(Get-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue){ $left += $n } }; " +
                "if($left.Count -gt 0){ Write-Output ('still present: ' + ($left -join ',')); exit 1 }; Write-Output 'tasks removed'";
            var r = RunPS(script, 60000);
            if (log != null)
            {
                log("移除计划任务: exit=" + r.ExitCode + " " + r.StdOut.Trim().Replace("\r", " ").Replace("\n", " "));
                if (!string.IsNullOrEmpty(r.StdErr)) log("PS stderr: " + r.StdErr.Trim());
            }
            return r.ExitCode == 0;
        }

        public static ProcResult ExportTask(string name)
        {
            string script = "$x = Export-ScheduledTask -TaskName " + Q(name) + " -ErrorAction Stop; Write-Output $x";
            return RunPS(script, 30000);
        }

        public static bool DisableTask(string name, Action<string> log)
        {
            string script =
                "$t = Get-ScheduledTask -TaskName " + Q(name) + " -ErrorAction SilentlyContinue; " +
                "if($t){ $t | Disable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null; Write-Output 'disabled' } " +
                "else { Write-Output 'not-found' }";
            ProcResult r = RunPS(script, 30000);
            if (log != null)
                log("禁用计划任务 " + name + ": exit=" + r.ExitCode + " " +
                    ((r.StdOut ?? "").Trim().Replace("\r", " ").Replace("\n", " ")));
            return r.ExitCode == 0;
        }
    }
}
