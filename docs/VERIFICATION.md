# Verification

Test environment:

- Windows 11 Pro (10.0.26300), UEFI, Secure Boot off.
- ASUS/NVIDIA CMP 30HX (TU116, `10DE:2189`), VBIOS `90.16.58.00.21`.
- Intel iGPU as secondary display.
    - Driver used during the tests: 32.0.16.2172 (621.72 RainCandy/CMP modified). The app does not check driver version. The default NVAPI VBIOS source requires the driver to expose `NvAPI_GPU_GetVbiosImage`; v1.6.0's optional GPU-Z file source does not call that API but still requires a working driver for device detection and the rest of the deployment.

## v1.7.0 environment preflight, stable preset, transactional install and first-boot rollback (2026-12-31)

Release/installed executable: 29,303,808 B, `FileVersion 1.7.0.0`, SHA-256:

```text
9202CB1B225F3A33B8169B4B852F180BA8E2B2A7E4407A65A7A966E555973119
```

The installed copy at `C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe` had the same hash. No EFI, firmware payload, VBIOS patch algorithm or embedded binary asset changed. The display EFI asset remained 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`; the embedded GPU-Z remained 11,640,832 B, SHA-256 `064150DEBA75FA350CC46CD778345399DC12E059AE5FE2798B382074AEC2C76B`. The physical USB was absent again for this release (only C: and D: volumes existed).

### Reference-tool analysis (no code or binary copied)

The user-provided community tool at `%LOCALAPPDATA%\DadaGuai\Library\apps\tool-a871e647\...\tool-a871e647.exe` (2,772,992 B, SHA-256 `4BD0DA50...`) has original filename `CMP30HX-UnlockTool-v2-SafeFix.exe` and internal tool version `2.1.1-hellwing` (catalog version 2.1.0). It was inspected statically and with dnSpy console decompilation in the workspace (not added to the project). Its manifest resources are `efi_dp_gen3.efi`, `efi_flr.efi`, `efi_guard.efi`, `stock_2e.rom` and an icon; its C# code has UEFI/firmware-update, FLR, BootGuard and rollback engines.

Design features identified and used as product inspiration: environment self-check (UEFI, Secure Boot, BitLocker, ESP real write test, conflicting tasks), explicit stable no-TPC mode as the recommended choice, pre-OS NVRAM boot guard with automatic rollback, transactional install rollback, and a more comprehensive VBIOS ROM validator (anchor/checksum scan). Its new single-EFI/FLR architecture was **not** integrated: no license/source for those resources was provided with the tool, and the project's existing old-EFI + display-EFI chain already has extensive real-hardware verification. None of the reference tool's C# code, EFI files or ROM resources are in the repository, the installer assets, or the release. The v1.7.0 C# implementation is independently written against the existing project interfaces.

### Environment self-check (`EnvCheck.cs`, `EnvCheckDialog.cs`)

`EnvCheck.Run(includeEspWriteTest)` checks admin rights, firmware type (UEFI), Secure Boot registry state, CMP 30HX presence, BitLocker WMI protection/conversion state, and enabled scheduled tasks matching known old `40HX/P104/PSeries/P2UNLOCK` names. In system mode it mounts the ESP, writes a unique `\EFI\cmp30hx_envcheck_<guid>.tmp`, flushes/reads it back, verifies content, deletes it, and checks at least 64 MB free. In USB mode the ESP test is skipped (read-only).

Elevated probe (`EnvProbe.exe`, compiled from the same source, with a temporary ESP write test):

```text
hasFail=False hasWarn=False bitlocker=False esp=Q:
[通过] 管理员权限：已以管理员身份运行
[通过] 启动模式（UEFI）：UEFI 启动模式正常
[通过] Secure Boot：Secure Boot 已关闭
[通过] CMP 30HX 显卡：已检测到 10DE:2189（NVIDIA CMP 30HX (RainCandy Technology)）
[通过] BitLocker：系统盘未启用 BitLocker 保护或保护已暂停
[通过] 40HX/P104 解锁任务：未检测到已启用的常见旧调速/解锁任务
[通过] ESP 读写测试：已实际写入临时文件、读回校验并删除（Q:，剩余 234 MB）
```

No `cmp30hx_envcheck_*.tmp` file remained. A non-elevated probe failed admin rights, BitLocker WMI access and the ESP write, as expected (the shipped GUI/CLI is admin-manifested). The UI screenshot from the real `EnvCheckDialog` with the elevated report is `ui-v170-envcheck.png` (1140×840 at 150% DPI, after adding DPI scaling). Earlier, an unscaled 760×560 capture was rejected and the dialog was changed to scale like `MainForm`.

`EnvCheckDialog` renders the report with Pass/Warn/Fail badges in a multiline box and uses the same panel that is shown on failed GUI preflight. The environment check is run before SM/display safety confirmations on GUI system install, after drive selection but before formatting on USB mode, and before writes in `--install-silent` / `--usb-build-silent`.

### Stable/full presets and UI

Final UI harnesses instantiate the real `MainForm` (source compiled, screenshots captured at 150% DPI):

- system mode, all five on, GPU-Z file validated: 146,244 B, SHA-256 `D98E25E2...`; env button and both presets present; label `已校验: cmp30hx-vbios.rom (327168 B)`;
- stable preset test: `gen3=True rebar=True sm=False media=False display=True`; label records the selected stable preset; image 144,917 B;
- both `main-off` and USB modes still operate; screenshots `ui-v170-main-off.png` (146,228 B) and `ui-v170-usb.png` (148,414 B) captured;
- default checkboxes remain all on; stable preset is an explicit action.

### First-boot guard success path

The install wrote `boot_rollback=0`, `guard_pending=1`, `guard_backup=<backup>`, `guard_install_utc_ticks=<UTC ticks>`, `guard_old_slot=0000`, `guard_old_slot_created=0` to `config.ini`. The first reboot after installation (normal chain) produced:

```text
boot-task.log:
[2026-12-31 13:37:13] BOOT-GUARD CONFIRMED: first boot after installation reached Windows; guard counter cleared.
[2026-12-31 13:37:13] ARM old Boot0000 (guard=true)
config.ini: boot_rollback=0, guard_pending=0, guard_last_confirm=2026-12-31 13:37:13
auto-rollback-notice.txt: absent
```

The same confirmation was observed on an earlier v1.7.0 candidate install/reboot at 13:27:19. Thus the guard did not false-trigger after a valid handoff.

### First-boot guard failure simulation (rollback path)

To exercise the failure path without a broken GPU, a test script temporarily set `guard_pending=1` and `guard_install_utc_ticks` to a future UTC tick value (so the current display log could not be “after installation”), then ran the installed exe with `--boot-task`. No reboot was required for this branch test.

Observed:

- `boot-task.log`: `BOOT-GUARD ROLLBACK: first unlock boot did not complete a valid Windows handoff; reason=guard log is not newer than installation ...`;
- `回滚：已清除项目写入的 17 个显示/RM 值与 vbios，随后按快照恢复。`;
- `回滚：恢复 GPU 类注册表 export=...\backup\20261231-132520\gpu-class.reg exit=0`;
- `回滚：已恢复 BootOrder。`; `已恢复原 BootNext。`; `已从 BootOrder 移除 CMP30HX 解锁/旧显示项（保留 Windows=0002，新顺序项数=2）。`;
- `禁用计划任务 CMP30HX-Gen3Speed: exit=0 disabled`; `BOOT-GUARD ROLLBACK COMPLETE: chain stopped, registryRestored=True, Gen3 task disabled, notice written.`;
- `CMP30HX-ChainBootNext` remained Ready/SYSTEM; `CMP30HX-Gen3Speed` became Disabled/SYSTEM; `BootOrder=0002,0003`, `BootNext=0002` (Windows Boot Manager); `auto-rollback-notice.txt` created and displayed the detailed recovery message; `config.ini` recorded `boot_rollback=1`, `guard_pending=0`, `guard_rollback_time=2026-12-31 13:28:56`.

The test state was then restored by a normal v1.7.0 reinstall. This verifies the registry removal+import, boot-order filtering, Windows fallback, task disable and notice. The final production config is active again and the final reboot completed the guard success path.

### Transactional install rollback

A test-only build compiled the same sources with `/define:CMP30HX_TEST`; the production `build.ps1` does not define it. The test build reads `CMP30HX_TEST_FAIL_AFTER_BOOTNEXT=1` and throws after `SetBootNext`, i.e. after ESP, registry, tasks, config, installed exe and boot variables were all changed.

The test install returned **exit 1**. `install.log` recorded:

```text
部署失败，正在按安装前快照自动回滚: CMP30HX_TEST injected failure after BootNext (test build only)
自动回滚: 配置快照=...\backup\20261231-133045
自动回滚: GPU 注册表恢复=True
... ESP / tasks / BootOrder / BootNext / config.ini / installed program restoration ...
自动回滚: 已恢复安装前的 config.ini。
自动回滚: 已恢复安装前的已安装程序副本。
自动回滚: 已完成（安装目录内日志与备份保留，ESP/注册表/任务/启动变量已尽力恢复）。
```

An elevated snapshot before the test and another after the rollback compared:

- config hash and installed exe hash;
- BootOrder (`0002,0003`), BootNext (`0002`), firmware entries;
- tasks (`CMP30HX-ChainBootNext=Ready`, `CMP30HX-Gen3Speed=Disabled`);
- GPU values (`RMPcieLinkSpeed=5`, `EnableGpuFirmware=0`, `RmDisableGspLoad=1`, 327,168-byte `vbios` hash `585ecb87...`);
- all managed ESP files and selectable markers.

`Compare-Object` reported **no differences**. The backup directory and install log were retained. The test-only compile define is absent from the release build, so the environment-variable hook cannot trigger in production.

### VBIOS validation enhancements

`VbiosTools.NormalizeOptionRom` now validates the three sum8 blocks for every normalized input and, for non-standard file sizes, scans 512-byte-aligned offsets for a plausible `10DE:2189` Option ROM that also passes PCI identity and all three checksums.

Probe results (`VbiosSourceProbe.exe` compiled from the final source with embedded assets):

| Input | Result |
|---|---|
| 327,168 B stock Option ROM (`107fab88...`) | pass, checksum pass, override `585ecb87...` |
| 1,047,040 B full dump (`f3d08f0d...`) | pass, checksum pass, override `585ecb87...` |
| 328,704 B custom dump with stock ROM at offset `0x400` | pass, located at `0x400`, override `585ecb87...` |
| reference stock `stock_2e.rom` (`f821ef96...`) | pass, override `0b810fad...` |
| already-applied display override `585ecb87...` (327,168 B) | pass idempotently, checksum pass |
| 327,168 B stock ROM with one byte flipped | rejected: `VBIOS 校验和块验证失败（0x0..0xF200）` |

The reference `.2e` file was used only as a test input from the external tool's extracted resources; it is not shipped.

### U盘 VHD regression (v1.7.0)

The file-source VHD harness was recompiled from v1.7.0 sources and updated to run the read-only `EnvCheck.Run(false)` preflight before `UsbRescue.CreateCore`. On a 512 MB FAT32 VHD (`V:`, label `GPUZTEST`):

- preflight: `fails=False, warns=False`, ESP test item explicitly recorded “本次模式不需要写入内部 ESP”;
- `harness exit=0`, `bcdboot exit=0`, verification passed;
- `EFI\CMP30HX-USB\BOOTX64.EFI` 549,376 B `9C40756D...`, `EFI\30HX\BOOTX64.EFI` absent;
- GPU-Z file-source build info still `source=gpuz-file`; display override `585ecb87...`; build log includes the new “三段校验和通过” line.

As in v1.6.0, the harness's `Tools\CMP30HX-Unlocker-AllInOne.exe` is the test harness itself, not release-exe evidence. The VHD was detached/deleted after the run. No physical USB build/boot was performed in v1.7.0.

### Final state

After installing the final v1.7.0 build (13:35:27) and rebooting (OS boot `2026-12-31 13:36:44`):

- installed exe `9202CB1B...`, version 1.7.0, `config.ini` version 1.7.0, all five features on, `vbios_source=nvapi`, `boot_rollback=0`, `guard_pending=0`, `guard_last_confirm=2026-12-31 13:37:13`;
- CUDA **24 SM**; display `Enabled, Yes`; BAR1 **8192 MiB**; Gen3 **active x16**;
- tasks Ready/SYSTEM: `CMP30HX-ChainBootNext`, `CMP30HX-Gen3Speed`; no `TEMP-*`; volumes only C: and D: (U盘 absent).

### Not tested / limits

- No physical USB drive was present for a v1.7.0 build/boot; only the temporary-VHD build path was verified. The physical v1.5.0 USB boot results remain the physical evidence.
- BitLocker-protected systems were not tested end-to-end (the test machine has no BitLocker); detection is advisory and the tool does not automatically suspend BitLocker.
- Conflicting old tasks are detected and warned about, but not paused/deleted automatically; the reference tool's auto-pause behavior was not implemented.
- The first-boot guard covers only the boot immediately after installation and the one-shot `--boot-task` invocation. It is not a runtime Code-43/fan/display-driver healer, not a general backup, and later boot failures are handled by the existing `ChainBootNext` fallback rather than registry rollback. A failed rollback step is logged and needs “卸载 / 清理” or manual repair.
- The install transaction rollback test used a compile-time test-only failure injector; the production build omits it. The case of no previous installation (deleting a newly installed exe/config) is implemented and reviewed but was not separately exercised on a second clean machine.
- No real hardware-damage test, no alternate VBIOS beyond `.21`/`.2e` validation, no DVI/dual-30HX/new mainboard test, and no v1.7.0 test of the unresolved warm-reboot 4K160 display anomaly.
- Only the two reference design features and the new checksum/scan validation were adopted; the reference's new single-EFI, FLR compute mode and pre-OS NVRAM guard EFI were not adopted.

## v1.6.0 built-in GPU-Z VBIOS source (2026-12-31)

Release/installed executable: 29,273,600 B, `FileVersion 1.6.0.0`, SHA-256:

```text
B22BDD320DB56C78E3DCA22962144CCA319BC87AC1953E08FD03CAF3075DD82D
```

The installed copy at `C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe` had the same hash. `config.ini` recorded `version=1.6.0`, all five features on, and the final source `vbios_source=nvapi`. No EFI, firmware payload or embedded binary asset changed. The display EFI asset remained 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`. The embedded GPU-Z remained 11,640,832 B, SHA-256 `064150DEBA75FA350CC46CD778345399DC12E059AE5FE2798B382074AEC2C76B`.

