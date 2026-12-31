# Architecture

## Boot chain

```text
firmware BootNext
        │
        ▼
\EFI\CMP30HX\CMP30HX.EFI              旧版 CMP30HX Unlocker EFI (legacy asset)
        │  reads \tx.ini, \tu116-*.txt, \chain-target.txt
        ▼
\EFI\30HX\BOOTX64.EFI                 显示 EFI (built from cmpunlocker + display patch + feature patch)
        │  reads \EFI\30HX\FEATURES.CFG; optional TPC/video/display stages; HANDOFF_READY
        ▼
\EFI\Microsoft\Boot\bootmgfw.efi      Windows Boot Manager
```

- 旧 EFI 的 `tu116-gen3.txt`、`tu116-rebar.txt`、`tu116-tpc-unlock.txt`、`tu116-media.txt` 控制 Gen3/ReBAR/TPC 开核/视频。v1.4.0 起五项功能都可在 GUI 取消；TPC/media marker 与显示 EFI 的 `\EFI\30HX\FEATURES.CFG` 同步。
- `chain-target.txt` 指向显示 EFI。旧 EFI 加载它；显示 EFI 完成显示 bring-up 后再链 Windows。
- 显示 EFI 从 `\EFI\30HX\FEATURES.CFG` 读取 `TPC`、`MEDIA`、`DISPLAY` 三个位（文件缺失时全部为 `1`，保持旧行为）。`DISPLAY=0` 时显示 EFI 仍完成 fuse 交接和 Windows 链加载，但跳过 TU116 显示阶段。
- 显示关闭时安装器不写入 `vbios` 覆盖和显示专用 RM 键，但保留 CPU-RM/GSP-off 与 Gen3 设置；因此 30HX 不再输出画面，Windows 需要核显或第二显卡显示。

### Runtime feature file

`\EFI\30HX\FEATURES.CFG` (exact file content; comments are not supported):

```text
CMP30HX_FEATURES_V1
TPC=1
MEDIA=1
DISPLAY=1
```

`TPC`, `MEDIA` and `DISPLAY` control the 24 SM TPC unlock, NVDEC/NVENC fuse unlock and TU116 DP/DVI display stage respectively.

The display EFI prints `CMPUNLOCKER-FEATURES: POLICY ...`, `CMPUNLOCKER-FEATURES: tpc=... media=... display=...` and a post-stage `FUSE_FEATURES ... ndec_opt=... nvenc_opt=... video_opt=...` record. The code is in the v1.4.0 `cmpunlocker-30hx-features.patch`; details are in `third_party/cmp30hx-display-unlock/efi/README.md`.

## Windows tasks and guard

### `CMP30HX-ChainBootNext`

- Principal: SYSTEM; trigger: AtStartup + 8 s.
- Action: `CMP30HX-Unlocker.exe --boot-task`.
- On each boot:
  1. Check `config.ini` exists, mount ESP.
  2. Check `\EFI\30HX\BOOTX64.EFI`、`\EFI\CMP30HX\CMP30HX.EFI`、`\tx.ini`、`\chain-target.txt` present/正确。
  3. Read newest `\EFI\40HX\LOGS\L*.LOG`; require `HANDOFF_READY` and modification time within 5 minutes before OS boot time.
  4. If all pass, `BootNext = 旧版 CMP30HX Unlocker` 启动项; otherwise set `BootNext = Windows Boot Manager`.
- This prevents boot loops if the EFI chain fails. The guard is no substitute for a rescue display port.

### `CMP30HX-Gen3Speed`

- Action: `Gen3Set.exe --gen 3 --wait 30`.
- Uses the NVIDIA RM escape interface (`\\.\NvAdminDevice`) to request PCIe Gen3 after the driver is ready.
- Verified via `LastTaskResult=0` and RM status in tests.

## Installer sequence (v1.1.1 base; v1.4.0 adds feature switches; v1.4.1 adds safety prechecks; v1.6.0 adds VBIOS source selection; v1.7.0 adds transactions and guard fields)

In v1.4.1 the GUI performs two safety confirmations before calling `Installer.Install` (see "Pre-unlock safety checks" below); v1.7.0 adds an environment preflight before them. The silent CLI path runs EnvCheck and skips interactive dialogs but still logs the detection and warnings. The numbered deployment sequence:

