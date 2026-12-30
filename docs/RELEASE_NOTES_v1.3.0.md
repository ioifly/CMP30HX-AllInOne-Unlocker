# CMP 30HX All-in-One Unlocker v1.3.0

v1.3.0 新增 **40HX / P104 解锁软件冲突检测**、冲突清除/还原，并重写 **卸载 / 清理**，使其清除本项目产生的全部文件与系统改动后自删除安装目录。

## 新增功能

### 40HX / P104 解锁软件冲突检测

主界面新增“冲突检测”按钮。只读扫描以下内容：

- UEFI 启动项（`40HX`/`CMP40`/`P104`/`P102`/`P106`/`P2UNLOCK`/`PSeries*`）；
- ESP 文件：`\EFI\40HX\40HXUNLK.EFI`、`REBAR.CFG`、`GEN3.CFG`、`DEVID.CFG`、`DISPLAY.CFG`、`\EFI\Boot\bootx64.efi.40hx.bak`、共享日志、`\40hx_log.txt` 等；
- 计划任务、Windows 服务/驱动、HKCU/HKLM Run 值、`HKLM\SOFTWARE\40HXUnlock`、已知 ProgramData/Program Files 目录、程序目录标记文件、运行中的解锁工具进程；
- 显示设备类键中的 40HX（`10DE:1F0B/1F06/1F07`）和 P104/P102/P106（`1B87/1BC7/1B07/1C07/1C09`）显卡。

识别并分组：

- **CMP 40HX Unlock**（Cyridd/cmpunlocker Windows 工具及其旧 Gen2/Gen3 任务、服务、ESP 布局）；
- **P104Unlock**（`P104Unlock-AutoX16` 任务、`PSeriesUnlockNative` 状态、脚本/引擎标记）；
- **P104Gen2x4 / P104-2.0x16**（`P104 PCIe Gen2x4 Bring-up` 任务、`P104Gen2x4*` 服务、ProgramData/Program Files）；
- **P2UNLOCK**（服务与 ProgramData/Program Files）；
- 其他匹配的 40HX/P104 启动项、任务、服务、ESP 文件。

每个组件显示与本项目的冲突等级：

- 40HX 与本项目共享 `\EFI\40HX` 文件/显示日志读取路径、或存在 40HX 固件启动项时为“直接冲突”；只有任务/服务/回退文件时为“潜在冲突”；
- P104 一般不与本项目共享文件；有启动任务/服务/驱动时为“潜在冲突”，有重叠 UEFI 启动项/ESP 文件时为“直接冲突”；
- 只有程序/数据文件残留时为“无直接冲突”。

本机实际扫描发现：`C:\ProgramData\PSeriesUnlockNative` 下有 5 个 `.state` 寄存器原值备份，没有对应的 P104 Unlock 程序、任务或服务，也没有 40HX 残留；本机只有 CMP 30HX，没有 40HX/P104/P102/P106 显卡。该真实状态备份未被自动删除。

### 冲突清除 / 还原