### GPU-Z 2.69 command-line capability probe

The built-in GPU-Z was launched elevated with four candidate automatic-save forms:

```text
/save <path>       -> process started, output file not created
-savebios <path>   -> process started, output file not created
/savebios <path>   -> process started, output file not created
-save <path>       -> process started, output file not created
-log <path>        -> process started, output CSV created (567 B)
```

The probe result is in the build evidence `gpuz-cli-test\result.txt`. GPU-Z 2.69 therefore has no usable automatic BIOS-save command line for this purpose. v1.6.0 does not automate clicks in the GPU-Z window and asks the user to save from the GPU-Z UI.

### File-source validation probe

`VbiosSourceProbe.exe` was compiled from the full source with the embedded assets resource and exercised `VbiosSource.CheckFile` / `VbiosSource.Load` plus the default NVAPI path:

- **327,168 B Option ROM** (`cmp30hx-stock-optionrom.rom`, original Option ROM): `check.success=True`, length 327,168 B, SHA-256 `107fab88d5c6f51a345bf0fe9ce7b3941631b43ed4ef80b7a7c5ba3e4b3a6d46`, normalize detail "输入为 327,168 B Option ROM。", FWSEC 40,432 B (base `0x11000`, descriptor `0x3EA28`, SHA-256 `f63a4c7b...`, metadata matched), rebuilt display override `585ecb871016a4f02d64bb7e16bd32ce2f260115bb197c89af4fdc93ecba24cd`.
- **1,047,040 B full dump** (`cmp30hx-stock-fulldump.rom`): `check.success=True`, SHA-256 `f3d08f0d03792ab0a2b2b7542e8b10932045efc4f25378dee3496e661ddec09f`, normalize detail "输入为 1,047,040 B 完整 dump，已提取 0x28600 处的 Option ROM。", FWSEC metadata matched, and the same display override `585ecb87...`.
- **Default NVAPI path** (after the final all-on installation): `nvapi.source=nvapi`, bytes 327,168, SHA-256 `585ecb87...`, bus 9; behavior was unchanged.
- Negative paths are handled by the same `NormalizeOptionRom`/`ValidateCmp30HxRom`/`ExtractFwsec` checks used before v1.6.0 (wrong length, bad `55 AA` header, wrong PCI ID, inconsistent two copies in a full dump, PADCTL mismatch, incompatible FWSEC metadata). `CheckFile` returns `Success=false` with the error and the UI does not switch to file mode. The validation probe did not modify the system.