1. Validate admin rights, CMP 30HX (`10DE:2189`) display class key, Secure Boot off, and the display driver.
2. Extract embedded assets (legacy EFI/payloads, display EFI template, tools, licenses) to a staging directory.
3. Resolve the VBIOS input through `VbiosSource.Load(opt)` (`src/VbiosSource.cs`): with an empty `opt.VbiosFilePath`, read the **currently running VBIOS** with `NvAPI_GPU_GetVbiosImage` (via `System32\nvapi64.dll`; see `src/NvApi.cs`); with a file path, read that GPU-Z-exported `.rom/.bin` and record it as `gpuz-file`. Both paths then use the same normalization/validation pipeline.
4. Normalize the VBIOS image to the 327,168-byte Option ROM layout. A NVAPI running-image chain can be shorter than the full Option ROM (real stock images are 326,656 B); the installer pads the missing trailing bytes with 0xFF. A 1,047,040-byte full dump is also accepted via extraction at 0x28600; v1.7.0 also scans any other file at 512-byte offsets for a valid 327,168-byte 30HX Option ROM. Validate PCI ID `10DE:2189`, the 25 PADCTL sites, FWSEC and the three sum8 checksum blocks.
5. Extract the 40,432-byte FWSEC from that Option ROM (for the table/code+data layout) and check its metadata against the display-EFI loader constants.
6. Rebuild the 327,168-byte display override from the same Option ROM using the C# port of the display project's patch set.
7. Locate and patch the FWSEC bytes inside the display EFI template by its pinned prefix and SHA-256 (the v1.4.0 EFI places the base segment at `0x6B2F0`; no fixed offset is assumed).
8. Mount ESP, create the pre-install backup (registry export, Boot variables, ESP files, task XMLs, old config and old installed exe), then find/reuse the legacy CMP30HX Unlock boot entry. v1.7.0 wraps the entry lookup and all subsequent writes in a transaction.
9. Save the generated VBIOS/FWSEC/EFI artifacts to the backup folder.
10. Copy the app, tools and licenses into `C:\ProgramData\CMP30HX-Unlocker\`.
11. Write the patched display EFI, feature file and markers to ESP. Write the generated display override and full display/RM profile only when `DISPLAY=1`; when `DISPLAY=0`, remove `vbios` and the display-only RM keys while keeping the CPU-RM/GSP-off and Gen3 settings.
12. Install/refresh the SYSTEM tasks, write `config.ini` (including all five feature switches, `vbios_source`, `guard_pending=1`, `guard_backup`, `guard_install_utc_ticks`, `guard_old_slot`, `guard_old_slot_created` and existing rollback state), set one-shot `BootNext` to the legacy unlock entry, and remove staging. If any write after the backup fails, the catch calls `RollbackFailedInstall` and throws.

The installer does not install or modify a driver, does not flash the VBIOS/SPI, and does not write OTP/fuses.

## Pre-unlock safety checks (v1.4.1)

- `src/SmCheck.cs` implements a read-only `SmCheck.Detect(espRoot)`:
  - queries the current SM count through `System32\nvcuda.dll` (`cuInit` → device → `cuDeviceGetAttribute(..., CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT=16, ...)`); no CUDA Toolkit is bundled and no GPU configuration call is made;
  - reads the newest `\EFI\40HX\LOGS\L*.LOG` for `FUSE_SHADOWS ... sms=`, `FUSE_FEATURES ... tpc=` and parses `\loader.log` for `TPC-UNLOCK` lines including the `GPCn detected disabled TPC mask=0x...` mask and the `TPC-UNLOCK: POST` state;
  - builds a `SmCheckResult` with CUDA/EFI SM counts, the disabled TPC/SM counts, the mask text, whether the EFI/loader evidence is available, and a human-readable summary. It treats 22 SM as masked cores, 24 SM with a mask as currently unlocked, 24 SM without readable logs as ambiguous, and reports a failure if neither CUDA nor EFI logs can be read.
- `src/SafetyWarnings.cs` holds the GPU-damage warning, the display-connector cleaning warning and the two confirmation texts. The warnings are advisory; the detection is not a physical fuse readout.
- `MainForm.ConfirmSmUnlockSafety` (only when `chkSm` is checked) shows the detection summary plus the damage warning; `ConfirmDisplayCleaningSafety` (only when `chkDisplay` is checked) shows the cleaning warning. Both use Yes/No with the default button set to **No**, and both are called by `OnInstall` before the deployment summary and by `OnUsbRescue` after drive selection but before staging/formatting. A No answer aborts with no writes.
- `Installer.Install` repeats the SM detection and appends the detection summary, the GPU-damage warning and the display-cleaning warning to `install.log` when the corresponding option is enabled. The `--install-silent` CLI does not show dialogs; it logs the same information with a note that the GUI requires confirmation.
- The main form adds a persistent red safety label beside the feature checkboxes and logs a safety line at startup. Completion messages remind the user to power off and clean connectors before the next boot and to stop if instability appears.

## Environment preflight, presets and rollback (v1.7.0)

### Environment checks

`src/EnvCheck.cs` and `src/EnvCheckDialog.cs` add purely advisory/preflight checks without modifying the boot chain:

- admin (`Installer.IsAdministrator`), Windows firmware type via `GetFirmwareType` (UEFI expected), Secure Boot registry value, CMP 30HX display class key, BitLocker via WMI `Win32_EncryptableVolume` protection/conversion codes, and enabled scheduled tasks matching `40HX|P104|P2UNLOCK|PSeries`;
- in system mode only, `PsUtil.MountEsp` plus a real write-read-delete of `\EFI\cmp30hx_envcheck_<guid>.tmp` and a 64 MB free-space check; on USB mode the corresponding report item explicitly says the internal ESP is not tested/written;
- `EnvCheck.ValidateOrThrow` throws on Fail for silent CLI. GUI system install runs the check before safety confirmations; GUI USB mode runs it after drive selection and before formatting. Fail blocks deployment; Warn is repeated in the deployment confirmation and logged.
- BitLocker is advisory only; there is no automatic suspend/resume. Conflicting tasks are reported but not paused/deleted in v1.7.0. The check does not perform a GPU driver sanity test beyond registry presence.
- The dialog scales its client coordinates with the system DPI exactly like `MainForm` (760×560 logical => 1140×840 at 150%).

`MainForm.ApplyStablePreset` sets Gen3/ReBAR/Display on and SM/Media off; `ApplyFullPreset` sets all five on. The preset buttons only change UI state—no write happens until deployment is confirmed. Default startup state remains all-on.

### Install transaction

`Installer.BackupConfiguration` now also saves `config.ini` and `tool\CMP30HX-Unlocker.exe` (when present) alongside the existing GPU registry export, ESP files, task XMLs and boot variables. It is called before `EnsureOldEntry`.

After that, the code from `EnsureOldEntry` through `SetBootNext` is inside a try/catch. On exception, `Installer.RollbackFailedInstall` calls `RollbackTools`:

- `DeleteManagedGpuValues` deletes `vbios` plus the 17 names in `AppPaths.DisplayProfileDwords`; `reg import` of `gpu-class.reg` then restores the snapshot. Deleting first is necessary because `reg import` does not remove values absent from the export.
- `RestoreEspFromBackup` copies backed-up files and deletes managed files that did not exist in the snapshot.
- `RestoreTasksFromBackup` re-registers old task XML or removes tasks absent before.
- `RestoreBootVarsFromBackup` restores `BootOrder`/`BootNext`; `DeleteBootSlotIfCreated` removes a newly created `BootXXXX`.
- Previous config and installed exe are restored from the backup, or newly created ones are deleted (deletion can fail if the exe is running; that is logged).
- The backup/install log and VBIOS build artifacts are deliberately not removed. The error includes the original exception and whether rollback completed.

If rollback itself fails, the original exception is logged and a user-facing message directs to “卸载 / 清理”. There is no cross-process install journal: this is best-effort in-process rollback, not crash recovery.

### First-boot guard

`src/BootGuardState.cs` reads/edits the installed `config.ini` with comments preserved. `src/RollbackTools.cs` shares the same restore helpers used by the install transaction. `BootTask.Run` behavior after v1.7.0:

1. If `boot_rollback=1`, immediately set `BootNext` to Windows and log `ROLLBACK_ACTIVE`—never re-arm the old chain; return.
2. If `guard_pending=1`, the normal handoff check additionally requires the latest display EFI log's UTC write time to be newer than `guard_install_utc_ticks`. A log from an earlier boot within the five-minute window is not accepted.
3. If the handoff is valid and the old boot slot exists, `MarkBootConfirmed` sets `guard_pending=0`, `boot_rollback=0`, records `guard_last_confirm`, deletes any stale rollback notice, and the task arms `BootNext` to the old unlock slot.
4. If `guard_pending=1` and the handoff/slot check fails, `PerformAutoRollback`:
   - `RestoreGpuRegistryFromBackup` (same delete-then-import semantics), logging `registryRestored`;
   - restores backup Boot variables and filters all entries whose description contains `CMP30HX` from `BootOrder` while keeping Windows present;
   - `UefiBoot.ArmWindowsFallback()` sets `BootNext` to Windows Boot Manager;
   - deletes a newly created old boot slot if `guard_old_slot_created=1`;
   - disables `CMP30HX-Gen3Speed`; leaves `CMP30HX-ChainBootNext` as fallback guard;
   - `BootGuardState.MarkRollback` writes `boot_rollback=1`, `guard_pending=0`, rollback time/reason; `WriteNotice` creates `auto-rollback-notice.txt`;
   - `MainForm.CheckAutoRollbackNotice` consumes the notice once on startup and shows a warning; `MainForm.UpdateModeUi` shows red rollback status while `boot_rollback=1`.

Limitations: this only covers the first boot after install and the launch state that follows it. It is not a Windows Code-43 auto-heal, not a multi-boot NVRAM watchdog (the reference tool has a separate pre-OS `efi_guard.efi`/Nvram counter design, which this project did not adopt), and does not roll back previous installed exe changes after a boot failure. If the registry restore fails, the tool still stops the unlock chain so Windows can boot; details go to `boot-task.log`.

## USB boot builder (v1.2.0; v1.5.0 adds USB-only deployment mode)

Since v1.5.0 the main deployment-mode selector has `U盘启动` (write the USB only, no system changes) alongside system installation. The existing `U盘救援` button is a shortcut that selects USB mode and runs the same `UsbRescue.Create` flow. After an explicit drive selection, v1.7.0 runs the environment check with `includeEspWriteTest=false`; then the GUI calls the two safety confirmations when SM/display are checked, before staging and formatting. The required sequence is:

1. Validate that the process is elevated and the target is a removable volume with a drive letter (except for the internal test-only non-removable override). v1.7.0's read-only environment check runs in the GUI before staging and in `--usb-build-silent` before option parsing; it never tests/writes the internal ESP. `UsbRescue.CreateCore` itself still performs its existing elevation and volume checks for direct/test callers.
2. Build and validate the complete staging tree **before** touching the USB:
   - obtain the VBIOS through `VbiosSource.Load(opt)` (default NVAPI running image, or the selected GPU-Z-exported file) and normalize it;
   - extract FWSEC and rebuild the display override;
   - patch the display EFI template with that FWSEC;
   - write `\EFI\30HX\FEATURES.CFG` from the current GUI options and synchronize the TPC/media markers;
   - write the legacy EFI at both `\EFI\Boot\BOOTX64.EFI` and `\EFI\CMP30HX\CMP30HX.EFI`;
   - write the rebuilt display EFI to the USB-only path `\EFI\CMP30HX-USB\BOOTX64.EFI` (`AppPaths.UsbDisplayEfiPath`) and a `chain-target.txt` pointing to that path. The internal deployment keeps `\EFI\30HX\BOOTX64.EFI`;
   - copy the legacy payloads, markers, `tx.ini`, and the staged display EFI chain;
   - include a copy of the running tool, licenses, build info, and a USB readme.
3. Format the selected USB volume as FAT32 (Windows `Format-Volume`, quick format, label `CMP30HX`).
4. Run `bcdboot <Windows> /s <Drive>: /f UEFI` to write the Windows Boot Manager/BCD to the USB. The `/s` option targets a custom volume and does **not** add a firmware boot entry; this was verified with a before/after firmware boot-manager enumeration on a temporary VHD.
5. Copy the staged chain over the USB volume. The stage has no `\EFI\Microsoft`, so the bcdboot-generated Windows Boot Manager/BCD is preserved.
6. Verify the required files and `chain-target.txt`; log the result. All session messages are written to `Tools\usb-build.log` on the USB at the end (and a failure line if formatting already happened); the builder does not write `install.log` or create `C:\ProgramData\CMP30HX-Unlocker`.

The resulting USB boot flow is:

```text
firmware USB boot (or generic \EFI\Boot fallback)
  └─ \EFI\Boot\BOOTX64.EFI               legacy unlock EFI
        └─ \EFI\CMP30HX-USB\BOOTX64.EFI  display unlock EFI (USB-only path)
              └─ \EFI\Microsoft\Boot\bootmgfw.efi   Windows Boot Manager from the USB
                    └─ \Windows\system32\winload.efi  installed Windows (BCD osdevice = C:)