- 勾选组件后可“清除选中”；清理前会先备份到 `C:\ProgramData\CMP30HX-Unlocker\conflict-backup\<时间戳>\`。
- 备份包括文件/目录、计划任务 XML、服务/注册表导出、启动注册表值和 `BootOrder`/`BootNext`/`BootXXXX` 快照。
- “还原上次清理”可还原文件/目录、任务、服务注册、注册表值、固件启动项和启动选择。
- 40HX 的 `bootx64.efi.40hx.bak` 会先校验（非空、非解锁 EFI、当前 bootx64 未被其他程序改坏）再恢复默认回退；不会覆盖被其他程序修改过的启动文件。
- P104Unlock 的 `PSeriesUnlockNative\*.state` 是恢复用数据；工具会先备份再删除，并在 UI 中警告。
- 清除 40HX 不会改写其显卡级显示/电源注册表 profile、快速启动/ASPM 等其他第三方设置。
- 当前用户由 `schtasks /create` 创建的任务在还原时，如果 XML 只有短用户名，会先解析为本机 SID 再注册（已通过 SYSTEM 与当前用户任务的回归测试）。

### 完整卸载 / 清理

“卸载 / 清理”现在会：

- 删除 `C:\ProgramData\CMP30HX-Unlocker\` 整个安装目录（程序、工具、配置、许可证、日志、安装备份、`conflict-backup`）；
- 移除本项目任务 `CMP30HX-ChainBootNext`、`CMP30HX-Gen3Speed`，以及旧版集成显示任务 `CMP30HX-DisplayBootNext`、`CMP30HX-PCIe-Speed`；
- 移除所有含 `CMP30HX` 的固件启动项、更新 `BootOrder` 并回退 Windows Boot Manager；
- 删除 ESP 的 `\EFI\CMP30HX\`、`\EFI\30HX\` 项目目录（含旧 `.bak`）、载荷、marker、`tx.ini`、`chain-target.txt`、`loader.log` 和共享显示日志；
- 删除 GPU 显示/RM 注册表 profile 与 `vbios`；
- 删除旧版显示安装器目录 `C:\ProgramData\cmp-display`；
- 启动自删除辅助进程，在程序退出后删除安装目录，主窗口随后自动关闭。

不自动删除：桌面/下载目录/构建目录中的副本、外置 U 盘救援盘、40HX 的 `\EFI\40HX\REBAR.CFG`、P104Unlock 的 `PSeriesUnlockNative`、40HX 显卡级 profile 等非本项目文件。

**卸载不保留备份和日志。** 清理后的 `conflict-backup` 也不能再用于“还原上次清理”，请先还原再卸载。

## 验证摘要

- 合成检测回归：正确识别 40HX（直接冲突）、P104Unlock（潜在冲突）、P104Gen2x4 与 P2UNLOCK（文件残留）；测试夹具全部移除。
- 清除/还原回归通过：文件/目录、HKCU 值、SYSTEM 与当前用户任务、服务注册、UEFI 启动项及 `BootOrder`/`BootNext`、ESP 文件、40HX 启动回退关系。
- 完整卸载回归：第一轮暴露出固件项/旧 `.bak` 清理问题，已增加原始 NVRAM 重试与校验、项目 ESP 目录整目录删除；第二轮卸载实际移除固件项、全部任务、ESP 文件/目录、注册表 profile、`cmp-display` 和安装目录，并自删除；P104Unlock 状态保留。最终重新安装 v1.3.0。
- 本机最终安装状态：任务 `CMP30HX-ChainBootNext`、`CMP30HX-Gen3Speed` Ready；CMP30HX 固件启动项 1 个；`BootOrder=Boot0001,Boot0000`、`BootNext=Boot0001`。
- **尚未实现**：实体 40HX/P104 硬件上的真实残留清理；最终 v1.3.0 重装后的再次重启验证（安装/引导链代码与已验证的 v1.1.1 相同，本次主要变化在冲突检测、清理和卸载）。
- 详细测试记录见仓库 `docs/VERIFICATION.md`。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,235,712 B
- SHA-256 `487C22C365DD82BF431AF11DE07CA8A13D4B90C97E65CE4DC3BE0FCD1C4A3C6A`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`、`conflict.png`

## 注意事项

- 清除冲突组件会停止服务、删除任务和程序目录；请先关闭 40HX/P104 相关程序。
- P104Unlock 的 `.state` 状态可能用于 PCIe 链路恢复；确认不需要后再清除。
- 卸载会永久删除安装备份、日志和冲突还原数据。
- 仅检测已知/常见 40HX/P104 残留，不是完整系统取证。

## 引用项目

冲突识别使用了以下公开项目的任务名、路径和文件布局作为互操作性参考；未复制其代码，也未在本项目中再分发其二进制：

- [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker)
- [luandapipi91/P104Unlock](https://github.com/luandapipi91/P104Unlock)
- [skbskhud/p104-unlock-v3](https://github.com/skbskhud/p104-unlock-v3)
- [kagenouReal/p104-unlock-v3](https://github.com/kagenouReal/p104-unlock-v3)
- [kagenouReal/P2UNLOCK](https://github.com/kagenouReal/P2UNLOCK)

完整项目和许可说明：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