### On-demand GPU-Z extraction

`GpuZTool.EnsureExecutable()` was compiled into the probe with the same embedded assets zip. Run elevated, it returned `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe`; size 11,640,832 B and SHA-256 `064150de...` matched the embedded `assets\tools\GPU-Z.exe`. An earlier non-elevated probe hit `UnauthorizedAccessException` when creating/writing under the per-user temp path; the shipped application requires administrator rights via its manifest, and the elevated probe succeeded. The extraction directory is not removed automatically. This check verified extraction/hash reuse only; it did not click GPU-Z UI controls.

### File-source system deployment

The final candidate was installed with:

```text
CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file "<327,168 B Option ROM>"
```

Exit code 0. `install.log` recorded `VBIOS 来源: GPU-Z 导出文件 path=..., bytes=327168, sha256=107fab88...`, followed by the same normalization, FWSEC and display-override rebuild sequence. `config.ini` recorded `vbios_source=gpuz-file` and `vbios_source_file=...`; the backup directory contained:

```text
vbios-gpuz-image.bin        327,168 B  sha256 107fab88...
vbios-option-rom.bin        327,168 B  sha256 107fab88...
display-override-built.rom  327,168 B  sha256 585ecb87...
```

`vbios-build-info.txt` recorded `source=gpuz-file`, `source file=...`, and `source image: ...`. After this test the system was reinstalled with the default `--install-silent` (no `--vbios-file`) so the final installed configuration uses NVAPI. That default install recorded `VBIOS 来源: NVAPI running image=...` and `vbios_source=nvapi`; it rebuilt the already-overridden input idempotently and kept the same override hash. The machine was rebooted at `2026-12-31 12:57:42` and verified after boot (see below).

### File-source USB build (temporary VHD)

The physical USB used in v1.5.0 was unplugged for this release; no removable USB volume existed and no `E:` drive was present. To exercise the same `UsbRescue.CreateCore` file-source path without touching a real USB, a test harness (`UsbFileSourceHarness.exe`, compiled from the same source and embedded assets, not shipped) built to a 512 MB temporary VHD:

- diskpart created/attached an MBR/FAT32 VHD assigned `V:`, label `GPUZTEST`, size 531,562,496 B;
- harness call `UsbFileSourceHarness.exe <Option ROM> <log>` with `UsbRescue.CreateCore('V', opt, log, true)` returned **harness exit=0** (the last boolean is the internal test-only non-removable override);
- build ran `2026-12-31 13:00:57`–`13:01:07`; `bcdboot /s` exit 0; verification passed;
- `EFI\Boot\BOOTX64.EFI` and `EFI\CMP30HX\CMP30HX.EFI` were 1,522,688 B, SHA-256 `ADBCA749...`;
- `EFI\CMP30HX-USB\BOOTX64.EFI` was 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`;
- `EFI\30HX\BOOTX64.EFI` was absent (correct exclusive USB path);
- `chain-target.txt` contained `\EFI\CMP30HX-USB\BOOTX64.EFI`;
- `Tools\display-override-auto.rom` was 327,168 B, SHA-256 `585ecb87...`;
- `rescue-build-info.txt` recorded `CMP30HX All-in-One 1.6.0`, `mode=USB-only...`, `source=gpuz-file`, `source file=...`, `source image bytes=327168 sha256=107fab88...`, base/Option ROM and override hashes, FWSEC hashes, display EFI path and all five features on;
- `Tools\usb-build.log` recorded `VBIOS 来源: GPU-Z 导出文件 ...` and the warning/detection lines; firmware BootOrder was unchanged and no system deployment was written by the build.

The test VHD was detached and deleted after verification; volumes C: and D: were the only volumes remaining. The VHD's `Tools\CMP30HX-Unlocker-AllInOne.exe` was the test harness binary (29,268,480 B), not the final release executable, so its hash is not release evidence. The EFI/boot/display/tool-independent files above are from the actual `UsbRescue` code path.

### GUI

The v1.6.0 UI was captured with a source-built GUI harness that still instantiates the real `MainForm`:

- system mode with a validated `cmp30hx-vbios.rom`: `rdoVbiosFile.checked=True`, label `已校验: cmp30hx-vbios.rom (327168 B)`, source UI label and install button "重新部署 / 修复"; image 140,438 B;
- U盘 mode with the validated file: same validated label, primary button `一键写入 U 盘启动`, existing-installation red warning retained; image 141,974 B;
- U盘 mode with default source: `rdoVbiosNvapi.checked=True`, label `默认：NVAPI 自动读取当前运行镜像`; image 142,319 B;
- system mode with SM/media/display unchecked: default NVAPI source, five checkboxes independently visible; image 140,241 B.

No automated click of GPU-Z's Save BIOS button was performed. The test harness did not call the real install/U盘 buttons; those paths were exercised by the probes/CLI/system install/VHD harness above.

### Final system state

After the final default NVAPI reinstall and reboot (boot time `2026-12-31 12:58:35`), verified:

- installed executable and config version 1.6.0 with `vbios_source=nvapi` and all five features on;
- CUDA **24 SM**; GPU display **Enabled/Yes**; BAR1 **8192 MiB**;
- `Gen3Set --status`: `Gen3 active (attempt 1): cur=Gen3 x16 max=Gen3 x16 cap=Gen3 ...`;
- scheduled tasks `CMP30HX-ChainBootNext` and `CMP30HX-Gen3Speed` both Ready/SYSTEM, no `TEMP-*` tasks;
- at the time of the final check, volumes were only C: and D: (the physical USB remained absent).

Evidence is in the build workspace (not shipped): `.tools\feature-test\gpuz-cli-test\result.txt`, `.tools\feature-test\gpuz-vbios-test\*.rom`, `.tools\feature-test\gpuz-extract-elevated.txt`, `.tools\feature-test\gpuz-vhd-test\result.txt`/`harness.log`, `.tools\feature-test\ui-v160-*.png`/`.txt`, and the installed `install.log`, `config.ini` and backup folders.

### Not tested / limits

- No physical USB build or physical USB UEFI boot was performed for v1.6.0 because the drive was absent. Only the temporary-VHD build path was verified; the v1.5.0 physical 16 GB USB boot/coexistence results remain the physical-boot evidence.
- No automated GPU-Z GUI click or Save BIOS step was performed; GPU-Z CLI save commands were attempted and failed. The user must choose the CMP 30HX in GPU-Z and save manually.
- Only the two representative input formats above were probed (327,168 B Option ROM and 1,047,040 B full dump); other valid 0x4E000–0x4FE00 B running-image variants share the same code path but were not exhaustively enumerated. The test file was the known `90.16.58.00.21` stock image; other 30HX VBIOS versions remain experimental.
- No SPI/EEPROM VBIOS read or write was implemented. GPU-Z save and NVAPI both reflect the currently running image, including any existing display override.
- The multi-instance/temp-directory race, GPU-Z self-update/network behavior, and GPU-Z licensing/usage terms were not tested or changed. The temp GPU-Z folder is not cleaned up automatically.

## v1.5.0 USB boot deployment mode, zero-system-change build and boot-entry cleanup (2026-12-31)

Release/installed executable: 29,264,384 B, `FileVersion 1.5.0.0`, SHA-256:

```text
5B7FF5AD2B786021A24DE60100A23BC41D40196563EACB44E009E194551AB30F
```

The installed copy at `C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe` had the same hash; `config.ini` recorded `version=1.5.0` and all five features on. No embedded EFI, firmware payload or VBIOS asset changed in this release. The display EFI asset remained 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`. The physical test medium was a `Generic STORAGE DEVICE` 16 GB USB drive (MBR, FAT32, label `CMP30HX`).

