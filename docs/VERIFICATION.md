# Verification

Test environment:

- Windows 11 Pro (10.0.26300), UEFI, Secure Boot off.
- ASUS/NVIDIA CMP 30HX (TU116, `10DE:2189`), VBIOS `90.16.58.00.21`.
- Intel iGPU as secondary display.
- Driver used during the v1.0.0/v1.0.1 tests: 32.0.16.2172 (621.72 RainCandy/CMP modified). v1.0.1 no longer checks the driver version.

## Actual reboot (2026-12-30)

The machine was manually rebooted with the app's tasks installed. This reboot was performed with the v1.0.0 boot chain; v1.0.1 only removed the driver-version check, changed UI/license text and was re-installed and task-tested without another reboot.

Evidence after boot:

- `C:\ProgramData\CMP30HX-Unlocker\boot-task.log`: `ARM old Boot0001 (guard=true)`.
- Windows boot time 19:58:29; task entry 19:58:57 (8 s start delay + process startup).
- `nvidia-smi`-derived state: Display Active/Attached Enabled, BAR1 8192 MiB.
- Gen3 status: `cur=Gen3 x16 max=Gen3 x16 cap=Gen3`.
- Display EFI log: `FUSE_DISPLAY_V2 READY devid=2189 sms=24` and `HANDOFF_READY`.
- Legacy EFI log: `CMP30HX-GEN3: SUCCESS`, `TPC-UNLOCK`, `MEDIA-TEST`.

## UEFI tests

- Read old/new boot entries and BootOrder/BootNext via `GetFirmwareEnvironmentVariableW`.
- Created a temporary boot entry with the Windows Boot Manager HD device path, read it back, verified it and removed it without changing BootOrder/BootNext.
- Wrote BootNext to the old entry and to the Windows fallback; readback verified.
- The app's `--boot-task` guard ran both interactively (admin) and under Task Scheduler (SYSTEM): `LastTaskResult=0`.

## Task tests

- `CMP30HX-ChainBootNext`: SYSTEM, AtStartup, PT8S delay, action points to the installed exe; executed under Task Scheduler with `LastTaskResult=0`.
- `CMP30HX-Gen3Speed`: SYSTEM, action `Gen3Set.exe --gen 3 --wait 30`; executed with `LastTaskResult=0` and RM status confirmed Gen3.

## Installer tests

- Installed via `--install-silent` (the CLI path used for automated tests).
- Verified files in ESP, registry profile/values, task definitions, app copy, backups, and BootNext.
- Re-installed after the v1.0.1 change to remove driver-version warnings; config version updated to 1.0.1.

## Not yet tested / limitations

- The "卸载 / 清理" button was not run destructively on the verified machine; it would remove the current unlock chain. Its code path and heavy installation steps were reviewed but this is not a substitute for a full regression test on a spare machine.
- Driver versions other than the test driver were not exercised after removing the version check.
- No test on DVI output, dual 30HX, non-ASUS boards, other VBIOS versions, or Windows 10.
- Secure Boot-on operation is not supported by this tool.

## Reproduce basic diagnostics

Run as administrator:

```powershell
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --diag
Get-Content C:\ProgramData\CMP30HX-Unlocker\diag.txt
```

`--diag` prints Boot entries, BootOrder/BootNext, Windows/old slots, ESP file presence, driver/VBIOS/display/BAR1/Gen3 status, EFI summaries, and task states.
