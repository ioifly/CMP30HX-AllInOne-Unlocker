# Verification

Test environment:

- Windows 11 Pro (10.0.26300), UEFI, Secure Boot off.
- ASUS/NVIDIA CMP 30HX (TU116, `10DE:2189`), VBIOS `90.16.58.00.21`.
- Intel iGPU as secondary display.
    - Driver used during the tests: 32.0.16.2172 (621.72 RainCandy/CMP modified). The app does not check driver version, but runtime VBIOS extraction requires the driver to expose `NvAPI_GPU_GetVbiosImage`.

## v1.1.1 real stock VBIOS path (2026-12-30)

After the v1.1.0 install, the system was rebooted without an active display profile/`vbios` override. NVAPI returned the stock running-image chain:

- 326,656 B, SHA-256 `3ac7eb34db58a62daf90cfc95ee7f92133852828f3671a7923582fcd92131272`.
- The v1.1.0 installer rejected this length (it only accepted 327,168 or 1,047,040 bytes). This was fixed in v1.1.1.
- v1.1.1 pads the missing trailing 512 bytes with 0xFF. The padded 327,168-byte image SHA-256 is `107fab88d5c6f51a345bf0fe9ce7b3941631b43ed4ef80b7a7c5ba3e4b3a6d46`, matching the known ASUS CMP 30HX 90.16.58.00.21 stock Option ROM.
- The display override rebuilt from this real stock image has SHA-256 `585ecb87...`; PADCTL sites to patch = 25 (already-patched = 0).
- FWSEC extracted from the stock image: 40,432 B, SHA-256 `f63a4c7b...`; metadata matched the display EFI.
- `--vbios-selftest` (v1.1.1, real stock input via NVAPI) returned success.
- `--install-silent` (v1.1.1) returned 0. `config.ini` recorded:
  - `version=1.1.1`;
  - `vbios_base_sha256=107fab88...`;
  - `vbios_override_sha256=585ecb87...`.
- After install, the elevated task/registry check showed:
  - `CMP30HX-ChainBootNext` Ready, SYSTEM, action `CMP30HX-Unlocker.exe --boot-task`;
  - `CMP30HX-Gen3Speed` Ready, action `Gen3Set.exe --gen 3 --wait 30`;
  - `CMP30HX-DisplayBootNext` Disabled (legacy);
  - GPU class key `0001`: `vbios` length 327,168, `EnableGpuFirmware=0`, `RmDisableGspLoad=1`, `RMPcieLinkSpeed=5`;
  - the installer log reports reuse of firmware entry Boot0001 and one-shot `BootNext=Boot0001`.
- A reboot was still required to load the new display override; it was not performed automatically as part of this verification.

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
- The v1.1.0 boot path was **not** reboot-tested again at the time of that build. v1.1.0 did not change the boot chain/UEFI scripts except replacing the display EFI's FWSEC (which was identical to the baseline in this test).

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

- v1.1.1 was installed from the real stock VBIOS state and its VBIOS/override/selftest pipeline was validated, but the final reboot that loads the generated override had not yet been performed when this document was written.
- Other 30HX boards / VBIOS versions were not tested; v1.1.x accepts structurally matching image chains but only 90.16.58.00.21 is hardware-validated.
- Other ASUS/CMP 30HX VBIOS versions and other board vendors were not tested. No VBIOS version string gate exists, but the patch's layout and FWSEC metadata checks may reject them.
- The "卸载 / 清理" button was not run destructively on the verified machine; it would remove the current unlock chain.
- Driver versions other than 621.72 were not exercised. Drivers without `NvAPI_GPU_GetVbiosImage` cannot use v1.1.x automatic extraction.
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