### Zero-system-change USB build

`UsbRescue` was changed so that USB operation no longer writes `C:\ProgramData\CMP30HX-Unlocker\install.log`; messages are buffered and written at the end to `Tools\usb-build.log` on the USB. A build on an otherwise stock system was bracketed by elevated before/after snapshots (`snapshot-stock-before-final-usb.txt` / `snapshot-stock-after-final-usb.txt` in build evidence), covering:

- the full `C:\ProgramData\CMP30HX-Unlocker` tree (absent before and after);
- all managed ESP files under `Q:\` (missing before and after);
- GPU class key values (`vbios` and all display/RM values absent both times);
- every `CMP30HX-*`/`TEMP-*` scheduled task (none both times);
- all firmware boot entries, `BootOrder`, `BootNext`, and system/ESP BCD views;
- C:\Windows boot loader hashes.

`Compare-Object` reported **no differences**. `rescue-build-info.txt` recorded `mode=USB-only` and `System changes: none...`; the build log and safety warnings were only in `E:\Tools\usb-build.log`. `--usb-build-silent E` completed with exit code 0; the GUI path uses the same `UsbRescue.CreateCore` code. The build still mounts the ESP only to read detection/status information.

The final USB tree uses the exclusive display EFI path:

```text
chain-target.txt: \EFI\CMP30HX-USB\BOOTX64.EFI
E:\EFI\CMP30HX-USB\BOOTX64.EFI  549,376 B  sha256 9C40756D...
E:\EFI\30HX\BOOTX64.EFI          ABSENT
```

The legacy EFI's `chain-target.txt` pin tries the target path on every volume. During testing, sharing the internal `\EFI\30HX\BOOTX64.EFI` path caused an inserted USB to hijack the internal project boot: the USB display EFI and USB BCD became active, `bcdedit` showed the active store on E:, and the firmware boot-entry set was rewritten. Moving the USB display EFI to the exclusive path fixed this; the internal installer remains on `\EFI\30HX\BOOTX64.EFI`.

### Pure USB boot and restoration to stock

The project was fully uninstalled and the machine rebooted before the pure USB test. Stock state after reboot: CUDA **22 SM**, GPU display `Disabled/No`, BAR1 **64 MiB**, no installation directory/project ESP files/tasks/registry profile.

1. With `BootNext` pointed (temporarily, for the test) at the firmware-enumerated USB entry, the final USB chain ran: `E:\loader.log` was written at 11:31:44 and `E:\EFI\40HX\LOGS\L0000001.LOG` at 11:31:46. The display log contained `CMPUNLOCKER-FEATURES: tpc=true media=true display=true`, `FUSE_SHADOWS ... sms=24`, `FUSE_FEATURES tpc=true media=true display=true`, `FUSE_DISPLAY_V2 READY` and `HANDOFF_READY Full`; the loader log contained the TPC mask `GPC0 ... mask=0x1`, `TPC-UNLOCK: POST` and `CMP30HX-GEN3: SUCCESS`.
2. Windows entered via the USB chain with **no system installation present**. CUDA reported **24 SM**, BAR1 **8192 MiB**, GPU display `Disabled/No`, and no project install directory/ESP files/tasks/registry profile were created. The active BCD store was the internal ESP `Q:`, not the USB.
3. `Gen3Set.exe --status` in the same pure USB-booted Windows reported `cur=Gen1 x16 max=Gen2 x16 cap=Gen2`; a runtime Gen3 request returned status `0x56` and failed. Windows display output and Gen3 therefore do not become effective in pure USB mode (they depend on the Windows profile/tasks that this mode deliberately does not write).
4. A normal reboot without selecting the USB (BootNext cleared by firmware) returned to stock: CUDA **22 SM**, BAR1 **64 MiB**, display `Disabled/No`; the USB logs remained at 11:31:44/11:31:46; no project files/tasks/registry values were present.

The physical USB was not physically unplugged by the automation; the normal-boot test used the same default Windows path with the USB present, and the build itself makes no system changes, so an unplugged USB produces the same stock boot. BitLocker recovery and other USB/mainboard combinations were not tested.

### Final system deployment with the USB inserted

After the pure test the final v1.5.0 build was installed to the system with all features on while the USB remained inserted. The final install (2026-12-31 11:34:57–11:35:05) recorded `old_slot_created=1`, old slot `Boot0000` (the internal Windows Boot Manager entry was `Boot0002`), and set `BootNext` to the project. The final boot at 11:36:

- USB logs remained at 11:31 (USB not used);
- internal `Q:\loader.log` updated at 11:36:06 and `Q:\EFI\40HX\LOGS\L0000001.LOG` at 11:36:08;
- active BCD = internal `Q:`;
- `boot-task.log`: `ARM old Boot0000 (guard=true)`;
- CUDA **24 SM**, display **Enabled/Yes**, BAR1 **8192 MiB**, `Gen3Set --status` **Gen3 active x16**;
- planned tasks Ready/SYSTEM: `CMP30HX-ChainBootNext`, `CMP30HX-Gen3Speed`; no `TEMP-*`.

The final installed executable and USB tool both had SHA-256 `5B7FF5AD...`. The USB `rescue-build-info.txt` records the stock NVAPI image `3ac7eb34...` (326,656 B), padded Option ROM `107fab88...`, regenerated display override `585ecb87...` and patched display EFI `9c40756d...`.

Evidence files (build workspace, not shipped): `.tools\usb-boot-test\snapshot-stock-*.txt`, `bootprobe-*.txt`, `E:\Tools\usb-build.log`, `.tools\feature-test\final-v150-evidence\verification.txt` (and copied internal display/loader logs), plus the pure and coexistence logs.

### Uninstall boot-entry cleanup

During the earlier v1.5.0 uninstall test, raw deletion of `BootXXXX` removed the project entry only temporarily: after the next boot the firmware restored `CMP30HX Unlock` (and it was first in `BootOrder`). `bcdedit /delete {GUID}` removed it persistently across a reboot. `UefiBoot.RemoveProjectEntriesWithBcdEdit()` now scans `bcdedit /enum firmware`, deletes project entries by GUID, and the uninstaller verifies both raw variables and BCD entries are gone. A synthetic `CMP30HX TEST ENTRY` was created, removed by the new method, and verified gone; the final uninstall check reported **0** `CMP30HX` entries in the firmware BCD view. The USB build itself does not add or remove firmware entries; a firmware-enumerated USB entry may appear simply because a bootable USB is inserted.

### Recovery note from the hijack failure

While reproducing and fixing the shared-path hijack, the test machine's internal Windows Boot Manager firmware entry was temporarily replaced by the USB boot manager. It was restored using the known GPT HD node of the internal ESP (disk 0 partition 1) and the internal BCD; internal boot was then verified with active BCD Q:, stock 22 SM, and no USB logs updated. This was test-environment recovery, not part of the USB mode's normal operation.

### Not tested / limits

- No physical unplugged-USB boot was performed by automation; normal default boot with the USB present and the zero-system-change snapshot verify the mechanism.
- Pure USB mode does not provide Windows display output or Gen3; those require the system profile/tasks. NVDEC/NVENC is only verified via boot-stage fuse logs; no actual encode/decode workload was run.
- BitLocker recovery, other USB drives/mainboards, DVI, dual 30HX, and the unresolved post-warm-reboot 4K160 display anomaly were not tested/fixed in this release.
- The installed system deployment was restored after testing; this machine therefore needs “卸载 / 清理” to demonstrate unplugged default behavior with the currently inserted media.

## v1.4.1 pre-unlock masked-core detection and safety warnings (2026-12-31)

Release/installed executable: 29,253,632 B, `FileVersion 1.4.1.0`, SHA-256:

```text
F24A7A7C399EE0AA48141BC9D3B8CCAD12E3E7920E95E2ADD0206767D61D22A0
```

The installed copy at `C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe` had the same hash. `config.ini` recorded `version=1.4.1` with `display=1 gen3=1 rebar=1 sm=1 media=1`. This release changed only C# sources (`SmCheck.cs`, `SafetyWarnings.cs`, `MainForm.cs`, `Installer.cs`, `AppPaths.cs`, `Program.cs`), the app manifest and documents. **No EFI, firmware payload, VBIOS override logic, startup task or USB staging layout changed.** The display EFI asset remained 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`.

