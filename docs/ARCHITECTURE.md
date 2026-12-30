# Architecture

## Boot chain

```text
firmware BootNext
        │
        ▼
\EFI\CMP30HX\CMP30HX.EFI              旧版 CMP30HX Unlocker EFI (legacy asset)
        │  reads \tx.ini, \tu116-*.txt, \chain-target.txt
        ▼
\EFI\30HX\BOOTX64.EFI                 显示解锁 EFI (built from cmpunlocker + display patch)
        │  display fuse shadows, DispPLL/UPHY/HPD/AUX, HANDOFF_READY
        ▼
\EFI\Microsoft\Boot\bootmgfw.efi      Windows Boot Manager
```

- 旧 EFI 的 `tu116-gen3.txt`、`tu116-rebar.txt`、`tu116-tpc-unlock.txt`、`tu116-media.txt` 控制 Gen3/ReBAR/开核/视频。当前 GUI 中 Gen3 和 ReBAR 可切换，开核/视频固定写 marker。
- `chain-target.txt` 指向显示 EFI。旧 EFI 加载它；显示 EFI 完成显示 bring-up 后再链 Windows。
- 显示 EFI 自带的 fuse 阶段还会执行 TPC/视频解锁，因此当前即使去掉旧 EFI 的 TPC marker，显示解锁运行时仍可能给到 24 SM / 视频。这是当前“开核/视频固定”限制的来源；要真正可选，需要重新构建显示 EFI。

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

## Installer

1. Validate admin, GPU (`10DE:2189`), VBIOS `90.16.58.00.21`, Secure Boot off, display driver/`nvidia-smi`.
2. Extract embedded assets and back up registry key / ESP files / Boot variables / task XMLs.
3. Copy the app, `Gen3Set.exe`, `GPU-Z.exe`, and licenses to `C:\ProgramData\CMP30HX-Unlocker\`.
4. Write ESP files and feature markers, including the display EFI and its VBIOS override.
5. Write GPU class-key display/RM profile and the `vbios` override; install/disable conflicting tasks.
6. Find or create the old CMP30HX Unlocker firmware boot entry (new entries are constructed from Windows Boot Manager's HD device path), register tasks, write `config.ini`, arm `BootNext`.
7. Delete the temporary staging directory.

The installer does not install or modify a driver, does not flash the VBIOS/SPI, and does not write OTP/fuses.

## Display/RM registry profile

The installed display profile uses `EnableGpuFirmware=0`, `RmDisableGspLoad=1`, `RMEnableIMP=0`, display fuse/mux/DDC keys, `RMPcieLinkSpeed=5` (Gen3), etc. The 327,168-byte VBIOS override is stored in the binary `vbios` value. A driver reinstall can recreate the GPU class key and erase these values; re-run the installer after driver changes.

## Tests and evidence

See [VERIFICATION.md](VERIFICATION.md).

## Known design limits

- Display output is required by this integration; it is not a no-display mode.
- 24 SM/video/display are forced on by the current display EFI.
- Only VBIOS 90.16.58.00.21 is accepted.
- Boot guard relies on display EFI logs; no separate watchdog service.
- The uninstall path removes this tool but does not restore the previous old-unlocker/display configuration (backups are retained).
