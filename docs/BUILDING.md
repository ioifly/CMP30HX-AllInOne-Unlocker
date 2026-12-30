# Building

## Requirements

- Windows 10/11 x64.
- .NET Framework 4.x; the C# compiler at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.
- Windows PowerShell for `build.ps1`.
- At runtime, the U 盘救援盘 feature also uses Windows' built-in `Format-Volume` (Storage module) and `bcdboot.exe`. They are not bundled.
- No Visual Studio, .NET SDK, Python, Rust, Git, or network is needed to compile with the included assets.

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
- `assets/display/BOOTX64.EFI` — display unlock EFI template built from `wen111222333/cmp30hx-display-unlock` (GPL-2.0) and its cmpunlocker baseline. It contains an NVIDIA FWSEC; at install time the FWSEC segment is replaced with the FWSEC extracted from the current GPU's VBIOS.
- `assets/tools/Gen3Set.exe` — Gen3 setter from the display unlock project.
- `assets/tools/GPU-Z.exe` — unmodified TechPowerUp GPU-Z from the legacy bundle.
- `assets/app.ico` — icon from the legacy package.

There is **no** bundled `display-override.rom` in v1.1.x–v1.3.x. The display override is generated during installation or USB rescue-disk creation from the VBIOS image read via NvAPI. The display-patch algorithm and constants live in `src/VbiosTools.cs`; its provenance is the GPL-2.0 display project listed above.

## Runtime requirements for VBIOS extraction

- NVIDIA driver exposing `NvAPI_GPU_GetVbiosImage` (tested with 621.72).
- The running VBIOS must be a 30HX Option ROM image for `10DE:2189` covering the patch/checksum region (0x4E000–0x4FE00 bytes; v1.1.1 pads missing trailing 0xFF bytes, e.g. real stock 326,656 B → 327,168 B) or a 1,047,040-byte full dump, with the expected 25 PADCTL sites and compatible FWSEC metadata.
- Only VBIOS `90.16.58.00.21` has been hardware-tested.

## Self-test

After building, an administrator can run:

```powershell
.\dist\CMP30HX-Unlocker-AllInOne.exe --vbios-selftest C:\Temp\cmp30hx-selftest
```

This extracts the embedded display EFI template, reads the current VBIOS via NvAPI, rebuilds the display override, extracts FWSEC, patches the EFI in memory, and writes a report. It does not write ESP or the registry. An optional third argument selects an on-disk VBIOS image instead of NVAPI.

## Conflict detection, cleanup and uninstall (v1.3.0)

The `冲突检测` GUI button is compiled from `src/ConflictDialog.cs`, `src/ConflictScanner.cs`, `src/ConflictCleaner.cs` and `src/ConflictModels.cs`. There are no new binary assets or build dependencies:

- detection uses `UefiBoot` for firmware variables, `AppPaths` + the mounted ESP for ESP files, the Windows registry for services/run values/GPU hardware, PowerShell `Get-ScheduledTask` for scheduled tasks, and bounded directory/process scans;
- cleanup operations use `sc.exe`, PowerShell task cmdlets, `reg.exe`, direct file operations and `UefiBoot` writes;
- backups are written under `C:\ProgramData\CMP30HX-Unlocker\conflict-backup\` with a text manifest and copied files/registry exports/task XML/NVRAM snapshots.

The full uninstall path is in `Installer.Uninstall`. It removes all tasks, ESP project files/directories, firmware entries, GPU profile values, the legacy `C:\ProgramData\cmp-display` directory and backups, then starts a detached PowerShell helper to self-delete the installation directory after process exit. Tests for these features used synthetic files, registry values, scheduled tasks, services, firmware entries and an ESP test directory; see [VERIFICATION.md](VERIFICATION.md).

## USB boot/rescue builder

The GUI button `U盘救援` is compiled from `src/UsbRescue.cs` and `src/UsbRescueDialog.cs`.

Runtime path:

1. Read the currently running VBIOS and build the display EFI/FWSEC, exactly as the installer does. This is done in a staging tree before the U 盘 is formatted.
2. Quick-format the selected removable volume as FAT32 (`Format-Volume`).
3. Run `bcdboot <Windows> /s <Drive>: /f UEFI` to create Windows Boot Manager/BCD on the U 盘. `/s` avoids creating a firmware boot entry.
4. Copy the staged legacy EFI chain, markers, tool copy and readme over the volume.
5. Verify required files and log `[USB]` messages to `install.log`.

The feature has been tested on a temporary VHD (FAT32/MBR) for the format, bcdboot, chain-copy and BCD-file steps. A physical USB drive and a real USB UEFI boot have not yet been tested. The original working files can be inspected on the U 盘:

```text
\Tools\rescue-build-info.txt
\USB_RESCUE_README.txt
```

To check the generated Windows Boot Manager store after creation (use the actual USB drive letter):

```powershell
bcdedit /store X:\EFI\Microsoft\Boot\BCD /enum
```

## Rebuilding the display EFI from source

To rebuild the display EFI itself from source, follow `third_party/cmp30hx-display-unlock/efi/README.md`. It needs the user's stock VBIOS (for FWSEC), nv-uefi-unlocker v2.3.0-rc5 booter assets, and the cmpunlocker source at commit `dcdf63d9bce3000fe796f1b6d14155a44da5049d` plus the included patch. Those firmware inputs are not included in `third_party/`.

## Upstream source copies

- `third_party/cmp30hx-display-unlock/` — GPL-2.0 display-unlock repository, including its patch, scripts and tools.
- `third_party/cmpunlocker-upstream-dcdf63d/` — MIT cmpunlocker baseline at commit `dcdf63d9...`, source files only (firmware/binary files stripped). Refer to its README for its upstream build environment.