### Detection (`src/SmCheck.cs`)

`SmCheck.Detect` is read-only. It loads `System32\nvcuda.dll` and calls `cuInit`, `cuDeviceGet`/`cuDeviceGetCount` and `cuDeviceGetAttribute(..., 16, ...)` for `CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT`; it parses the newest `\EFI\40HX\LOGS\L*.LOG` for `sms=` and `FUSE_FEATURES ... tpc=`; and it parses `\loader.log` for `TPC-UNLOCK` lines, the `GPCn detected disabled TPC mask=0x...` record and `TPC-UNLOCK: POST`. It never opens or writes the GPU for configuration.

- **Elevated probe on the final all-on system** (`SmCheckProbe.exe` compiled from `src\SmCheck.cs`): `success=True`, `cudaSm=24`, `efiSm=24`, `tpcUnlockActive=True`, `tpcStateKnown=True`, `disabledTpc=1`, `disabledSmFromLog=2`, mask `GPC0 mask=0x1（1 个 TPC，2 个 SM）`. The summary reported CUDA 24/24, that the latest EFI log shows 2 masked SMs, and that the card therefore has masked cores currently in the unlocked state.
- **Non-elevated probe**: CUDA still reported 24 SMs, but `Q:\loader.log` and the display logs were denied; the summary explicitly said the EFI logs could not be read and that it could not confirm whether TPC unlock was active on this boot (it did not claim there were no masked cores).
- **Message-branch probe** (`SmCheckTextProbe.cs`, compiled against `SmCheck.cs`, invoking the private `BuildSummary`): all six branches were exercised — (1) 22 SMs → 2 masked/unavailable SMs; (2) 24 SMs with a log mask → masked cores exist and are currently unlocked, with the mask text; (3) 24 SMs with logs unavailable → ambiguity warning; (4) 24 SMs with TPC disabled and no mask → likely no gain unless unlocked by another tool; (5) CUDA failure with EFI `sms=22` → fallback reports 22 SMs; (6) CUDA and EFI both unavailable → explicit detection failure. The exact output is in the build evidence `SmCheckTextProbe.txt`.

### Warnings and dialogs (`src/SafetyWarnings.cs`, `src/MainForm.cs`, `src/Installer.cs`)

- `MainForm` displays a persistent red warning next to the feature checkboxes: `警告：开核可能损毁显卡；显示解锁前必须断电清洁接口，异物短路可能烧毁显卡。`
- `ConfirmSmUnlockSafety` runs only when 24 SM is checked; it shows the detection summary and the GPU-damage warning and uses `MessageBoxButtons.YesNo`, `MessageBoxIcon.Warning`, `MessageBoxDefaultButton.Button2` (default **No**).
- `ConfirmDisplayCleaningSafety` runs only when the DP/DVI display unlock is checked; it warns that dust, metal debris, bent pins or other conductive debris in the monitor/30HX DP/DVI ports or cable plugs can short pins and burn the GPU or monitor, requires power-off cleaning with dry compressed air/lint-free cloth (no metal tools), and notes that the display unlock takes effect on the next boot.
- Both confirmations run in `OnInstall` before the final deployment summary/install and in `OnUsbRescue` after drive selection but before staging/formatting. Declining returns immediately without writing. Confirmations/cancellations are logged in the UI log; the detection result and both warning texts are logged by `Installer.Install` to `install.log`.
- Silent CLI installs (`--install-silent`) do not display interactive dialogs; `Installer` still logs the detection result and both warnings and adds a note that the GUI would require confirmation.
- Completion messages remind the user to fully shut down, unplug power and clean the connectors before the next boot (and the USB completion message reminds before using the rescue disk). If SM unlock is enabled, the completion message also reminds the user to stop/cancel if instability appears.

### UI verification

