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

The script packs `assets\` into `build\assets.zip` and embeds it as `CMP30HX.assets.zip`, then compiles all `src\*.cs` into:

```text
dist\CMP30HX-Unlocker-AllInOne.exe
```

The project source is C# 5-compatible and targets .NET Framework 4.x WinForms. The app manifest requests administrator privileges.

## Assets and their provenance

The included binary assets are required for the one-click deployment:

- `assets/old/*` — legacy CMP30HXUnlocker EFI and TU116 payloads; see `THIRD_PARTY_NOTICES.md` (upstream has no LICENSE file).
- `assets/display/BOOTX64.EFI` — display unlock EFI built from `wen111222333/cmp30hx-display-unlock` (GPL-2.0) and its cmpunlocker baseline; the binary includes NVIDIA firmware slices.
- `assets/display/display-override.rom` — VBIOS 90.16.58.00.21 display override (327,168 bytes).
- `assets/tools/Gen3Set.exe` — Gen3 setter from the display unlock project.
- `assets/tools/GPU-Z.exe` — unmodified TechPowerUp GPU-Z from the legacy bundle.
- `assets/app.ico` — icon from the legacy package.

To rebuild the display EFI from source, follow `third_party/cmp30hx-display-unlock/efi/README.md`. It needs the user's stock VBIOS (for FWSEC), nv-uefi-unlocker v2.3.0-rc5 booter assets, and the cmpunlocker source at commit `dcdf63d9bce3000fe796f1b6d14155a44da5049d` plus the included patch. Those firmware inputs are not included in `third_party/`.

## Upstream source copies

- `third_party/cmp30hx-display-unlock/` — GPL-2.0 display-unlock repository, including its patch, scripts and tools.
- `third_party/cmpunlocker-upstream-dcdf63d/` — MIT cmpunlocker baseline at commit `dcdf63d9...`, source files only (firmware/binary files stripped). Refer to its README for its upstream build environment.
