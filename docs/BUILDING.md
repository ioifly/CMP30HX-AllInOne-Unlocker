# Building

## Requirements

- Windows 10/11 x64.
- .NET Framework 4.x; the C# compiler at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.
- Windows PowerShell for `build.ps1`.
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

There is **no** bundled `display-override.rom` in v1.1.x. The display override is generated during installation from the VBIOS image read via NvAPI. The display-patch algorithm and constants live in `src/VbiosTools.cs`; its provenance is the GPL-2.0 display project listed above.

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

## Rebuilding the display EFI from source

To rebuild the display EFI itself from source, follow `third_party/cmp30hx-display-unlock/efi/README.md`. It needs the user's stock VBIOS (for FWSEC), nv-uefi-unlocker v2.3.0-rc5 booter assets, and the cmpunlocker source at commit `dcdf63d9bce3000fe796f1b6d14155a44da5049d` plus the included patch. Those firmware inputs are not included in `third_party/`.

## Upstream source copies

- `third_party/cmp30hx-display-unlock/` — GPL-2.0 display-unlock repository, including its patch, scripts and tools.
- `third_party/cmpunlocker-upstream-dcdf63d/` — MIT cmpunlocker baseline at commit `dcdf63d9...`, source files only (firmware/binary files stripped). Refer to its README for its upstream build environment.