`SafetyUiHarness.exe` was compiled from the actual `src\*.cs` (except `Program.cs`) plus a test entry point and launched elevated; it instantiated the real `MainForm`, invoked the two private confirmation methods with the final all-on installed state, captured the windows and closed the dialogs via their “No” buttons. Evidence under `.tools\feature-test\safety-ui\` (build evidence, not shipped):

- `result.txt`: `ConfirmSmUnlockSafety returned True`; `ConfirmDisplayCleaningSafety returned True`; screenshots captured for `开核前核心屏蔽检测 / 显卡损毁警告` and `显示输出解锁前 / 接口清洁警告`.
- `sm-warning.png` and `display-warning.png`: the dialogs showed the expected detection (CUDA 24 SM, mask `GPC0 mask=0x1`) and cleaning text, with the default focus on **否(N)**.
- `main.png`: final all-on UI showing 24 SM, `ReBAR: 8 GiB`, `PCIe: Gen3 x16`, EFI `sms=24`, dual display 4K160, and the red safety warning; copied to `docs/images/screenshot.png`.
- `form-log.txt`: startup log `CMP 30HX 全功能一键解锁 v1.4.1`, detection line, `已确认开核前风险警告。` and `已确认显示输出接口清洁警告。`.
- `options-v141.png` (from `FeatureUiTest-v141.exe`, mode `main-off`): SM/media/display checkboxes were unchecked while the status line still showed the deployed all-on state; copied to `docs/images/options.png`.

The harness never clicked the final install button and did not write to the GPU, ESP or registry.

### Deployment and final cold boot

1. Final build at 2026-12-31 10:34:01 (`build.ps1`), 29,253,632 B, SHA-256 `F24A7A7C...`.
2. Installed with the final exe using elevated `--install-silent` at 10:34:10–10:34:19; `install.log` recorded `版本 1.4.1`, all five options on, the detection summary (`当前 CUDA 可用 SM 数：24 / 24`, `GPC0 mask=0x1（1 个 TPC，2 个 SM）`), the GPU-damage warning, the display-cleaning warning, `内嵌资源: old EFI=1522688 B, display EFI=549376 B`, ESP deployment and `BootNext=Boot0001`.
3. A full shutdown was issued at 10:34:36 and the machine was powered on; boot time `LastBoot=2026-12-31T10:35:44`.
4. Post-boot verification:
   - CUDA: `{"cuInit": 0, "cuDeviceGet": 0, "cuDeviceGetName": 0, "name": "NVIDIA CMP 30HX", "smCountStatus": 0, "smCount": 24}`.
   - `nvidia-smi`: BAR1 **8192 MiB**; Display Active `Enabled`, Display Attached `Yes`; 30HX/WDDM `3840×2160@160Hz`, Intel iGPU `3840×2160@59Hz`, both `Status=OK`, `ConfigManagerErrorCode=0`.
   - Gen3 task reached **Gen3 x16** (verified from the Gen3 log at ~10:36:04).
   - Planned tasks: only `CMP30HX-ChainBootNext` (`--boot-task`) and `CMP30HX-Gen3Speed` (`--gen 3 --wait 30`), both Ready/SYSTEM; no `TEMP-*` tasks.
   - ESP `Q:\EFI\30HX\FEATURES.CFG`: `TPC=1`, `MEDIA=1`, `DISPLAY=1`; `tu116-gen3.txt`, `tu116-rebar.txt`, `tu116-tpc-unlock.txt`, `tu116-media.txt` all =1.
   - Latest display log `L0000019.LOG` (2026-12-31T10:35:40): `CMPUNLOCKER-FEATURES: tpc=true media=true display=true`, `FUSE_SHADOWS ... tpc_unlk=0 sms=24`, `FUSE_FEATURES tpc=true media=true display=true`, `FUSE_DISPLAY_V2 READY devid=2189 sms=24`, `HANDOFF_READY Full`.
   - `loader.log` (10:35:38): `TPC-UNLOCK: PRE stat=(0x31,0x30,0x30)`, `GPC0 detected disabled TPC mask=0x1`, `TPC-UNLOCK: POST stat=(0x30,0x30,0x30) opt=(0x0,0x0,0x0)`, `CMP30HX-GEN3: SUCCESS`.

Evidence was collected in the build workspace (ignored `.tools\feature-test\final-v141-evidence\verification.txt` and the copied display/loader logs); it is not part of the distributed binary.

### Not tested / limits

- No physical hardware-damage experiment was performed; the warnings are advisory.
- Detection is a current CUDA SM count plus EFI/loader log inspection, not a direct physical fuse measurement; logs may be unavailable or stale, and a card already unlocked by another tool can be ambiguous.
- `--install-silent` logs without an interactive confirmation prompt.
- A transient 4K160 display anomaly after warm reboots was observed on this machine during earlier experiments; it was not resolved and is outside v1.4.1's scope. The final verification used a cold boot.
- No actual media decode/encode workload or physical USB boot was run for this release (unchanged from v1.4.0).

## v1.4.0 optional 24 SM, video and display unlocks (2026-12-31)

Release/installed executable: 29,242,368 B, SHA-256:

```text
B7CAE7B19B910D3939CDB4D504DB4C70EF7828ADC43C6AF81C53A4093C7D10D7
```

Display EFI asset: 549,376 B, SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`. It was built from the cmpunlocker baseline at `dcdf63d...` with `cmpunlocker-30hx-display.patch` and the new `cmpunlocker-30hx-features.patch` (Rust 1.101.0, `x86_64-unknown-uefi`). The installed copy had the same executable hash and `AssemblyVersion` `1.4.0.0`; `config.ini` recorded `version=1.4.0`.

The final all-on boot was performed with this final EFI asset and all-on `config.ini`. After that boot the installed UI executable was updated to the release build above; the only difference from the booted UI build was the shortened feature-group hint text (the EFI, installer logic, BootTask and boot configuration were unchanged). No additional reboot was performed after that UI-only text change.

### Runtime feature policy and real reboot tests

`\EFI\30HX\FEATURES.CFG` was written by the installer with explicit `TPC`, `MEDIA` and `DISPLAY` bits. The rebuilt display EFI parsed it and logged both the policy and the resulting fuse values. The tests used the installer option model via reflection for combinations that the UI passes to `Installer.Install`, and CUDA SM counts came from `nvcuda.dll` (`CU_DEVICE_ATTRIBUTE_MULTIPROCESSOR_COUNT`) rather than from the EFI log alone.

1. **Display on, 24 SM off, video off** (reboot 2026-12-31 01:32:36; capture `postboot-20261231-013300.txt`):
   - `config.ini`: `display=1 sm=0 media=0`; ESP markers `tu116-tpc-unlock.txt` and `tu116-media.txt` were absent.
   - `nvidia-smi`: Display Active `Enabled`, Display Attached `Yes`.
   - CUDA: **22 SM**.
   - EFI log: `CMPUNLOCKER-FEATURES: tpc=false media=false display=true`; `FUSE_SHADOWS ... tpc_unlk=0 sms=22`; `FUSE_FEATURES tpc=false media=false display=true ndec_opt=00000007 nvenc_opt=00000003 video_opt=0000000a`; `FUSE_DISPLAY_V2 READY devid=2189 sms=22`. The old-EFI summary listed only `Gen3` (no 24SM/NVDEC/NVENC).
   - Gen3 and ReBAR remained functional (Gen3 x16 via the task, BAR1 8192 MiB).

2. **Display off, 24 SM on, video on** (the final-code rerun booted at 01:40:10; capture `postboot-20261231-014033.txt`):
   - `config.ini`: `display=0 sm=1 media=1`; all four legacy markers (gen3/rebar/tpc/media) had been written; the new feature file was `TPC=1 MEDIA=1 DISPLAY=0`.
   - `nvidia-smi`: Display Active `Disabled`, Display Attached `No`; Windows exposed only the Intel/primary screen. The system and the agent session continued to work.
   - CUDA: **24 SM**.
   - EFI log: `CMPUNLOCKER-FEATURES: tpc=true media=true display=false`; `FUSE_SHADOWS ... tpc_unlk=0 sms=24`; `FUSE_FEATURES tpc=true media=true display=false ndec_opt=00000000 nvenc_opt=00000000 video_opt=00000000`; no `FUSE_DISPLAY_V2 READY` line. Old-EFI summary: `24SM/NVDEC/NVENC/Gen3`.
   - Registry: `vbios` and the 14 display-only RM values were removed; `EnableGpuFirmware=0`, `RmDisableGspLoad=1` and `RMPcieLinkSpeed=5` were retained. This was the revised "display off" behavior after an earlier run removed the GSP settings too; the earlier run also booted with display inactive and 24 SM. With GSP retained, the Gen3 task still needed several retries and reached Gen3 x16 (attempt 8, `status=0x0` at 01:40:38).

