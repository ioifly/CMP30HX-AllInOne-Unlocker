# Building

## Requirements

- Windows 10/11 x64.
- .NET Framework 4.x; the C# compiler at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.
- Windows PowerShell for `build.ps1`.
- At runtime, the U 盘救援盘 feature also uses Windows' built-in `Format-Volume` (Storage module) and `bcdboot.exe`. They are not bundled.
- At runtime, the v1.4.1 pre-unlock SM check loads the NVIDIA driver's `C:\Windows\System32\nvcuda.dll` through P/Invoke to read the current SM count. No CUDA Toolkit, Python, or extra DLL is bundled or required; if the driver exposes no usable CUDA interface the check falls back to EFI logs and reports that it could not read the CUDA SM count.
- No Visual Studio, .NET SDK, Python, Rust, Git, or network is needed to compile with the included assets. Rebuilding the display EFI itself additionally needs Rust 1.101.0 (`x86_64-pc-windows-gnu`), the `x86_64-unknown-uefi` target, Git, Python 3, the cmpunlocker source and firmware inputs; see the display-EFI README.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The script packs `assets\` into `build\assets.zip`, embeds it as `CMP30HX.assets.zip`, and compiles all `src\*.cs` as a 64-bit WinForms executable:

```text
dist\CMP30HX-Unlocker-AllInOne.exe
```

The project source is C# 5-compatible and targets .NET Framework 4.x. The app manifest requests administrator privileges. `/platform:x64` is required because runtime VBIOS extraction loads `System32\nvapi64.dll`.

## Assets and their provenance

The included binary assets are required for the one-click deployment:

- `assets/old/*` — legacy CMP30HXUnlocker EFI and TU116 payloads; see `THIRD_PARTY_NOTICES.md` (upstream has no LICENSE file).
- `assets/display/BOOTX64.EFI` — v1.4.0 display EFI built from `wen111222333/cmp30hx-display-unlock` (GPL-2.0) and its cmpunlocker baseline, with the runtime feature-switch patch. It reads `\EFI\30HX\FEATURES.CFG` at boot and contains a base NVIDIA FWSEC; at install time that base segment is located by prefix+SHA-256 and replaced with the FWSEC extracted from the current GPU's VBIOS.
- `assets/tools/Gen3Set.exe` — Gen3 setter from the display unlock project.
- `assets/tools/GPU-Z.exe` — unmodified TechPowerUp GPU-Z 2.69.0 from the legacy bundle. From v1.6.0 it is also extracted on demand to `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe` for manual VBIOS export.
- `assets/app.ico` — icon from the legacy package.

There is **no** bundled `display-override.rom` in v1.1.x–v1.4.x. The display override is generated during installation or USB rescue-disk creation from the VBIOS image read via NvAPI. The display-patch algorithm and constants live in `src/VbiosTools.cs`; its provenance is the GPL-2.0 display project listed above. The feature file is not a static asset; the installer and USB builder write it from the selected options.

## Runtime requirements for VBIOS extraction

- Default NVAPI source: NVIDIA driver exposing `NvAPI_GPU_GetVbiosImage` (tested with 621.72).
- v1.6.0 alternative file source: a `.rom/.bin` exported by the built-in GPU-Z (or another tool) that passes the same layout/PCI ID/PADCTL/FWSEC checks below. Device detection and deployment still require a working CMP 30HX driver, but this source does not call `NvAPI_GPU_GetVbiosImage`.
- The running VBIOS must be a 30HX Option ROM image for `10DE:2189` covering the patch/checksum region (0x4E000–0x4FE00 bytes; v1.1.1 pads missing trailing 0xFF bytes, e.g. real stock 326,656 B → 327,168 B) or a 1,047,040-byte full dump, with the expected 25 PADCTL sites and compatible FWSEC metadata.
- Only VBIOS `90.16.58.00.21` has been hardware-tested.

## Self-test

After building, an administrator can run:

```powershell
.\dist\CMP30HX-Unlocker-AllInOne.exe --vbios-selftest C:\Temp\cmp30hx-selftest
```

This extracts the embedded display EFI template, reads the current VBIOS via NvAPI, rebuilds the display override, extracts FWSEC, locates the base FWSEC segment by prefix/SHA-256, patches the EFI in memory, and writes a report. It does not write ESP or the registry. An optional third argument selects an on-disk VBIOS image instead of NVAPI.

## Runtime feature switches (v1.4.0)

- The feature flags are in `InstallOptions` (`Gen3`, `ReBar`, `Sm`, `Media`, `Display`) and `AppPaths.DisplayFeaturesPath`.
- `Installer.DeployEsp` writes `\EFI\30HX\FEATURES.CFG` with `TPC`, `MEDIA` and `DISPLAY` bits and synchronizes the old-EFI `tu116-tpc-unlock.txt`/`tu116-media.txt` markers.
- `Installer.ApplyRegistry` writes the display VBIOS and full display/RM profile only when `Display` is true. When false it removes `vbios` and `AppPaths.DisplayOutputDwords`, while retaining `EnableGpuFirmware=0`, `RmDisableGspLoad=1` and the Gen3 `RMPcieLinkSpeed` setting.
- `MainForm` loads the installed `config.ini` selection at startup; the U 盘启动 stage writes the same feature file.
- The display EFI reads the file before GPU mutation; a missing file keeps all three stages enabled. The source changes are the second patch documented below.

## Conflict detection, cleanup and uninstall (v1.3.0)

The `冲突检测` GUI button is compiled from `src/ConflictDialog.cs`, `src/ConflictScanner.cs`, `src/ConflictCleaner.cs` and `src/ConflictModels.cs`. There are no new binary assets or build dependencies:

- detection uses `UefiBoot` for firmware variables, `AppPaths` + the mounted ESP for ESP files, the Windows registry for services/run values/GPU hardware, PowerShell `Get-ScheduledTask` for scheduled tasks, and bounded directory/process scans;
- cleanup operations use `sc.exe`, PowerShell task cmdlets, `reg.exe`, direct file operations and `UefiBoot` writes;
- backups are written under `C:\ProgramData\CMP30HX-Unlocker\conflict-backup\` with a text manifest and copied files/registry exports/task XML/NVRAM snapshots.

The full uninstall path is in `Installer.Uninstall`. It removes all tasks, ESP project files/directories, firmware entries (raw `BootXXXX`/`BootOrder` plus `bcdedit` deletion of the BCD firmware-application entries), GPU profile values, the legacy `C:\ProgramData\cmp-display` directory and backups, then starts a detached PowerShell helper to self-delete the installation directory after process exit. Tests for these features used synthetic files, registry values, scheduled tasks, services, firmware entries and an ESP test directory; see [VERIFICATION.md](VERIFICATION.md).

## Pre-unlock safety checks (v1.4.1)

No asset, EFI or VBIOS change was made in v1.4.1. The new runtime code is ordinary C# 5-compatible source compiled by `build.ps1`:

- `src/SmCheck.cs` — P/Invokes `nvcuda.dll` (`cuInit`, `cuDeviceGetCount`, `cuDeviceGet`, `cuDeviceGetAttribute`) from `System32`, parses the latest `\EFI\40HX\LOGS\L*.LOG` and `\loader.log`, and `SmCheck.BuildSummary` produces the user-facing conclusion. The check is read-only.
- `src/SafetyWarnings.cs` — warning/confirmation text for GPU damage and DP/DVI port cleaning.
- `src/MainForm.cs` — persistent red warning label and the two Yes/No confirmation methods (default **No**), invoked before GUI install and before USB staging/formatting; also logs confirmation/cancellation.
- `src/Installer.cs` — logs the detection result and both warnings to `install.log`; silent CLI mode logs without prompting.

The `nvcuda.dll` interface is the installed NVIDIA driver's system runtime, not a redistributed library. Building requires no additional references beyond the existing .NET Framework 4.x assemblies. The verification harnesses are not part of the repository or release.

## USB-only deployment mode (v1.5.0)

No asset, EFI or VBIOS change was made in v1.5.0. The mode is implemented in C# and uses the existing embedded assets:

- `AppPaths.UsbDisplayEfiPath = "\EFI\CMP30HX-USB\BOOTX64.EFI"`; the internal `AppPaths.DisplayEfiPath = "\EFI\30HX\BOOTX64.EFI"` is unchanged. The USB path is unique because the legacy loader's chain-target pin scans every volume; using the internal path on the USB would let an inserted USB hijack the internal boot chain.
- `src/UsbRescue.cs` writes the display EFI and `chain-target.txt` using the USB-only path, removes any `\EFI\30HX\BOOTX64.EFI` collision, and routes all build messages to `Tools\usb-build.log` on the USB (no `install.log` or `C:\ProgramData` write). `UsbRescue.CreateCore` takes the non-removable override only for tests.
- `src/MainForm.cs` adds the `部署方式` radio group (`rdoSystem`/`rdoUsb`/`lblMode`), switches the primary button between system install and `一键写入 U 盘启动`, and uses the same `OnUsbRescue` flow before staging/formatting. `UsbRescueDialog` optionally takes the current internal-install state and shows the red warning when the machine already has a system deployment. The display-cleaning dialog has a USB-specific variant.
- `src/Program.cs` adds `--usb-build-silent <drive> [gen3=1,rebar=1,sm=1,media=1,display=1]`; `ParseUsbOptions` accepts comma/semicolon-separated `key=0|1`. A failed silent build writes a short diagnostic to `%TEMP%\CMP30HX-usb-build-error.txt` only.
- `src/UefiBoot.cs` adds `RemoveProjectEntriesWithBcdEdit` / `ProjectBcdEntriesPresent`: it parses `bcdedit /enum firmware`, finds entries whose description contains `CMP30HX`, and deletes them by GUID. `src/Installer.cs` calls this after raw UEFI cleanup so the firmware cannot restore the entry on the next boot.

The physical test used a 16 GB USB drive and verified that the build leaves the system snapshot unchanged. Pure USB boot was verified separately from the final internal deployment; see [VERIFICATION.md](VERIFICATION.md).

## Built-in GPU-Z VBIOS source (v1.6.0)

No new binary asset or build dependency was added in v1.6.0. The embedded GPU-Z 2.69.0 already shipped in `assets/tools/GPU-Z.exe`, and the new code is C# 5-compatible source compiled by `build.ps1`:

- `src/VbiosSource.cs` — `VbiosSourceImage`, `VbiosFileCheck`, `VbiosSource.Load(InstallOptions)` and `VbiosSource.CheckFile(path)`. It selects either the NVAPI running image (empty `InstallOptions.VbiosFilePath`) or a user-selected file, and runs `VbiosTools.NormalizeOptionRom`/`ExtractFwsec`/`BuildDisplayOverride` for validation. `InstallOptions.VbiosFilePath` is the only new option field.
- `src/GpuZTool.cs` — reads the existing `CMP30HX.assets.zip` manifest resource, finds `tools/GPU-Z.exe`, and extracts it to `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe` (reusing a same-size existing copy; writing via `GPU-Z.exe.new`). The app is admin-manifested and the extraction was verified elevated.
- `src/Installer.cs` — replaces the direct `NvApiVbios.Read()` block with `VbiosSource.Load(opt)`; logs the source, saves a file-source input as `vbios-gpuz-image.bin` (NVAPI remains `vbios-nvapi-image.bin`) and writes `vbios_source`/`vbios_source_file` in `config.ini` and `source=`/`source file=` in `vbios-build-info.txt`.
- `src/UsbRescue.cs` — uses the same `VbiosSource.Load(opt)` for staging, records the source in `rescue-build-info.txt` (`source=gpuz-file` and `source file=...`), and keeps the zero-system-write behavior unchanged.
- `src/Program.cs` — adds `--vbios-file <path>`/`--vbios-file=<path>` handling for `--install-silent` and the `--usb-build-silent` loop; without it both modes keep the default NVAPI source.
- `src/MainForm.cs` — adds the `VBIOS 提取方案` radio group, the “运行内置 GPU-Z 提取...” and “选择 .rom 文件...” buttons, file validation feedback, confirmation text and `OnOpenGpuZ` fallback to `GpuZTool.EnsureExecutable()`. The window client height increases to 844 px to fit the new group.

Build and validation:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file C:\Temp\cmp30hx-vbios.rom
.\dist\CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E --vbios-file C:\Temp\cmp30hx-vbios.rom
```

`CheckFile` accepts 327,168 B Option ROM, 1,047,040 B full dump (two identical 327,168 B copies), 0x4E000–0x4FE00 B running-image chains (padding trailing 0xFF), or (v1.7.0) any file containing a valid 30HX Option ROM at a 512-byte-aligned offset; it validates the three sum8 checksum blocks, then requires `10DE:2189`, 25 PADCTL sites/layout, and 40,432 B FWSEC with display-EFI-compatible metadata. Invalid files leave the UI in its prior source mode when picked interactively; CLI failures exit non-zero after validation (system mode) or write a short `%TEMP%\CMP30HX-usb-build-error.txt` diagnostic (USB mode).

GPU-Z 2.69.0 does **not** provide a usable automatic BIOS-save option: `/save`, `-savebios`, `/savebios` and `-save` created no file in the probe; only `-log` worked. The implementation therefore does not attempt to automate GPU-Z's window. Export remains a manual step inside GPU-Z (select the CMP 30HX, click Save BIOS, choose the destination); the tool then validates the selected file. The on-demand GPU-Z temp folder is not deleted automatically and GPU-Z may write its own settings there.

## Environment preflight, presets and rollback (v1.7.0)

No new binary asset, NuGet package, Rust build or reference-tool resource is needed in v1.7.0. The release is built entirely from C# 5-compatible source plus the existing embedded assets:

- `src/EnvCheck.cs` — defines `EnvCheckItem`/`EnvReport`/`EnvCheck`. It uses `GetFirmwareType` P/Invoke, registry reads, PowerShell WMI for BitLocker, `Get-ScheduledTask` filtering, and `PsUtil.MountEsp` plus a real temp-file write/read/delete for the system-mode ESP test. U盘 mode calls `EnvCheck.Run(false)` and skips the ESP write.
- `src/EnvCheckDialog.cs` — DPI-scaled read-only report dialog. The client area is 760×560 logical; all child coordinates scale with `Graphics.DpiX/96`.
- `src/BootGuardState.cs` — tolerant key=value config reader/writer for `guard_pending`, `boot_rollback`, `guard_backup`, `guard_install_utc_ticks`, `guard_old_slot`, `guard_old_slot_created`, `guard_last_confirm`, `guard_rollback_time/reason`; also writes/consumes `auto-rollback-notice.txt`.
- `src/RollbackTools.cs` — shared best-effort restoration: delete known project GPU values + `reg import`, ESP files copy/delete, task XML restore/remove via `schtasks`, BootOrder/BootNext restore/filter, created-slot deletion, task disable. Used by both `Installer` and `BootTask`.
- `src/Installer.cs` — `BackupConfiguration` now stores `config.ini` and `tool\CMP30HX-Unlocker.exe` in the backup; the install write section is wrapped in try/catch and calls `RollbackFailedInstall` on failure. `WriteConfig` writes the guard fields and `boot_rollback=0`. On success it clears stale `auto-rollback-notice.txt`.
- `src/BootTask.cs` — checks `boot_rollback`, validates `guard_pending` logs against `guard_install_utc_ticks`, marks `BOOT-GUARD CONFIRMED` or calls `PerformAutoRollback`. It uses the existing task/system privileges.
- `src/Program.cs` — runs `EnvCheck.Run(true)`/`ValidateOrThrow` before `--install-silent` and `EnvCheck.Run(false)`/`ValidateOrThrow` before `--usb-build-silent`.
- `src/VbiosTools.cs` — `ValidateChecksumBlocks` (three sum8 ranges) and `FindEmbeddedOptionRom` (512-byte-aligned scan with PCI/checksum checks); `NormalizeOptionRom` validates checksums for every normalized input.
- `src/MainForm.cs` — adds header `环境自检` button, stable/full preset buttons in the feature group, `_lastEnvReport`, `_bootRollback`, preflight calls and failure dialogs, rollback notice consumption, and related enable/log text. The window height remains 844 logical px.

Build commands are unchanged:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\CMP30HX-Unlocker-AllInOne.exe --install-silent
.\dist\CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E --vbios-file C:\Temp\cmp30hx-vbios.rom
```

The repository also has a compile-time-only rollback test hook in `Installer.cs`:

```csharp
#if CMP30HX_TEST
if (Environment.GetEnvironmentVariable("CMP30HX_TEST_FAIL_AFTER_BOOTNEXT") == "1")
    throw new InvalidOperationException("CMP30HX_TEST injected failure after BootNext (test build only)");
#endif
```

`build.ps1` does not define `CMP30HX_TEST`; to reproduce the test, compile the same sources with csc `/define:CMP30HX_TEST` and set the environment variable. This hook is absent from release binaries and must not be added to the normal build. Verification commands, snapshot comparisons and expected output are in [VERIFICATION.md](VERIFICATION.md).

Requirements for v1.7.0 remain Windows 10/11 x64, .NET Framework 4.x, Windows PowerShell, and an administrator token. `GetFirmwareType` is available on supported Windows 10/11 builds; BitLocker WMI may be unavailable/denied on some systems, in which case the check is a warning, not a hard failure. `EnvCheckDialog` scales coordinates using the current DPI; do not remove the scaling when changing the layout.

**Do not copy the community reference tool's EFI/ROM resources or decompiled code into the repository.** No license/provenance for those files was supplied. The release intentionally does not include `efi_dp_gen3.efi`, `efi_flr.efi`, `efi_guard.efi` or `stock_2e.rom`; the tested old-EFI/display-EFI assets under `assets/old` and `assets/display` remain the firmware inputs.

## USB boot/rescue builder

The GUI modes `U盘启动` and `U盘救援` are compiled from `src/UsbRescue.cs` and `src/UsbRescueDialog.cs`.

Runtime path:

1. Resolve the VBIOS through `VbiosSource.Load(opt)` (NVAPI or a selected GPU-Z-exported file) and build the display EFI/FWSEC, exactly as the installer does. This is done in a staging tree before the U 盘 is formatted; the stage also gets the selected feature file and old-EFI markers.
2. Quick-format the selected removable volume as FAT32 (`Format-Volume`).
3. Run `bcdboot <Windows> /s <Drive>: /f UEFI` to create Windows Boot Manager/BCD on the U 盘. `/s` avoids creating a firmware boot entry.
4. Copy the staged legacy EFI chain, markers, `EFI\30HX\FEATURES.CFG`, tool copy and readme over the volume; the display EFI is at `\EFI\CMP30HX-USB\BOOTX64.EFI`.
5. Verify required files and write the build log to `Tools\usb-build.log` on the USB.

The feature was tested on a temporary VHD (FAT32/MBR) in v1.2.0 and on a physical 16 GB USB drive with a real UEFI boot in v1.5.0. The pure USB boot and internal-deployment coexistence results are in [VERIFICATION.md](VERIFICATION.md). The original working files can be inspected on the U 盘:

```text
\Tools\rescue-build-info.txt
\Tools\usb-build.log
\USB_RESCUE_README.txt
```

To check the generated Windows Boot Manager store after creation (use the actual USB drive letter):

```powershell
bcdedit /store X:\EFI\Microsoft\Boot\BCD /enum
```

## Rebuilding the display EFI from source

To rebuild the display EFI itself from source, follow `third_party/cmp30hx-display-unlock/efi/README.md`. It needs the user's stock VBIOS (for FWSEC), nv-uefi-unlocker v2.3.0-rc5 booter assets, cmpunlocker at commit `dcdf63d9bce3000fe796f1b6d14155a44da5049d`, and both included patches (`cmpunlocker-30hx-display.patch` and `cmpunlocker-30hx-features.patch`). Those firmware inputs and the Rust toolchain are not included in `third_party/`. The tested feature build used Rust 1.101.0 and produced a 549,376-byte EFI; the C# tool locates the base FWSEC by content because its offset differs from the base build.

## Upstream source copies

- `third_party/cmp30hx-display-unlock/` — GPL-2.0 display-unlock repository, including its patch, scripts and tools.
- `third_party/cmpunlocker-upstream-dcdf63d/` — MIT cmpunlocker baseline at commit `dcdf63d9...`, source files only (firmware/binary files stripped). Refer to its README for its upstream build environment.
