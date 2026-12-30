# Verification

Test environment:

- Windows 11 Pro (10.0.26300), UEFI, Secure Boot off.
- ASUS/NVIDIA CMP 30HX (TU116, `10DE:2189`), VBIOS `90.16.58.00.21`.
- Intel iGPU as secondary display.
- Driver used during the tests: 32.0.16.2172 (621.72 RainCandy/CMP modified). The app does not check driver version, but runtime VBIOS extraction requires the driver to expose `NvAPI_GPU_GetVbiosImage`.

## v1.1.0 dynamic VBIOS tests (2026-12-30)

The v1.1.0 build was compiled from the repository source after removing the fixed `assets/display/display-override.rom`.

### NvAPI extraction and rebuild (current card)

`--vbios-selftest` with the current card:

- `NvAPI_GPU_GetVbiosImage`: 327,168 B, SHA-256 `585ecb87…` (the image currently running is the old display override; this is expected because the previous version was already installed).
- Display override rebuild: PADCTL sites detected as already patched = 25; output SHA-256 `585ecb87…` (matches the existing verified override).
- FWSEC extraction: 40,432 B, SHA-256 `f63a4c7b…`; descriptor metadata matched the display EFI.
- Display EFI FWSEC patch: no-op (the generated FWSEC equals the baseline), EFI SHA-256 `AE77228C…`.
- Result: OK.

### Stock-like image test

A synthetic image was made by reverting the known patch fields of the running option ROM, including all 25 PADCTL sites, to pre-patch values. It was fed through the same selftest using the optional file argument:

- Input 327,168 B, SHA-256 `bd2d2ff9…`.
- PADCTL sites to patch = 25, already patched = 0.
- Rebuilt override SHA-256 `585ecb87…` (matches the known-good ASUS CMP 30HX 90.16.58.00.21 override).
- FWSEC extraction and EFI patch checks passed.
- Result: OK.

This is a structural reconstruction, not a stock VBIOS captured from SPI. A clean-stock install path on a card with no existing override was not separately hardware-validated; NvAPI used the same API in the current-card test.

### v1.1.0 installer test

- `CMP30HX-Unlocker-AllInOne.exe --install-silent` returned 0.
- Install log: version 1.1.0; NVAPI extraction, FWSEC extraction, display override rebuild, dynamic display EFI, backup, ESP deployment, registry profile, BootNext.
- Backup `C:\ProgramData\CMP30HX-Unlocker\backup\20261230-224450` contained:
  - `gpu-class.reg`, `BootNext.bin`, `BootOrder.bin`;
  - ESP backup files;
  - task XML backups (CMP30HX-ChainBootNext, CMP30HX-DisplayBootNext, CMP30HX-Gen3Speed);
  - `vbios-nvapi-image.bin`, `vbios-option-rom.bin`;
  - `display-override-built.rom`;
  - `fwsec-prod.bin`;
  - `display-efi-original.efi`, `display-efi-patched.efi`;
  - `vbios-build-info.txt`.
- `config.ini`:
  - `version=1.1.0`;
  - `vbios_source=nvapi`;
  - `vbios_base_sha256=585ecb87…`;
  - `vbios_override_sha256=585ecb87…`.
- An elevated task query after installation confirmed:
  - `CMP30HX-ChainBootNext` Ready, SYSTEM at-startup task, 8 s delay, action `CMP30HX-Unlocker.exe --boot-task`;
  - `CMP30HX-Gen3Speed` Ready, action `Gen3Set.exe --gen 3 --wait 30`;
  - `CMP30HX-DisplayBootNext` Disabled (legacy task);
  - task files present under `C:\Windows\System32\Tasks`.
- Starting the newly installed `CMP30HX-ChainBootNext` task manually under the Task Scheduler (SYSTEM) returned `LastTaskResult=0` at 22:52:22 and appended `ARM old Boot0001 (guard=true)` to `boot-task.log`.
- The v1.1.0 boot path was **not** reboot-tested again. v1.1.0 did not change the boot chain/UEFI scripts except replacing the display EFI's FWSEC (which was identical to the baseline in this test).

## Actual reboot (2026-12-30, v1.0.0 / v1.0.1 chain)

The machine was manually rebooted with the app's tasks installed. This reboot was performed with the v1.0.0 boot chain; v1.0.1 only removed the driver-version check and changed UI/license text, then was re-installed and task-tested without another reboot.

Evidence after boot:

- `C:\ProgramData\CMP30HX-Unlocker\boot-task.log`: `ARM old Boot0001 (guard=true)`.
- Windows boot time 19:58:29; task entry 19:58:57 (8 s start delay + process startup).
- `nvidia-smi`-derived state: Display Active/Attached Enabled, BAR1 8192 MiB.
- Gen3 status: `cur=Gen3 x16 max=Gen3 x16 cap=Gen3`.
- Display EFI log: `FUSE_DISPLAY_V2 READY devid=2189 sms=24` and `HANDOFF_READY`.
- Legacy EFI log: `CMP30HX-GEN3: SUCCESS`, `TPC-UNLOCK`, `MEDIA-TEST`.

## UEFI and task tests (earlier versions)

- Read old/new boot entries and BootOrder/BootNext via `GetFirmwareEnvironmentVariableW`.
- Created a temporary boot entry with the Windows Boot Manager HD device path, read it back, verified it and removed it without changing BootOrder/BootNext.
- Wrote BootNext to the old entry and to the Windows fallback; readback verified.
- The app's `--boot-task` guard ran both interactively (admin) and under Task Scheduler (SYSTEM): `LastTaskResult=0`.
- Task scheduler tests: `CMP30HX-ChainBootNext` and `CMP30HX-Gen3Speed` registered/run with result 0.

## Not yet tested / limitations

- v1.1.0 was not booted/reboot-tested after install; the boot chain code/UEFI files are the same as the verified path except for the display EFI's FWSEC source.
- A true stock VBIOS obtained from SPI on a card with no existing registry override was not used in this machine's test; a stock-like reconstructed image was used for the builder test.
- Other ASUS/CMP 30HX VBIOS versions and other board vendors were not tested. No VBIOS version string gate exists, but the patch's layout and FWSEC metadata checks may reject them.
- The "卸载 / 清理" button was not run destructively on the verified machine; it would remove the current unlock chain.
- Driver versions other than 621.72 were not exercised. Drivers without `NvAPI_GPU_GetVbiosImage` cannot use v1.1.0 automatic extraction.
- No test on DVI output, dual 30HX, non-ASUS boards, or Windows 10.
- Secure Boot-on operation is not supported by this tool.

## Reproduce diagnostics

Run as administrator:

```powershell
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --diag
Get-Content C:\ProgramData\CMP30HX-Unlocker\diag.txt

# No system changes:
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --vbios-selftest C:\Temp\cmp30hx-selftest
Get-Content C:\Temp\cmp30hx-selftest\vbios-selftest.txt
```

`--diag` prints Boot entries, BootOrder/BootNext, Windows/old slots, ESP file presence, driver/VBIOS/display/BAR1/Gen3 status, EFI summaries, and task states (run elevated to see SYSTEM tasks reliably).