3. **Final all features on** (reboot 2026-12-31 01:44:02; capture `postboot-20261231-014426.txt`):
   - `config.ini`: all five switches `1`; feature file `TPC=1 MEDIA=1 DISPLAY=1`.
   - `nvidia-smi`: Display Active `Enabled`, Display Attached `Yes`; both screens were present again.
   - CUDA: **24 SM**; BAR1 8192 MiB; Gen3 x16 at 01:44:58.
   - EFI log: `CMPUNLOCKER-FEATURES: tpc=true media=true display=true`; `FUSE_FEATURES ... ndec_opt=00000000 nvenc_opt=00000000 video_opt=00000000`; `FUSE_DISPLAY_V2 READY devid=2189 sms=24`; `HANDOFF_READY`. Boot guard logged `ARM old Boot0002 (guard=true)`.
   - Tasks: `CMP30HX-ChainBootNext` and `CMP30HX-Gen3Speed` were Ready. Final screenshots: [images/screenshot.png](images/screenshot.png) (all-on) and [images/options.png](images/options.png) (illustrative unchecked selection).

### VBIOS, FWSEC and USB staging tests

- `--vbios-selftest` was run both while the display was enabled (running image `585ecb87...`) and while display was off (stock running image 326,656 B `3ac7eb34...`). The stock path was padded to 327,168 B `107fab88...`, produced the known `585ecb87...` display override, extracted the 40,432-byte FWSEC `f63a4c7b...`, and patched the new display EFI. The base FWSEC in the rebuilt EFI is at file offset `0x6B2F0`; the app now finds it by a fixed prefix plus SHA-256 validation instead of a hard-coded offset.
- USB `PrepareStage` was called with Gen3/ReBAR on, 24 SM off, video on and display off. It generated the complete staging tree, including `EFI\30HX\FEATURES.CFG` with `TPC=0`, `MEDIA=1`, `DISPLAY=0`, and a `USB_RESCUE_README.txt` listing the selected options and the display-off warning. No physical USB drive was involved.
- The GUI loaded the deployed selection from `config.ini` at startup (`sm.checked`, `media.checked`, `display.checked` matched `sm`, `media`, `display`); all three checkboxes had `AutoCheck=true`. Earlier manual checkbox captures also showed the three switches being toggled off independently.

### Not covered

- No actual NVDEC/NVENC playback or encoding workload was run; the video switch was verified through the display EFI's `FUSE_FEATURES`/NDEC/NVENC register values, old-EFI marker state and logs.
- No physical USB drive / USB UEFI boot test was performed for the new feature file; only the staging-tree and prior VHD format/bcdboot tests apply.
- No DVI, dual-30HX, additional VBIOS, Secure Boot on, or non-Windows-11 environment test was performed.
- The real P104Unlock state and other 40HX/P104 results are unchanged from the v1.3.0 tests above and were not re-exercised for v1.4.0.

## v1.3.0 conflict detection, cleanup and full uninstall (2026-12-31)

Final release/installed executable: 29,235,712 B, SHA-256:

```text
487C22C365DD82BF431AF11DE07CA8A13D4B90C97E65CE4DC3BE0FCD1C4A3C6A
```

The final installed copy had the same file hash and `AssemblyVersion` `1.3.0.0`; `config.ini` recorded `version=1.3.0`. No physical CMP 40HX or P104/P102/P106 card or active 40HX/P104 unlock installation was available. The only real third-party residue found on this machine was the P104Unlock register-backup directory.

### Real machine scan

- Hardware: NVIDIA CMP 30HX (`10DE:2189`); no 40HX/P104/P102/P106 display devices.
- Result: one component, `P104Unlock (P102/P104/P106)`, classified **无直接冲突** with no P104/P102/P106 hardware present. It contained `C:\ProgramData\PSeriesUnlockNative` with 5 `.state` files:
  - `1280.state`, `2304.state`, `gen2boot-bsrcio.state`, `gen2boot-mydrivers.state`, `gen2boot-seavo.state`.
- No 40HX boot entries, ESP files, tasks, services, program directories, Run values or registry keys were present. No P104 program directory/task/service was present beyond the state directory.
- `cmp-display`/legacy CMP30HX display tasks are project/legacy items and were intentionally excluded from 40HX/P104 detection; the uninstall path removes them.
- The state directory was left untouched by the uninstall tests. Its cleanup/restore path was exercised with a synthetic directory rather than deleting the real recovery data.
- GUI result screenshot: [images/conflict.png](images/conflict.png).

### Synthetic detection regression

The following temporary fixtures were created and then removed:

- 40HX: a firmware entry `40HX TEST CONFLICT ENTRY`, task `40HX PCIe Gen3 Bring-up`, Run value `40HXGen2-DetectTest-<guid>`, `C:\ProgramData\40HXUnlock`, and a folder containing `40HXInstaller.exe`.
- P104Unlock: task `P104Unlock-AutoX16` plus the real `PSeriesUnlockNative` directory and a temporary folder containing `unlock-x16.ps1`, `launch-hidden.vbs` and `engine\PSeriesUnlock.exe`.
- P104Gen2x4 / P2UNLOCK: `C:\ProgramData\P104Gen2x4` and `C:\ProgramData\P2UNLOCK` directories.

`ConflictScanner.Scan()` returned 4 components: 40HX as **直接冲突**, P104Unlock as **潜在冲突**, and P104Gen2x4/P2UNLOCK as file-only residue. All temporary tasks, Run value, firmware entry, and directories were removed after the scan.

### Cleanup / restore regression

Tested operations, each removed and then restored via `conflict-backup` (content/hash/key/task checks):

- file and recursive directory with nested content;
- HKCU registry value;
- SYSTEM scheduled task and a current-user task created via `schtasks /create`;
- Windows service registration;
- UEFI boot entry with `BootOrder`/`BootNext` snapshot (synthetic Boot0002);
- ESP file and a synthetic 40HX `bootx64.efi.40hx.bak` fallback relationship (stored under a temporary `\EFI\ConflictTest-*` directory, not the real `\EFI\Boot\bootx64.efi`);
- self-delete helper: an elevated child process exited, and the helper deleted the specified temporary directory.

One issue found by the tests: `Register-ScheduledTask -Xml` rejects a `schtasks`-created current-user task whose exported XML contains a bare short username (`<UserId>diannao</UserId>`). `ConflictCleaner.RestoreTask` now retries with the user normalized to a SID; this passed for both SYSTEM and current-user tasks. The real 40HX task is expected to be SYSTEM; this fallback matters for P104Unlock's `schtasks /create /sc onlogon` task.

### Full uninstall regression

1. A first full uninstall run from the release executable removed the installation directory, tasks, ESP files, GPU profile/`vbios` and `cmp-display`, and self-deleted. However, the post-check found one `CMP30HX Unlock` firmware entry still present and an old `\EFI\CMP30HX\CMP30HX.EFI.bak` file left in the project directory.
2. `RemoveProjectBootEntries` was changed to use raw-NVRAM scans with retries and post-verification; uninstall now verifies that no `CMP30HX` firmware entry remains and deletes the entire `\EFI\CMP30HX` and `\EFI\30HX` directories (including old `.bak` files).
3. After reinstalling v1.3.0, a second instrumented uninstall removed 1 `CMP30HX` firmware entry, the two project tasks, all ESP project files/directories, GPU display profile/`vbios`, `C:\ProgramData\cmp-display`, and the installation directory; `RemoveProjectBootEntries`/`ProjectBootEntriesPresent` and the UI-independent self-delete helper passed. `PSeriesUnlockNative` remained present.
4. The final release build was reinstalled. The final state (2026-12-31 01:01) was:
   - installed exe 29,235,712 B, SHA-256 `487C22C365DD82BF431AF11DE07CA8A13D4B90C97E65CE4DC3BE0FCD1C4A3C6A`, version 1.3.0;
   - tasks `CMP30HX-ChainBootNext` and `CMP30HX-Gen3Speed` Ready; no legacy `CMP30HX-DisplayBootNext`/`CMP30HX-PCIe-Speed` tasks;
   - raw NVRAM Boot entries: `Boot0000` Windows Boot Manager and `Boot0001` CMP30HX Unlock; `BootOrder=Boot0001,Boot0000`; `BootNext=Boot0001`;
   - ESP: `\EFI\CMP30HX\CMP30HX.EFI`, `\EFI\30HX\BOOTX64.EFI`, markers, `tx.ini`, `chain-target.txt`, payload files and `\EFI\40HX\LOGS` present; no `\loader.log` until the next chain boot (the installer creates the chain but does not generate runtime logs until reboot);
   - GPU class key `0001`: `vbios`, `EnableGpuFirmware`, `RmDisableGspLoad`, `RMPcieLinkSpeed` present; `cmp-display` present because the installed `Gen3Set.exe --status` recreates its hard-coded log file during normal status refreshes.
