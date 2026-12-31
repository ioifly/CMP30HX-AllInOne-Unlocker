# CMP 30HX All-in-One Unlocker v1.5.0

v1.5.0 在“一键部署”中新增 **U 盘启动模式**：主界面“部署方式”可选“安装到本机系统”或“U 盘启动（只写 U 盘，不改本机系统）”。选择 U 盘启动后，主按钮变为“一键写入 U 盘启动”，只格式化和写入所选 U 盘，不写内部 ESP、GPU 注册表 profile/vbios、计划任务、固件启动项、BootOrder/BootNext 或本机安装目录。构建日志和安全提示只保存在 U 盘 `Tools\usb-build.log`。

本版还修复了 U 盘与内部启动链的冲突：U 盘显示 EFI 改用独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`；卸载时用 `bcdedit` 清理 BCD 固件应用条目，避免 `CMP30HX Unlock` 在重启后被固件恢复。内嵌 EFI/VBIOS/固件资产没有变化，v1.4.1 的开核前检测、损毁警告和接口清洁警告继续保留。

## 新增与改动

### 1. 部署方式选择与一键 U 盘写入

- 主界面新增“部署方式”单选组：
  - **安装到本机系统（写 ESP / 注册表 / 任务）**；
  - **U 盘启动（只写 U 盘，不改本机系统）**。
- 选择 U 盘模式后，主按钮变为 **一键写入 U 盘启动**；原“U盘救援”按钮保留为快捷入口，会自动切换到 U 盘模式。
- U 盘模式只写 U 盘：VBIOS 读取、显示覆盖/FWSEC 重建、暂存校验在系统临时目录完成后删除；格式化 U 盘为 FAT32，写入旧版解锁 EFI、按当前 VBIOS 重建的显示 EFI、功能开关、Windows Boot Manager/BCD 和工具副本。
- U 盘构建器不写 `C:\ProgramData\CMP30HX-Unlocker`，也不写本机 `install.log`；构建日志写入 U 盘 `Tools\usb-build.log`。
- 本机已安装系统解锁时选择 U 盘模式，会显示红色警告：本模式不会移除现有系统部署；拔掉 U 盘后仍按现有系统安装生效。要恢复默认，请先“卸载 / 清理”并重启。

![制作 U 盘启动盘的确认对话框（v1.5.0；只写 U 盘，不写内部 ESP/注册表/任务/固件启动项）](images/usb-dialog.png)

### 2. 纯 U 盘启动能解锁什么（实测）

在未安装系统部署的原厂状态（Secure Boot 关闭）下，实体 16 GB U 盘启动进入 Windows 后实测：

| 功能 | 纯 U 盘启动 Windows 内结果 |
|---|---|
| 24 SM 开核 | **24 SM**（CUDA 报告；原厂 22 SM） |
| 8 GiB ReBAR | **8192 MiB** |
| DP/DVI 显示输出 | **Disabled/No**（未启用；需要系统显示 profile） |
| PCIe Gen3 | `cur=Gen1 x16 max=Gen2 x16 cap=Gen2`；运行中请求 Gen3 返回 `0x56`，不生效 |
| NVDEC/NVENC | 启动阶段 fuse 日志显示已解锁；未做实际编解码负载测试 |

U 盘启动链的 EFI 日志仍显示执行了 Gen3/24SM/视频/显示阶段（`CMPUNLOCKER-FEATURES: tpc=true media=true display=true`、`sms=24`、`FUSE_DISPLAY_V2 READY`、`HANDOFF_READY Full`），但 Windows 内的显示 VBIOS 覆盖、显示/RM profile 和 Gen3 启动任务属于系统部署，纯 U 盘模式不会写入，因此进入 Windows 后只有 24 SM 与 8 GiB ReBAR 保持。需要 Windows 内显示输出或 Gen3 时，请使用“安装到本机系统”部署。

### 3. 拔掉 U 盘恢复默认

- **本机未安装系统部署**：U 盘模式不写系统；不选择 U 盘启动（或拔掉 U 盘）时正常启动即原厂默认。实测普通重启后恢复 **22 SM / 64 MiB BAR1 / 显示关闭**，U 盘日志不再更新。
- **本机已安装系统部署**：U 盘模式不会移除它；拔盘不会恢复默认，需先在软件中执行“卸载 / 清理”并重启。
- 本机最终已恢复为 v1.5.0 全开系统部署（以保留 30HX 显示/Gen3）；如要在这台机器上体验“纯 U 盘、拔盘默认”，请先卸载系统部署，再选择 U 盘启动写入。

### 4. 独占显示 EFI 路径与启动链冲突修复

旧版解锁 EFI 的 `chain-target.txt` 会在启动时对所有卷优先查找目标显示 EFI。测试发现，如果 U 盘也写入内部使用的 `\EFI\30HX\BOOTX64.EFI`，插入 U 盘时内部旧 EFI 会先选中 U 盘显示 EFI，导致活动 BCD 变成 U 盘并改写固件条目。

v1.5.0 将 U 盘显示 EFI 移到独占路径：

```text
U 盘：   \EFI\CMP30HX-USB\BOOTX64.EFI
内部ESP：\EFI\30HX\BOOTX64.EFI
```

U 盘不再包含内部的共享显示路径。实机验证：U 盘保持插入并启动内部系统部署时，U 盘日志不更新，内部 ESP 日志正常更新，活动 BCD 为内部 `Q:`，显示 Enabled、24 SM、BAR1 8192 MiB、Gen3 x16，内部启动链未被劫持。旧版 v1.2–v1.4 制作的 U 盘请用 v1.5.0 重新制作。

### 5. 卸载时 BCD 固件条目彻底清理

测试发现仅删除 UEFI `BootXXXX` 和 `BootOrder` 引用的项目启动项后，固件会在下一次启动时从 BCD 固件应用对象恢复 `CMP30HX Unlock`。v1.5.0 在卸载流程中加入 `bcdedit /enum firmware` 扫描和按 GUID 删除项目条目：

- `UefiBoot.RemoveProjectEntriesWithBcdEdit()` 删除描述含 `CMP30HX` 的 BCD 固件应用条目；
- 卸载后同时检查原始 `BootXXXX` 和 BCD 视图均无项目条目；
- 手动 `bcdedit /delete {GUID}` 已确认可跨重启持久移除；合成的 `CMP30HX TEST ENTRY` 也由新方法成功清理。

### 6. 命令行

```powershell
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E gen3=1,rebar=1,sm=0,media=1,display=0
```

只接受可移动 U 盘盘符，**无交互确认**，会格式化 U 盘；开核检测结果和两条安全警告写入 U 盘 `Tools\usb-build.log`。静默构建在格式化前失败时会在 `%TEMP%\CMP30HX-usb-build-error.txt` 追加一条诊断（临时目录文件，不写安装目录）；GUI 失败只显示在界面日志/对话框。请仅在已确认风险后使用。

### 7. 构建版本

- `AppVersion` / `AssemblyVersion` / `FileVersion` / 清单版本更新为 `1.5.0` / `1.5.0.0`；`config.ini` 记录 `version=1.5.0`。
- 最终构建：29,264,384 B，SHA-256 `5B7FF5AD2B786021A24DE60100A23BC41D40196563EACB44E009E194551AB30F`；安装在 `C:\ProgramData\CMP30HX-Unlocker` 的副本哈希相同。
- 未改动 `assets/` 中的 EFI/VBIOS/固件载荷：显示 EFI 仍为 549,376 B、SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。U 盘使用的是同一个显示 EFI 模板，只是写入独占路径。

## 验证摘要

在 ASUS CMP 30HX（VBIOS `90.16.58.00.21`，驱动 621.72，Secure Boot 关闭，Intel 核显副屏）和实体 16 GB U 盘（FAT32、卷标 `CMP30HX`）上完成：

- **零系统改动构建**：制作 U 盘前后对 `C:\ProgramData\CMP30HX-Unlocker`、ESP、GPU 注册表 profile/vbios、任务、固件启动项/BootOrder/BootNext、Windows 启动文件哈希做快照对比，结果完全一致；`install.log` 未写入，构建日志只在 `E:\Tools\usb-build.log`。
- **纯 U 盘启动**：U 盘 `loader.log`/`L0000001.LOG` 由本次启动生成；Windows 内 CUDA **24 SM**、BAR1 **8192 MiB**、显示 **Disabled/No**、Gen3 为 **Gen1/上限 Gen2**；无系统安装目录、ESP 项目文件、任务或注册表 profile 产生。
- **普通重启恢复默认**：不选择 U 盘直接重启后 CUDA **22 SM**、BAR1 **64 MiB**、显示 **Disabled/No**；U 盘日志时间不变；活动 BCD 回到内部 `Q:`。
- **独占路径**：最终 U 盘 `chain-target.txt` 为 `\EFI\CMP30HX-USB\BOOTX64.EFI`，旧的共享路径 `\EFI\30HX\BOOTX64.EFI` 不存在。
- **内部链与 U 盘共存**：U 盘插入时安装/重启最终全开系统部署：U 盘日志保持 11:31 不变，内部 `Q:\loader.log` 11:36:06、内部显示日志 `L0000001.LOG` 11:36:08 更新；活动 BCD 为内部 Q:；BootTask `ARM old Boot0000 (guard=true)`；CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **x16**。
- **卸载清理**：最终卸载后 `bcdedit /enum firmware` 中 `CMP30HX` 项目条目为 0；此前复现的原始 BootXXXX 删除后重启恢复问题已由 `bcdedit` 清理解决。
- 未测试：BitLocker 恢复、其他品牌/容量 U 盘、其他主板固件、实际 NVDEC/NVENC 编解码负载、DVI、双 30HX；物理拔插未由自动化执行（以普通重启不选 U 盘和零系统改动验证机制）。本机 4K160 热重启后短暂画面异常仍未解决，不在本版范围。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,264,384 B，`FileVersion 1.5.0.0`
- SHA-256 `5B7FF5AD2B786021A24DE60100A23BC41D40196563EACB44E009E194551AB30F`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`（U 盘启动模式，未安装系统解锁）、`usb-installed-warning.png`（本机已有系统部署时的红色警告）、`usb-dialog.png`（U 盘启动盘确认对话框）、`options.png`（功能可取消示例）、`sm-warning.png`、`display-warning.png`、`conflict.png`
- 发布说明：`RELEASE_NOTES_v1.5.0.md`

## 注意事项

- **纯 U 盘模式不支持 Windows 内显示输出与 Gen3**；需要它们请使用系统部署。U 盘模式仍然提供 24 SM 与 8 GiB ReBAR 的启动时解锁。
- 如果本机已安装系统解锁，U 盘模式不会删除它；拔掉 U 盘不会恢复默认。要切换为纯 U 盘解锁，请先“卸载 / 清理”并重启。
- 旧版 v1.2–v1.4 的 U 盘不要在本版系统部署旁边继续使用；请用 v1.5.0 重新制作（独占显示 EFI 路径）。
- Secure Boot 必须关闭；BitLocker 从 U 盘启动可能需要恢复密钥（未测试）。其他 U 盘/主板固件需自行确认能在启动菜单选择。
- 本工具不刷写 VBIOS/SPI、不写 OTP；U 盘模式、系统部署和显示覆盖都是可删除/可重写的配置。
- 详细限制见 README、`docs/VERIFICATION.md` 和 `docs/ARCHITECTURE.md`。

## 引用项目

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README、`docs/VERIFICATION.md` 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