```

The exclusive display path is required because the legacy loader's `chain-target.txt` pin tries the target on **every volume first**. If the USB also wrote `\EFI\30HX\BOOTX64.EFI`, an inserted USB could be selected by the internal legacy EFI, causing the USB display EFI/USB BCD to take over the internal boot and rewriting firmware boot entries. The internal installer keeps `\EFI\30HX\BOOTX64.EFI`; the USB only contains `\EFI\CMP30HX-USB\BOOTX64.EFI`. With this separation, the internal chain still boots from the internal ESP when the USB is inserted (verified: USB logs unchanged, active BCD Q:).

The display EFI's `handoff.rs` prefers `\EFI\Microsoft\Boot\bootmgfw.efi` on its own volume, which is why the USB gets a bcdboot-generated copy. If that file is absent, the display EFI can search other volumes, but the flow deliberately makes the USB self-contained.

The builder writes no UEFI Boot variables (`BootXXXX`, `BootOrder`, `BootNext`), does not write the internal ESP and does not create or modify `C:\ProgramData\CMP30HX-Unlocker`. It does not write the Windows registry VBIOS override or Windows startup tasks; those remain part of the existing internal installation. The USB boot chain still includes the display EFI when `DISPLAY=0` because that image also performs the fuse/Windows handoff; its display stage is skipped by the feature file. A Windows system partition that cannot boot cannot be repaired by this USB; the USB only provides a boot chain into an otherwise available Windows installation.

### USB-only mode behavior (v1.5.0)

- The USB builder exposes the same `AppPaths.UsbDisplayEfiPath` constant used by its verification. The legacy EFI chain still reads `\EFI\30HX\FEATURES.CFG` from the USB root; the display EFI runs from its USB-only directory.
- Pure USB boot (no internal deployment) was tested on a physical 16 GB drive. Windows entered with **24 SM** (CUDA) and **8 GiB BAR1**, but display `Disabled/No` and Gen3 `Gen1`/`max Gen2` (Gen3 request `0x56`): display and Gen3 require the Windows VBIOS/RM profile and Gen3 startup task that USB-only mode deliberately does not write. The boot-stage display EFI log still shows the TPC/media/display stages executed.
- A normal Windows boot with no internal project deployment and without selecting the USB returns to stock (22 SM, 64 MiB BAR1, display off). If an internal deployment exists, USB mode does not remove it; the GUI shows a red warning and unplugging the USB does not restore stock until `卸载 / 清理` is run.
- `Program.cs` accepts `--usb-build-silent <drive> [gen3=1,rebar=1,sm=1,media=1,display=1]` for scripted builds; v1.7.0 runs `EnvCheck.Run(false)` and `ValidateOrThrow` before parsing/building, then formats the removable drive with no interactive safety confirmation. The USB builder logs the detection result and warnings to the USB log. `Installer.Uninstall` now also calls `UefiBoot.RemoveProjectEntriesWithBcdEdit()` because raw `BootXXXX` deletion alone can be undone by the firmware from the BCD firmware application object on the next boot.

## VBIOS source abstraction and built-in GPU-Z (v1.6.0)

`src/VbiosSource.cs` is the single entry point for VBIOS inputs:

- `VbiosSourceImage` carries the raw image, source (`nvapi` or `gpuz-file`), display label, optional file path, raw SHA-256, NVAPI bus ID and a human-readable description.
- `VbiosSource.Load(InstallOptions opt)` returns the NVAPI running image when `opt.VbiosFilePath` is empty (with the v1.1.1 truncation guard); otherwise it reads the selected file as bytes and labels it `GPU-Z 导出文件`. File I/O failures are reported before deployment; the file path is escaped in logs/build info only by removing CR/LF in config values, so the logs may contain the full user-selected filesystem path.
- `VbiosSource.CheckFile(path)` is used by the GUI file picker. It runs the same `VbiosTools.NormalizeOptionRom`, `ExtractFwsec` compatibility check and `BuildDisplayOverride` used by deployment, returning a `VbiosFileCheck` with raw length/SHA-256, normalization detail, FWSEC detail, override SHA-256 and an error string if any check fails. Only a successful check switches the UI radio to file mode.
- Both `Installer.Install` and `UsbRescue.CreateCore` call `VbiosSource.Load(opt)`. Downstream code is unchanged: the same display override rebuild, FWSEC extraction, feature file, display EFI patching, deployment chain and USB layout are used. Source-specific artifacts are recorded as `vbios-gpuz-image.bin` (file) vs `vbios-nvapi-image.bin` (NVAPI) in install backups, `vbios_source=gpuz-file`/`vbios_source_file=...` in `config.ini`, and `source=gpuz-file`/`source file=...` in USB `rescue-build-info.txt`.

`src/GpuZTool.cs` extracts the already-embedded `assets/tools/GPU-Z.exe` from the `CMP30HX.assets.zip` manifest resource on demand:

- destination: `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe`;
- if an existing destination has the same uncompressed entry length, it is reused; otherwise the entry is written to `GPU-Z.exe.new` and moved into place;
- this works without a system deployment, so the user can use GPU-Z to export a VBIOS before installing anything or for a USB-only build;
- the helper only extracts/launches GPU-Z. It does not automate GPU-Z clicks, validate which GPU is selected in GPU-Z, read the SPI, or save the BIOS itself. The temporary folder is not deleted automatically; GPU-Z may write its own settings there.

`MainForm` adds the `VBIOS 提取方案` group (`rdoVbiosNvapi` default, `rdoVbiosFile`, `btnVbiosGpuZ`, `btnVbiosPick`, `lblVbiosPath`) and checks that file mode has a still-existing validated file before install/USB actions. The confirmation text and logs include the chosen source. `OnOpenGpuZ` (the existing “打开 GPU-Z” button) uses the installed tool when present and otherwise falls back to `GpuZTool.EnsureExecutable()`.

The file-source CLI is implemented in `Program.cs`:

```text
--install-silent [--vbios-file <path> | --vbios-file=<path>]
--usb-build-silent <drive> [gen3=1,rebar=1,sm=1,media=1,display=1] [--vbios-file <path> | --vbios-file=<path>]
```

`GetOptionValue` handles both forms for system install; the USB parse loop handles the separate and `=` forms among the feature tokens. Without the option the default NVAPI path is used. Silent modes still skip interactive safety confirmations but perform the same detection/logging and validation.

### Why the export is manual

GPU-Z 2.69 was probed with `/save`, `-savebios`, `/savebios` and `-save`; each launched the process but did not create the requested file. Only `-log` produced output. Automating the GPU-Z GUI (finding its controls, selecting the GPU and clicking Save BIOS) was deliberately not implemented. The supported flow is therefore: launch embedded GPU-Z → user selects the CMP 30HX and clicks Save BIOS → user selects the saved `.rom/.bin` → `VbiosSource.CheckFile` validates it → deployment/U盘 build consumes it. A GPU-Z export is still the running image, not an SPI read; an existing display override is exported as-is and rebuilt idempotently.

## Conflict detection, cleanup and restore (v1.3.0)

### Detector

`src/ConflictScanner.cs` performs a read-only scan and returns `ConflictComponent` objects:

- UEFI boot entries are read through `UefiBoot.ReadEntries`; descriptions are filtered for `40HX`, `CMP40`, `P104`, `P102`, `P106`, `P2UNLOCK` and `PSeries*`.
- The ESP is mounted and checked for the known 40HX files (`\EFI\40HX\40HXUNLK.EFI`, `REBAR.CFG`, `GEN3.CFG`, `DEVID.CFG`, `DISPLAY.CFG`, logs, `\40hx_log.txt`, `\EFI\Boot\bootx64.efi.40hx.bak`) and generic 40HX/P104 name matches. The project's own `\EFI\CMP30HX`/`\EFI\30HX` and `\EFI\Microsoft` paths are skipped, as are ordinary display logs unless a 40HX EFI/fallback file is present.
- Scheduled tasks are enumerated via PowerShell `Get-ScheduledTask`; current-project tasks are excluded by exact name. Known 40HX names and P104 task names/actions are classified; unknown P104 matches fall into a generic component.
- Services are enumerated from the service registry, including driver-type services. Run keys, known ProgramData directories, `HKLM\SOFTWARE\40HXUnlock`, marker-based program directories and running known processes are also inspected.
- Hardware lineage is read from the display class keys (NVIDIA device IDs `1F0B/1F06/1F07` for 40HX; `1B87/1BC7/1B07/1C07/1C09` for P104/P102/P106) and reported in the GUI.

Each artifact records whether it is a direct conflict (shared ESP/boot resources) or potential conflict (startup tasks/services). Component-level rules:

- 40HX: direct with shared `\EFI\40HX` files or a 40HX firmware entry; potential with only tasks/services/fallback; no direct conflict for program/data files.
- P104: direct only with overlapping UEFI boot entries/ESP files; potential with startup tasks/services/drivers; no direct conflict for program/data files.
- Default GUI selection is limited to direct-conflict components.

### Backup and cleanup

`src/ConflictCleaner.cs` executes component-level operations. Each operation is backed up under `C:\ProgramData\CMP30HX-Unlocker\conflict-backup\<timestamp>\` before removal:

- `file`/`dir`: copy the original file or directory tree (ESP files are stored as ESP-relative paths).
- `task`: `Export-ScheduledTask` XML.
- `service`/`regkey`: `reg export` of the registry key.
- `regvalue`: type, value and a serialized value copy.
- `boot`: raw `BootXXXX` bytes and a `BootOrder`/`BootNext` snapshot.

The 40HX default fallback is handled separately: `bootx64.efi.40hx.bak` must be non-empty and must not itself contain the 40HX transaction markers; the current `bootx64.efi` must equal that backup or the installed 40HX EFI before it is restored/replaced. If another program has modified `bootx64.efi`, the cleaner skips the operation rather than overwriting it.

`conflict-backup\manifest.txt` records base64-encoded operations. `Restore` restores files/directories, imports service/registry keys, restores registry values, re-registers tasks (with a SID-normalization fallback for `schtasks`-created current-user tasks whose XML contains a bare short username), writes `BootXXXX`, and restores `BootOrder`/`BootNext`. Restored services are registered but not automatically started; a reboot may be required. Backups are local to the machine and are deleted by the project uninstaller.

### Full uninstall (v1.3.0)

`Installer.Uninstall` now clears the project rather than retaining backups:

1. Remove the four project/legacy tasks (`CMP30HX-ChainBootNext`, `CMP30HX-Gen3Speed`, `CMP30HX-DisplayBootNext`, `CMP30HX-PCIe-Speed`) and verify they are gone.
2. Remove all firmware entries whose raw data contains `CMP30HX`, update `BootOrder`, repeat to handle read/write races, then call `bcdedit /enum firmware` and delete corresponding BCD firmware-application entries by GUID (`UefiBoot.RemoveProjectEntriesWithBcdEdit`). Raw `BootXXXX` deletion alone was observed to be undone by the firmware on the next boot. Verify no project raw or BCD entry remains. `BootNext` is then set to Windows.
3. Delete managed ESP files, `loader.log`, shared display logs `L*.LOG`, and the project directories `\EFI\CMP30HX` and `\EFI\30HX` (including old `.bak` files). `\EFI\40HX\REBAR.CFG` is deliberately left for the 40HX tool/conflict detector.
4. Remove the GPU display/RM registry values and `vbios`.
5. Delete the legacy `C:\ProgramData\cmp-display` directory (the installed `Gen3Set.exe --status` can recreate it while installed; it is removed after the project tasks are gone).
6. Start a detached PowerShell helper that waits for the uninstalling process to exit, then deletes `C:\ProgramData\CMP30HX-Unlocker`; the UI then exits. The helper is the only remaining process at that point and cannot delete the exe while it is mapped.
7. Remove as much of the installation directory as possible in-process; the helper handles the remaining running executable/directories after exit.

The full uninstall intentionally does not delete P104Unlock state, 40HX files in `\EFI\40HX` (other than logs), GPU-level third-party profiles, or distribution copies on the desktop/USB drives. Failures before self-delete are collected and surfaced; the UI exits only after a successful complete cleanup.

## VBIOS handling

- `NvAPI_GPU_GetVbiosImage` returns the VBIOS image the driver is currently using:
  - on a card with no registry VBIOS override, that is the card's own image;
  - after a previous VBIOS override (for example v1.0.1's fixed display override), it returns that **running override**.
- v1.1.0 removed the bundled fixed `display-override.rom` and the VBIOS version-string gate. v1.1.1 added padding for stock NVAPI running-image chains that omit trailing 0xFF Option ROM padding. The installer always reads the current running image and rebuilds from it.
- Current capability/validation:
  - accepted input: a valid 30HX Option ROM image between 0x4E000 and 0x4FE00 bytes (the missing trailing 0xFF padding is filled), 327,168 bytes, a 1,047,040-byte full dump with two identical 327,168-byte copies, or (v1.7.0) any file with a valid 327,168-byte 30HX Option ROM at a 512-byte-aligned offset;
  - Option ROM header/PCIR must advertise vendor/device `10DE:2189`;
  - the three sum8 blocks `0x0–0xF200`, `0x20200–0x2B800`, `0x2B800–0x4E000` must each add to 0 mod 256 on every normalized input (v1.7.0; rejects corrupt/jump-byte images that prior versions might have read);
  - display patch PADCTL sites must total 25 (stock or already-patched form);
  - FWSEC must extract as 40,432 bytes and its descriptor must match the display EFI's loader constants (`IMEMLoadSize=0x9A00`, `DMEMLoadSize=0x3F0`, `IMEMSecBase=0x400`, `IMEMSecSize=0x9600`, etc.).
  - If these checks fail, installation aborts before mounting ESP or writing the registry.
- The display override is always built and backed up from the current running VBIOS, but it is written to the GPU class-key `vbios` value only when display output is enabled; the Windows driver reads it in that mode. The display EFI is always written to `\EFI\30HX\BOOTX64.EFI` on ESP; its feature file controls the TPC/video/display stages.
- Only VBIOS `90.16.58.00.21` has been hardware-validated. Other 30HX VBIOS versions may share the layout but are experimental; the version string itself is no longer checked.

## Display/RM registry profile

The full display-enabled profile uses `EnableGpuFirmware=0`, `RmDisableGspLoad=1`, `RMEnableIMP=0`, display fuse/mux/DDC keys, `RMPcieLinkSpeed=5` (Gen3), etc. The generated 327,168-byte display override is stored in the binary `vbios` value. When display output is disabled, `src/AppPaths.cs::DisplayOutputDwords` are removed along with `vbios`, but `EnableGpuFirmware=0`, `RmDisableGspLoad=1` and `RMPcieLinkSpeed` (per the Gen3 switch) are retained for the other unlock features. A driver reinstall can recreate the GPU class key and erase these values; re-run the installer after driver changes.

## Tests and evidence

See [VERIFICATION.md](VERIFICATION.md).

## Known design limits

- Display-off is a supported mode, but the 30HX no longer provides display output; an iGPU or second GPU is required to see the system. The display EFI and boot chain are still used for the fuse handoff.
- 24 SM, video and display are separately controlled by `\EFI\30HX\FEATURES.CFG`; a missing feature file defaults to all three enabled, and older display EFIs ignore it.
- The VBIOS patch still depends on the 30HX TU116 Option ROM layout and FWSEC metadata; the version check itself is removed, but structurally incompatible VBIOS images are rejected.
- The NVAPI running image can be shorter than the full Option ROM (real stock: 326,656 B). v1.1.1 fills trailing 0xFF padding to 327,168 B; the image must still contain all data through the patch/checksum region (≥0x4E000 B).
- Reading the on-GPU image via NvAPI returns the running image, not the SPI flash backup.
- If the driver does not expose `NvAPI_GPU_GetVbiosImage`, automatic extraction fails.
- v1.6.0 allows a GPU-Z-exported file to replace the NVAPI read, but installing/preparing the rest of the chain still needs a working driver and device detection. GPU-Z has no usable automatic save CLI; export is manual, the user must pick the correct CMP 30HX, and the temporary GPU-Z folder is not removed automatically.
- The GPU-Z file path has the same running-image semantics as NVAPI and no SPI-read capability. The validation accepts structurally valid 30HX TU116 images, so it cannot prove the file came from this exact card or a stock SPI image.
- Boot guard relies on display EFI logs; no separate watchdog service.
- v1.3.0 uninstall removes the project/legacy tasks, ESP files, firmware entries, GPU profile values and old display installer directory; it does not restore pre-install third-party state or delete distribution copies outside the installation directory. Backups/logs are no longer retained.
- Conflict detection covers known/common 40HX/P104 remnants and common program search roots only; it is not a comprehensive forensic scanner. 40HX GPU-level display/power registry profile and P104Unlock `.state` recovery data are handled cautiously and documented in the README.
- The USB builder requires a mounted removable volume with a drive letter, Windows `Format-Volume` FAT32 support, and `bcdboot`. It was exercised on a temporary VHD in v1.2.0 and on a physical 16 GB USB drive (pure USB boot plus an internal-deployment coexistence test) in v1.5.0; other drives/firmware/BitLocker cases are untested.
- The USB builder does not add firmware boot entries, so starting from the USB depends on the motherboard's firmware boot menu/enumeration of the device.
- v1.4.0 verified the 24SM/video/display switches with real reboots, CUDA SM counts, fuse register logs and EFI logs; no actual media playback/encode workload was run. No physical USB boot was tested for the new feature file.
- The final all-on boot used the final EFI and all-on configuration; the installed UI executable was subsequently updated to the release build with a shortened hint text only.
- v1.4.1 pre-unlock detection is advisory software inspection (CUDA current SM count plus EFI/loader log masks), not a direct fuse measurement; it can be ambiguous if logs are unavailable/stale or the card was already unlocked by another tool. Silent installs do not show interactive confirmation; the warnings do not prevent deployment when the user answers Yes. No hardware-damage experiment was performed. No EFI/VBIOS/firmware asset changed in v1.4.1.
- A transient 4K160 display anomaly after warm reboots was observed on the test machine; it was not fixed in v1.4.1 (out of scope) and final verification used a cold boot.
- v1.5.0 USB-only mode does not provide Windows display output or Gen3: those require the VBIOS/RM registry profile and Gen3 startup task omitted by design. It does not remove an existing internal deployment, so unplugging the USB restores stock only when no internal deployment is present. NVDEC/NVENC was verified only by boot-stage fuse logs, not a workload.
- v1.6.0 file-source validation/install and a temporary-VHD USB build were tested, but no physical USB was available for a fresh physical build/boot. The v1.5.0 physical USB boot/coexistence evidence remains valid for the unchanged boot/USB layout.
- v1.7.0 environment checks are advisory except Fail; BitLocker is not suspended automatically and conflicting old tasks are not auto-paused. `--install-silent` and `--usb-build-silent` run the preflight, but the GUI and CLI do not share a persistent report file.
- v1.7.0 install rollback and first-boot rollback are best-effort and do not remove logs/backups/installed tool files after a boot rollback. The first-boot guard is not a pre-OS NVRAM watchdog (no guard EFI was added) and does not run on later boots once `guard_pending` is cleared.
- v1.7.0 does not auto-heal runtime Code 43 or display-driver failures after Windows has already booted. A boot-rollback failure is recorded in `boot-task.log` and may require “卸载 / 清理” or manual repair.
- The legacy loader's chain-target pin scans every volume, so the USB display EFI must stay on `\EFI\CMP30HX-USB\BOOTX64.EFI`. Old v1.2–v1.4 USB images with `\EFI\30HX\BOOTX64.EFI` should be rebuilt.