5. Repeated test installs produced a second `CMP30HX Unlock` boot entry in the test environment. Raw NVRAM inspection was used to remove the duplicate (`Boot0002`) and restore `BootOrder=Boot0001,Boot0000`; the final state above has one project entry. No unknown task references to the project executables were found.

### Not covered

- No reboot occurred after the final v1.3.0 reinstall, so the final display/Gen3 boot chain was not revalidated end-to-end; the install/boot chain code is unchanged from the previously reboot-verified v1.1.1.
- No physical 40HX/P104 hardware was available; no active 40HX or P104 unlock software could be cleaned for real. The real P104Unlock state backup was not deleted.
- The 40HX `bootx64.efi` real fallback was not modified; only the synthetic ESP fallback test and code validation were performed.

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
- A reboot was still required to load the new display override; it was not performed automatically as part of the installer. The later v1.1.1 install/reboot verification is recorded below.

## v1.1.1 post-install reboot verification (2026-12-30)

- The latest v1.1.1 install recorded `install_time=2026-12-30 23:16:43` in `config.ini`.
- Windows rebooted at 23:19:25. The SYSTEM guard task logged `ARM old Boot0001 (guard=true)` at 23:19:54.
- After boot, the machine reported:
  - CMP 30HX display `Enabled / Attached`;
  - BAR1 `8192 MiB`;
  - PCIe `Gen3 x16`;
  - display EFI `sms=24, display=ready` and the legacy 24SM/TPC, NVDEC/NVENC, Gen3 chain.
- This closes the v1.1.1 real-stock-image install → reboot → load-the-generated-override verification loop.

## v1.2.0 USB boot/rescue tests (2026-12-30)

No physical USB flash drive was attached during these tests. The USB builder was exercised on a temporary VHD using the same internal `UsbRescue.CreateCore` path with its developer-only non-removable override; the shipped GUI path still restricts selection to `DriveType.Removable`.

Release executable: 29,169,152 B, SHA-256 `AB78994B2FC4B1FB057B0E0DCD5CE7ED305E5CC8BFF37BE7D4A672CA5CE0B106`.

### Staging tree

- Current running VBIOS at test time: 327,168 B, SHA-256 `585ecb87...` (the v1.1.1 display override); FWSEC 40,432 B `f63a4c7b...`; rebuilt display EFI SHA-256 `AE77228C...`.
- Generated stage tree contained:
  - `EFI\Boot\BOOTX64.EFI` and `EFI\CMP30HX\CMP30HX.EFI` (legacy EFI, 1,522,688 B);
  - `EFI\30HX\BOOTX64.EFI` (display EFI, 544,768 B);
  - all seven legacy payloads at the root;
  - `tx.ini`, `chain-target.txt`, the four `tu116-*.txt` markers;
  - `Tools\CMP30HX-Unlocker-AllInOne.exe`, `Tools\licenses\`, `Tools\rescue-build-info.txt`, `Tools\display-override-auto.rom`;
  - `USB_RESCUE_README.txt`.
- The staging tree itself does not contain `EFI\Microsoft\Boot`; those files are written directly to the USB volume by `bcdboot /s` so that the BCD is generated for the current Windows installation.

### Whole-volume test on a temporary VHD

- Created a 512 MB MBR VHD with one FAT32 volume (`USBTEST`, letter `V:`), attached temporarily.
- Ran the internal USB-create path. It completed:
  - staging + VBIOS/FWSEC validation before formatting;
  - `Format-Volume -DriveLetter V -FileSystem FAT32 -NewFileSystemLabel CMP30HX ...`; verified returned filesystem `FAT32`;
  - `bcdboot C:\Windows /s V: /f UEFI` -> exit 0, without a persistent firmware boot entry;
  - copy of the chain/tools tree and verification.
- Resulting files:
  - `\EFI\Boot\BOOTX64.EFI` = legacy EFI, SHA-256 `ADBCA749...`;
  - `\EFI\CMP30HX\CMP30HX.EFI` = legacy EFI, SHA-256 `ADBCA749...`;
  - `\EFI\30HX\BOOTX64.EFI` = display EFI, SHA-256 `AE77228C...`;
  - `\EFI\Microsoft\Boot\bootmgfw.efi` = 3,086,848 B, SHA-256 `3F8A4CBB...`;
  - `\EFI\Microsoft\Boot\BCD` = 20,480 B;
  - `\Tools\CMP30HX-Unlocker-AllInOne.exe`, `\Tools\rescue-build-info.txt`, `\USB_RESCUE_README.txt`.
- `bcdedit /store V:\EFI\Microsoft\Boot\BCD /enum` showed a Windows Boot Manager targeting `\EFI\Microsoft\Boot\bootmgfw.efi` and a Windows 11 loader with `device=partition=C:`, `osdevice=partition=C:`, and `path=\Windows\system32\winload.efi`.
- `BootOrder` and `BootNext` were unchanged before/after (`BootOrder=Boot0001,Boot0000`; `BootNext=Boot0001`). No new `BootXXXX` entry was created by the USB builder.

### GUI layout check

- A test harness built from the same sources displayed the main form and the USB dialog at 150% DPI.
- The main button row fits seven buttons; the dialog uses the same manual DPI scaling as the main form, so text and controls align properly.
- A real removable drive was not available to test the full UI confirmation → format → background-worker interaction on physical hardware.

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

- The v1.5.0 physical USB test covered a 16 GB drive and a real UEFI boot; BitLocker recovery, other drives/mainboards and v1.6.0 file-source USB boot on physical media remain unverified. v1.6.0's physical USB was absent, so its file-source USB build was verified only on a temporary VHD.
- USB drives larger than 32 GB may fail to format as FAT32 on Windows versions with the older built-in limit; see the README.
- The U盘 builder copies the running tool into `Tools\`; re-repairing an internal ESP by running that copy from a USB-booted Windows was not exercised.
- Other 30HX boards / VBIOS versions were not tested; v1.1.x accepts structurally matching image chains but only 90.16.58.00.21 is hardware-validated.
- Other ASUS/CMP 30HX VBIOS versions and other board vendors were not tested. No VBIOS version string gate exists, but the patch's layout and FWSEC metadata checks may reject them.
- The "卸载 / 清理" button was exercised destructively in the v1.3.0 and v1.5.0 test cycles; it was not run again after the final v1.6.0 all-on installation (which would remove the current verified unlock chain).
- Driver versions other than 621.72 were not exercised. Drivers without `NvAPI_GPU_GetVbiosImage` cannot use the default NVAPI extraction, but can use v1.6.0's GPU-Z file source if other runtime requirements are met.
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
