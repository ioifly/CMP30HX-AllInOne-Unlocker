# CMP 30HX 全功能一键解锁 (CMP 30HX All-in-One Unlocker)

面向 **ASUS / NVIDIA CMP 30HX（TU116，`10DE:2189`）** 的单文件图形化工具：把 PCIe Gen3、8 GiB ReBAR、24 SM 开核、NVDEC/NVENC 视频编解码和 DP/DVI 显示输出解锁整合成一次部署；v1.2.0 起可在 GUI 中制作 U 盘启动/救援盘；v1.3.0 起可检测 40HX/P104 解锁软件残留并清除/还原冲突，卸载会清除本项目的全部文件和系统改动；v1.4.0 起 24 SM、视频编解码和显示输出也改为可独立取消。

v1.2.0 的 **U 盘启动/救援盘** 会把当前解锁 EFI 链、按当前 VBIOS 重建的显示解锁 EFI，以及由 Windows `bcdboot /s` 生成的 Windows Boot Manager/BCD 写入 U 盘。制作过程不新增或删除固件启动项，也不改写内部 ESP 的启动链。

v1.3.0 的 **冲突检测** 会扫描 UEFI 启动项、ESP 文件、计划任务、服务、启动注册表值、ProgramData、程序目录和运行中的进程，检测 40HX（cmpunlocker Windows 工具）和 P104 系列（P104Unlock、P104Gen2x4、P2UNLOCK 等）解锁软件残留；清除前自动备份，可还原上次清理。**卸载 / 清理** 会删除安装目录、全部任务、所有 CMP30HX 固件启动项、ESP 项目文件、显示/RM 注册表 profile、旧版显示安装器目录、日志和备份，并自删除安装目录。

v1.4.0 的 **功能开关** 让 24 SM（TPC 动态）、NVDEC/NVENC 和 DP/DVI 显示输出可以像 Gen3/ReBAR 一样分别取消。三个位写入 `\EFI\30HX\FEATURES.CFG`，同时与旧 EFI 的 TPC/media marker 同步；显示输出关闭时显示 EFI 跳过显示阶段，安装器不写入 VBIOS 覆盖和显示专用 RM 配置，但保留 CPU-RM/GSP-off 与 Gen3 设置。关闭显示输出后 30HX 不点亮显示器，必须使用核显或第二显卡。

**v1.1.0 起不再检查、也不使用固定的 VBIOS 版本/覆盖文件**：安装时通过 `NvAPI_GPU_GetVbiosImage` 从当前显卡提取正在运行的 VBIOS 镜像，用该镜像重建显示 VBIOS 覆盖，并从同一镜像提取 FWSEC 写入显示 EFI。原厂运行镜像链可能比完整 Option ROM 少末尾 0xFF 填充（本机实测 326,656 B）；v1.1.1 会自动补齐到 327,168 B。整个过程不刷写 SPI/VBIOS、不写 OTP。

仓库：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>  
发布页：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases>

> 社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联。解锁方式是不刷写 SPI/VBIOS、不写 OTP 的易失式 fuse-shadow 解锁，但仍有硬件/驱动/保修及使用条款风险，请阅读文末免责声明。

![界面预览（v1.4.0 全开状态；重启后 EFI 日志显示 sms=24、display=ready）](docs/images/screenshot.png)

![三个功能可独立取消的勾选示例（上方运行状态仍为当前已部署的全开状态，勾选变化在重新部署后生效）](docs/images/options.png)

![40HX / P104 解锁软件冲突检测（本机实际扫描结果：仅发现 P104Unlock 的 PSeriesUnlockNative 状态备份）](docs/images/conflict.png)

## 当前版本

- 版本：**v1.4.0**
- 单文件：`CMP30HX-Unlocker-AllInOne.exe`
- 图形界面：中文 WinForms（Windows 自带 .NET Framework 4.x / PowerShell）
- v1.4.0 变更：
  - 24 SM 开核（TPC 动态）、NVDEC/NVENC、DP/DVI 显示输出改为可独立取消（默认仍全部开启）；
  - 显示 EFI 增加运行时功能开关（`\EFI\30HX\FEATURES.CFG`）；旧 EFI 的 TPC/media marker 与开关同步；
  - 显示输出关闭时跳过显示 EFI 的 TU116 显示阶段，不写入 VBIOS 覆盖与显示专用 RM profile；保留 CPU-RM/GSP-off 和 Gen3 设置；
  - GUI 五项功能均可取消；启动时从 `config.ini` 读取已部署的勾选状态；关闭显示输出时会提示必须使用核显或第二显卡；
  - 显示 EFI 改为从源码重建的带开关版本，FWSEC 基准段改为按内容定位，不再依赖固定文件偏移；
  - U 盘救援盘同样采用主界面当前勾选并写入 `\EFI\30HX\FEATURES.CFG`；
  - 在本机完成“关闭 24 SM/视频（显示开启）”、“关闭显示（24 SM/视频开启）”和最终全开状态的实机重启验证；最终安装后的 EFI/配置为全开，详细结果见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。
- v1.3.0 变更：
  - 新增“冲突检测”按钮：检测本机 40HX / P104Unlock / P104Gen2x4 / P2UNLOCK 及同类 40HX/P104 解锁软件的 UEFI 启动项、ESP 文件、计划任务、服务/驱动、启动注册表值、ProgramData、程序目录、运行中进程和对应显卡；
  - 显示直接冲突 / 潜在冲突 / 无直接冲突；默认只勾选直接冲突组件；
  - 可“清除选中”组件（整项备份到 `conflict-backup` 后清除）和“还原上次清理”；支持文件/目录、计划任务、服务注册表、启动注册表值、UEFI 启动项与 BootOrder/BootNext、40HX 的 `bootx64.efi.40hx.bak` 回退校验；
  - “卸载 / 清理”重写：删除安装目录全部内容、本项目与旧显示安装器任务、所有 CMP30HX 固件启动项、ESP 项目文件与日志、GPU 显示/RM profile、旧版 `C:\ProgramData\cmp-display`、备份/日志，并自删除安装目录；
  - 卸载后不保留备份、日志或冲突还原数据；桌面、下载目录和外置救援盘副本需手动删除。
  - 本机实际扫描发现残留：`C:\ProgramData\PSeriesUnlockNative` 下 5 个 `.state` 寄存器原值备份（无对应 P104 程序、任务或服务，因此归类为“无直接冲突”的 P104Unlock 文件残留）；未发现 40HX 残留。详见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。
- v1.2.0 变更：
  - 新增“U盘救援”按钮，用于制作 U 盘启动/救援盘；
  - 将旧版解锁 EFI、载荷、markers、`tx.ini`、`chain-target.txt`、按当前 VBIOS 重建的显示 EFI 写入 FAT32 U 盘；
  - 用 Windows `bcdboot /s` 在 U 盘上生成 Windows Boot Manager/BCD，指向本机已安装的 Windows；
  - 不新增或删除固件启动项，不改写内部 ESP，不刷写 VBIOS/OTP；
  - 在临时 VHD 上完成格式化、`bcdboot`、文件/BCD 校验；**实体 U 盘的 UEFI 启动仍待实测**。
- v1.1.1 变更：
  - 修复 v1.1.0 在原厂 VBIOS 运行镜像链为 326,656 B 时中止的问题；
  - 接受 0x4E000–0x4FE00 B 的 30HX Option ROM 运行镜像链，末尾缺失的 0xFF 填充自动补齐到 327,168 B；
  - 在本机真实原厂 VBIOS 提取路径上验证并重新安装。
- v1.1.0 变更：
  - **移除了 VBIOS 版本检查与固定显示覆盖文件**；
  - 安装时通过 NVAPI 从当前显卡提取 VBIOS 镜像，动态生成显示覆盖；
  - 从同一 VBIOS 提取 FWSEC，按需替换显示 EFI 内的 FWSEC；
  - 不再要求用户提供 VBIOS 文件（但驱动必须提供 `NvAPI_GPU_GetVbiosImage`）；
  - 仍不检查驱动版本。
- v1.0.1 变更：解除驱动版本限制。
- 已在本机完成 v1.0.0/v1.0.1 引导链的实际重启验证；v1.1.1 在本机真实原厂 VBIOS 路径上完成自检、安装，并于 2026-12-30 23:19 重启后验证显示/Gen3/BAR1；v1.2.0 的 U 盘启动链在临时 VHD 上验证了格式化、`bcdboot` 与文件/BCD 完整性，尚未进行实体 U 盘启动测试；v1.3.0 在 2026-12-31 完成冲突检测/清理/还原的合成回归测试，以及两次完整卸载→重装回归。v1.4.0 在 2026-12-31 完成关闭 24 SM/视频、关闭显示和最终全开状态的实机重启验证；随后安装副本更新为最终 v1.4.0 UI 构建（相对最终引导验证仅界面提示文字变化），最终 EFI/配置保持全开。

## 功能

| 功能 | 默认 | 说明 |
|---|---|---|
| PCIe Gen3 x16 | 开（可取消） | 旧版解锁 EFI + Windows 启动任务 `CMP30HX-Gen3Speed` |
| 8 GiB ReBAR | 开（可取消） | 旧版解锁 EFI 放置 8 GiB BAR1 |
| 24 SM 开核（TPC 动态） | 可取消（默认开） | 旧 EFI 的 TPC marker + 显示 EFI fuse 阶段；显示 EFI 读取 `\EFI\30HX\FEATURES.CFG` 的 `TPC` 开关。关闭后恢复原厂 SM 数（本机 22 SM） |
| NVDEC / NVENC | 可取消（默认开） | 旧 EFI 的 media marker + 显示 EFI 视频 fuse 阶段；显示 EFI 读取 `MEDIA` 开关。关闭后 NVDEC/NVENC fuse 保持原厂屏蔽值 |
| DP / DVI 显示输出 | 可取消（默认开） | 显示 EFI 显示阶段 + 运行时 VBIOS 覆盖 + 显示专用 RM profile；关闭后跳过显示阶段、移除显示 VBIOS/专用 profile，但保留 CPU-RM/GSP-off 与 Gen3 设置；需核显或第二显卡 |
| U 盘启动/救援盘 | 可选（GUI 按钮） | 格式化可移动 U 盘为 FAT32，按主界面当前勾选写入解锁链、显示 EFI、功能开关和 Windows Boot Manager 副本；不新增固件启动项 |
| 40HX / P104 解锁软件冲突检测 | 可选（GUI 按钮） | 检测并分组显示 UEFI 启动项、ESP 文件、计划任务、服务、启动注册表值、ProgramData、程序目录和进程；报告与本项目的冲突等级 |
| 冲突清除 / 还原 | 可选（GUI 按钮） | 整组件备份后清除；可还原上次清理。备份位于安装目录 `conflict-backup\`，卸载时一并删除 |
| 完整卸载 / 清理 | 可选（GUI 按钮） | 删除本项目全部文件与系统改动（包括旧版显示安装器目录），退出后自删除安装目录 |

软件显示当前 GPU、驱动、VBIOS、显示状态、BAR1、PCIe 链路和 EFI 日志摘要；部署/卸载/状态核对都可在 GUI 内完成。

## 本机验证摘要

**2026-12-31 v1.4.0 可取消功能与实机重启验证**：

- 最终构建：显示 EFI 549,376 B，SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`；主程序 29,242,368 B，SHA-256 `B7CAE7B19B910D3939CDB4D504DB4C70EF7828ADC43C6AF81C53A4093C7D10D7`；安装副本哈希相同，`config.ini` 为 `version=1.4.0` 且全开。
- **显示开启、24 SM 和视频关闭**：重启后 `Display Active/Attached = Enabled/Yes`；CUDA 报告 **22 SM**；EFI 日志为 `CMPUNLOCKER-FEATURES: tpc=false media=false display=true`、`FUSE_SHADOWS ... tpc_unlk=0 sms=22`、`FUSE_FEATURES ... ndec_opt=00000007 nvenc_opt=00000003 video_opt=0000000a`、`FUSE_DISPLAY_V2 READY devid=2189 sms=22`；旧 EFI 日志不再执行 24SM/NVDEC/NVENC；Gen3/ReBAR 仍正常工作。
- **显示关闭、24 SM 和视频开启**：重启后 `Display Active/Attached = Disabled/No`，30HX 不再输出画面，Windows 由核显显示；CUDA 仍报告 **24 SM**；EFI 日志为 `CMPUNLOCKER-FEATURES: tpc=true media=true display=false`、`FUSE_FEATURES ... ndec_opt=00000000 nvenc_opt=00000000 video_opt=00000000`，且没有 `FUSE_DISPLAY_V2 READY`；注册表只移除显示 VBIOS 与显示专用 RM 配置并保留 `EnableGpuFirmware=0`、`RmDisableGspLoad=1` 和 Gen3 设置；Gen3 任务重试后恢复 Gen3 x16，ReBAR 保持 8 GiB。
- **最终全开重启**：显示 `Enabled / Attached`（双屏），CUDA **24 SM**，EFI 日志 `tpc=true media=true display=true`、`ndec_opt=00000000`、`FUSE_DISPLAY_V2 READY devid=2189 sms=24`，PCIe Gen3 x16、BAR1 8192 MiB；`CMP30HX-ChainBootNext`/`CMP30HX-Gen3Speed` 任务 Ready。最终 EFI/配置经此重启验证；随后安装副本更新为最终 UI 构建（相对该次引导验证仅界面提示文字变化）。
- VBIOS 自检：在关闭显示的当前原厂 VBIOS 运行镜像（326,656 B，`3ac7eb34…`）补齐为 327,168 B（`107fab88…`）并重建出 `585ecb87…` 显示覆盖；FWSEC 提取和显示 EFI 补丁通过；新显示 EFI 中基准 FWSEC 的偏移为 `0x6B2F0`，由程序按前缀+SHA-256 动态定位。
- U 盘救援暂存测试：以 Gen3/ReBAR 开、24SM 关、视频开、显示关制作暂存链，生成 `\EFI\30HX\FEATURES.CFG`（内容 `TPC=0 MEDIA=1 DISPLAY=0`）和对应 `USB_RESCUE_README.txt`；未进行实体 U 盘启动。
- GUI：五项功能均为普通可取消复选框；启动时从 `config.ini` 读取已部署选项；显示关闭的确认提示和限制提示已加入。最终界面截图见 [docs/images/screenshot.png](docs/images/screenshot.png) 与 [docs/images/options.png](docs/images/options.png)。
- 未实测：实体 U 盘 UEFI 启动、实际播放器中的 NVDEC/NVENC 编解码负载（本版用 fuse 寄存器、旧 EFI marker 和日志验证媒体开关）、DVI 输出、双 30HX 和其他 VBIOS/主板组合。

**2026-12-31 v1.3.0 冲突检测与完整卸载验证（最终安装尚未重新启动）**：

- 本机实际 40HX/P104 扫描结果：仅发现 `C:\ProgramData\PSeriesUnlockNative`（5 个 `.state` 寄存器原值备份），没有 P104Unlock 程序目录/任务/服务，也没有 40HX 启动项/ESP/任务/服务；报告为“无直接冲突”。未检测到 40HX 或 P104/P102/P106 系列显卡。
- 合成检测回归：创建 40HX 启动项 + 任务 + 启动注册表值 + ProgramData + 程序目录，P104Unlock 任务/状态目录/程序目录，P104Gen2x4 与 P2UNLOCK 状态目录；检测结果正确列出 40HX（直接冲突）、P104Unlock（潜在冲突）、P104Gen2x4/P2UNLOCK（文件残留）。
- 清除/还原回归通过：文件与目录、注册表值、SYSTEM 与当前用户计划任务、Windows 服务注册、UEFI 启动项（BootOrder/BootNext 快照）、ESP 文件以及 40HX `bootx64.efi.40hx.bak` 默认回退恢复；每项均清除后成功还原并通过内容/键值校验。
- 完整卸载回归通过：删除全部本项目任务（含旧版显示任务）、CMP30HX 固件启动项、ESP 项目文件与日志、`\EFI\CMP30HX`/`\EFI\30HX` 目录（含旧 `.bak`）、GPU 显示/RM profile 与 `vbios`、旧版 `C:\ProgramData\cmp-display`，并删除安装目录自身；`conflict-backup` 同时清除。P104Unlock 的 `PSeriesUnlockNative` 状态保持未动。自删除辅助进程与卸载后的任务/UEFI 检查通过。
- 最终安装：已安装 v1.3.0（29,235,712 B，SHA-256 `487C22C365DD82BF431AF11DE07CA8A13D4B90C97E65CE4DC3BE0FCD1C4A3C6A`），计划任务 `CMP30HX-ChainBootNext`/`CMP30HX-Gen3Speed` 为 Ready；固件项为唯一 `CMP30HX Unlock`（Boot0001）+ Windows Boot Manager，`BootOrder=Boot0001,Boot0000`、`BootNext=Boot0001`；`config.ini` 版本 `1.3.0`。
- 最后重装后的 Windows 引导尚未重启复核；本次只改动了冲突检测/卸载/UI 相关代码，安装引导链与 v1.1.1 验证时保持一致。实体 40HX/P104 硬件和无真实 40HX/P104 活动软件环境下的实际操作仍需另行验证。

**2026-12-30 实际重启验证（v1.0.0 引导链；v1.0.1 未改动 UEFI/注册表/任务代码）**：

- 重启后 `boot-task.log` 写入 `ARM old Boot0001 (guard=true)`；
- 显示 `Enabled / Attached`，BAR1 **8192 MiB**，PCIe **Gen3 x16**；
- 显示 EFI 日志：`sms=24`、`display=ready`；
- 旧解锁 EFI 日志显示 24SM/TPC、NVDEC/NVENC、Gen3 已执行。

**2026-12-30 v1.1.1 真实原厂 VBIOS 路径验证**：

- 卸载旧覆盖并重启到原厂状态后，NVAPI 返回运行镜像链 326,656 B，SHA-256 `3ac7eb34…`；
- v1.1.0 曾因长度不在允许范围而中止；v1.1.1 自动补齐末尾 512 B 的 0xFF，补齐后为 327,168 B，SHA-256 `107fab88…`（与 30HX 90.16.58.00.21 原厂 Option ROM 哈希一致）；
- 按其重建显示覆盖，输出 SHA-256 `585ecb87…`；PADCTL 待改站点=25；
- 提取 FWSEC（40,432 B，SHA-256 `f63a4c7b…`），元数据与显示 EFI 匹配；
- v1.1.1 自检和静默安装均成功；`config.ini` 记录 `vbios_base_sha256=107fab88…`、`vbios_override_sha256=585ecb87…`；
- 任务与显示/RM 注册表 profile 已恢复。

**2026-12-30 23:19 v1.1.1 重启加载验证**：

- 最新一次 v1.1.1 安装时间 `install_time=2026-12-30 23:16:43`；系统于 23:19:25 重启；
- `boot-task.log` 在 23:19:54 写入 `ARM old Boot0001 (guard=true)`；
- 重启后状态：显示 `Enabled / Attached`，BAR1 **8192 MiB**，PCIe **Gen3 x16**；
- 显示 EFI：`sms=24, display=ready`；旧 EFI 功能链正常。

**2026-12-30 v1.2.0 U 盘启动/救援盘验证（尚未使用实体 U 盘）**：

- 使用当前 VBIOS（327,168 B，`585ecb87…`）成功构建暂存链，显示 EFI 为 `AE77228C…`；
- 在 512 MB 临时 VHD（MBR/FAT32）上完整走通 `Format-Volume`（卷标 `CMP30HX`）、`bcdboot /s`、复制和文件校验；
- 生成的 BCD 指向本机 `C:\Windows`（`osdevice=partition=C:`）；U 盘默认启动 EFI 被正确替换为旧版解锁 EFI；
- 制作前后 `BootOrder`/`BootNext` 不变，未新增 BootXXXX 固件启动项；
- 150% DPI 下的 GUI 按钮和 U 盘选择对话框已检查。
- **尚未进行实体 U 盘的 UEFI 启动、BitLocker 恢复和不同 Windows/固件版本测试。**

**2026-12-30 v1.1.0 动态 VBIOS 验证**：

- 通过 NVAPI 提取当时运行中的旧覆盖镜像：327,168 B，SHA-256 `585ecb87…`；重建结果哈希一致；FWSEC 提取与显示 EFI 补丁通过；
- 使用一份回退到补丁前状态（含 25 个待处理 PADCTL 站点）的 stock-like 镜像进行自检，重建结果仍为 `585ecb87…`；
- v1.1.0 静默安装成功，重建产物已备份，计划任务已注册。

详细记录见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。

## 前置条件

1. Windows 10/11 x64，UEFI 启动。
2. **Secure Boot 必须关闭**（旧版解锁 EFI 和显示 EFI 未做受信签名）。
3. 已安装可用的 CMP 30HX 驱动；**不检查/限制驱动版本**，但驱动必须提供 `NvAPI_GPU_GetVbiosImage` 接口（本机 621.72 验证）。本工具不安装或修改驱动。
4. **不要求固定的 VBIOS 版本**。安装器会读取当前运行中的 VBIOS 镜像；该镜像需符合本补丁的 30HX TU116 布局（0x4E000–0x4FE00 B 的运行镜像链，缺失的末尾 0xFF 填充会自动补齐为 327,168 B；也支持 1,047,040 B 完整 dump），FWSEC 需为 40,432 B 且元数据与显示 EFI 兼容。当前仅 ASUS CMP 30HX `90.16.58.00.21` 经过实机验证；其他 30HX VBIOS 版本属于实验性支持，布局/FWSEC 不匹配时会在写入系统前中止。
5. **建议先接 Intel 核显/第二显示输出**作为救援显示。
6. 当前仅验证了单张 ASUS CMP 30HX + 单 DP 输出 + Intel 副屏；DVI 输出和双 30HX 未在本项目完整验证。

> 如果想在 30HX 上使用官方驱动安装，可参考 [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher)。本项目不包含驱动安装包。

## VBIOS 动态提取说明

- 本项目**不刷写显卡 VBIOS/SPI**，也不写 OTP。
- 安装时调用 `NvAPI_GPU_GetVbiosImage` 读取当前显卡**正在运行的 VBIOS 镜像**。该接口返回驱动当前使用的镜像；如果卡上已加载过别的 `vbios` 注册表覆盖，读到的就是那个覆盖，而不是 SPI 里的原厂 VBIOS。
- NVAPI 返回的原厂运行镜像链可能不含 Option ROM 末尾的 0xFF 填充；v1.1.1 会在保留原数据的前提下补齐到 327,168 B（本机原厂 326,656 B 镜像补齐后正好得到已知的 `107fab88…` 原厂 Option ROM 哈希）。
- 工具用这份镜像做两件事：
  1. 按仓库内嵌的 30HX 显示补丁（GPL-2.0 来源）重建 327,168 B 的显示覆盖 ROM；
  2. 从同一镜像提取 40,432 B 的 FWSEC，并替换显示 EFI 模板中的基准 FWSEC。
- 显示覆盖写入 GPU 类键的 `vbios` 值；显示 EFI 写入 ESP。两者都是可删除的配置，不改变显卡 SPI 内容。
- 不再内嵌固定的 `display-override.rom`，也不再把 VBIOS 版本号作为门槛。仍保留必要的**结构性安全检查**：PCI ID 必须为 `10DE:2189`、Option ROM 布局/PADCTL 站点数量必须匹配、FWSEC 长度和元数据必须与显示 EFI 兼容。不匹配时在写入系统前停止。
- 从旧版本（v1.0.1 或更早）升级时，当前运行镜像通常已经是旧显示覆盖。新版本会把它当作基础镜像做幂等重建，并在日志中提示；若希望从一个干净的原厂 VBIOS 开始重建，请先移除现有 `vbios` 覆盖并重启后再运行本工具。
- 如果新 VBIOS 的 FWSEC 与显示 EFI 的固定元数据不匹配，当前版本无法仅靠字节替换继续使用；会中止并保留备份/日志。

## 快速开始

1. 从 [GitHub Releases](https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases) 下载 `CMP30HX-Unlocker-AllInOne.exe`。
2. 右键 → 以管理员身份运行。
3. 按需保留/取消勾选 PCIe Gen3、8 GiB ReBAR、24 SM、视频编解码和显示输出（五项默认全开）。关闭显示输出将无法在 30HX 上显示画面，需使用核显或第二显卡。
4. 点击“一键解锁并安装”。安装器首先提取/重建 VBIOS 相关文件，再写入系统；完成后重启。
5. 重启后可再次打开软件核对状态，或点击“打开 GPU-Z”人工检查 24 SM / 视频功能。

## U 盘启动/救援盘（v1.2.0；v1.4.0 起功能可选）

GUI 中的“U盘救援”按钮用于制作**本机专用**的 UEFI 启动/救援盘。插入可移动 U 盘后点击该按钮，确认格式化即可。

启动链：

```text
主板 UEFI 启动菜单选择 U 盘
  └─ \EFI\Boot\BOOTX64.EFI                 旧版解锁 EFI（Gen3 / ReBAR / 可选 24SM / 可选 NVDEC/NVENC）
        └─ chain-target.txt → \EFI\30HX\BOOTX64.EFI   显示 EFI（可选显示/24SM/视频阶段）
              └─ \EFI\Microsoft\Boot\bootmgfw.efi     U 盘上的 Windows Boot Manager
                    └─ 本机 C:\Windows                 BCD 指向的系统分区
```

用途：当内部 ESP 上的启动链或 Windows Boot Manager 损坏时，仍可通过 U 盘先运行解锁 EFI，再进入本机 Windows；进入 Windows 后可在工具中点击“重新部署 / 修复”恢复内部 ESP 启动链。

制作步骤：

1. 关闭 Secure Boot，保持当前 CMP 30HX 驱动可用。
2. 插入可移动 U 盘，点击“U盘救援”，选择 U 盘。
3. 确认“格式化并制作”。程序会先读取当前显卡 VBIOS、构建显示 EFI 和暂存链，再格式化 U 盘；随后调用 Windows `bcdboot /s` 写入 Windows Boot Manager/BCD，最后复制启动链。
4. 完成后，重启并在主板启动菜单选择 `UEFI: <U 盘>`。
5. 如内部 ESP 启动链仍需修复，进入 Windows 后运行 `Tools\CMP30HX-Unlocker-AllInOne.exe` 或已安装的工具重新部署。

救援盘中的 Gen3/ReBAR/24SM/NVDEC/NVENC/显示输出全部使用点击“U盘救援”时主界面的勾选状态；同时写入 `\EFI\30HX\FEATURES.CFG` 和同步的旧 EFI marker。显示输出关闭时 U 盘启动链同样跳过显示阶段，30HX 不会点亮显示器，请使用核显/第二显卡。制作前会先在临时目录完成 VBIOS/FWSEC 读取、显示 EFI 重建和链文件校验，然后才格式化 U 盘。

U 盘根目录大致内容：

```text
\EFI\Boot\BOOTX64.EFI                 旧版解锁 EFI（默认 UEFI 回退路径）
\EFI\CMP30HX\CMP30HX.EFI              旧版解锁 EFI（规范路径）
\EFI\30HX\BOOTX64.EFI                 按当前 VBIOS 重建的显示 EFI
\EFI\30HX\FEATURES.CFG                本盘的功能开关（24SM/视频/显示）
\EFI\Microsoft\Boot\...               bcdboot 生成的 Windows Boot Manager / BCD / 字体与语言文件
\booter_load_tu11x.bin ...            旧版 EFI 载荷
\tx.ini, \chain-target.txt, \tu116-*.txt
\USB_RESCUE_README.txt                操作说明
\Tools\CMP30HX-Unlocker-AllInOne.exe  工具副本（修复内部安装用）
\Tools\licenses\...                   第三方许可证/声明
```

需要注意：

- 制作会**快速格式化**所选 U 盘为 FAT32，清空其中全部数据；操作不可撤销。
- 仅列出 `DriveType.Removable` 且已分配盘符的可移动磁盘；某些 USB SSD/移动硬盘或多分区盘不会出现在列表中。
- FAT32 单文件上限为 4 GB；旧版 Windows 的 `Format-Volume` 可能还有 32 GB 卷大小限制，若格式化失败请换用 Windows 11 较新版本或较小容量 U 盘（本机 Windows 11 26300 上 512 MB 临时 VHD 测试通过）。
- 启动 U 盘链需要 Secure Boot 关闭；BitLocker 系统从 U 盘启动时可能要求恢复密钥。
- 主板 BIOS 需允许从 USB/可移动设备进行 UEFI 启动；若启动菜单看不到 U 盘，请检查 USB Boot/UEFI Only 设置和 U 盘文件系统。
- **不新增或删除任何固件启动项，不改写内部 ESP**；U 盘启动由主板启动菜单选择。
- 不修复 Windows 系统分区本身；如果 Windows 也无法启动，本 U 盘不能替代 Windows 修复介质。
- Windows 内的显示 VBIOS 注册表覆盖（若内部安装启用了显示输出）和启动任务仍在现有 Windows 安装中。通过 U 盘启动不会自动写入它们；如果内部安装损坏或显示/Gen3 未生效，进入 Windows 后重新部署。
- 本 U 盘与当前显卡 VBIOS、当前机器和当前 Windows 绑定；更换显卡、刷写 VBIOS 或重装 Windows 后需重新制作。
- 当前完成的是暂存链、临时 VHD 整盘流程和 GUI/BCD 验证；**实体 U 盘实机启动尚待测试**。

## 40HX / P104 解锁软件冲突检测（v1.3.0）

主界面点击“冲突检测”打开只读扫描窗口。扫描会检查本机是否存在 40HX 或 P104 系列解锁软件留下的启动项/任务/服务/ESP/程序文件，并在组件列表中给出与本项目的冲突等级；勾选组件后可“清除选中”，清除后可用“还原上次清理”撤销。

### 检测范围

| 组件 | 检测依据（包含但不限于） |
|---|---|
| **CMP 40HX Unlock**（Cyridd/cmpunlocker Windows 工具） | 启动项描述含 `40HX`/`CMP40`；ESP 的 `\EFI\40HX\40HXUNLK.EFI`、`REBAR.CFG`、`GEN3.CFG`、`DEVID.CFG`、`DISPLAY.CFG`、`\EFI\Boot\bootx64.efi.40hx.bak`、共享日志 `\EFI\40HX\LOGS\L*.LOG`、`\40hx_log.txt`；任务 `40HXGen2`、`40HX PCIe Gen2 Bring-up`、`40HXGen2Retry`、`40HXGspEnsure`、`40HX PCIe Gen3 Bring-up`；旧服务/驱动 `40hx_bridge`、`40hx_early`、`40hx_early-d`；`HKLM\SOFTWARE\40HXUnlock`；`C:\ProgramData\40HXUnlock`；`40HXGen2` Run 值；`40HXInstaller.exe`/`40HXUninstaller.exe`/`40HXCheck.exe` 程序目录及运行中的对应进程 |
| **P104Unlock**（P102/P104/P106） | 任务 `P104Unlock-AutoX16`；`C:\ProgramData\PSeriesUnlockNative` 状态备份；同时含 `unlock-x16.ps1`、`launch-hidden.vbs`、`engine\PSeriesUnlock.exe` 的工具目录；残留 `PSeriesNative_*` 服务/进程 |
| **P104Gen2x4 / P104-2.0x16** | 任务 `P104 PCIe Gen2x4 Bring-up` 或名称含 `P104Gen2x4`；服务 `P104Gen2x4`、`P104Gen2x4Wr`、`P104Gen2x4Ts`；`C:\ProgramData\P104Gen2x4`、`C:\Program Files\P104Gen2x4` 和含 `P104Gen2x4.exe` 的目录 |
| **P2UNLOCK** | 服务 `P2UNLOCK`；`C:\ProgramData\P2UNLOCK`、`C:\Program Files\P2UNLOCK` 及程序目录 |
| 其他 40HX/P104 变体 | 启动项/任务/服务/ESP 文件名/路径含 `P104`、`P102`、`P106`、`P2UNLOCK`、`PSeriesUnlock`、`PSeriesNative` 的其他匹配项；归入“其他 P104 解锁残留”等通用组件 |

扫描同时读取显示设备类键，报告本机是否有 `10DE:1F0B/1F06/1F07`（40HX）或 `1B87/1BC7/1B07/1C07/1C09`（P104/P102/P106）系列显卡。没有对应显卡时，检测到的软件会被标注为“更可能是旧残留”或“仅发现文件残留”。

### 冲突判断

- **40HX**：如果存在共享的 `\EFI\40HX` 文件/共享日志或 40HX 固件启动项，则判为**直接冲突**；只有任务/服务/回退文件而没有共享 ESP 文件/启动项时判为**潜在冲突**；只有程序/数据文件残留时判为**无直接冲突**。默认只勾选直接冲突组件。
- **P104 系列**：P104 工具一般不与本项目共享 ESP 文件或固件启动项；检测到 UEFI 启动项/ESP 文件时判为直接冲突，检测到启动任务/服务/驱动时判为潜在冲突（两者都会在启动阶段修改 GPU/PCIe 状态），只有程序/状态文件时为无直接冲突。
- **其他匹配项**：显示为对应家族下的通用组件，并按相同规则判断；检测只覆盖已知/常见位置，不保证发现所有第三方变体。
- 扫描本身是**只读**操作，不会修改任务、服务、ESP 或注册表。检测前请关闭 40HX/P104 相关程序；检测到运行中的进程时会提示。

### 清除与还原

- “清除选中”按**组件**清除该组件的已知残留（不是按单行文件选择）：涉及任务、服务、启动项、ESP 文件、共享日志、注册表键/启动值、ProgramData、程序目录等；清理前会先把相关文件、目录、任务 XML、服务/注册表导出和固件变量快照保存到：

```text
C:\ProgramData\CMP30HX-Unlocker\conflict-backup\<时间戳>\
```

- 清除 40HX 时，会校验并用 `\EFI\Boot\bootx64.efi.40hx.bak` 恢复默认启动回退文件（若当前 `bootx64.efi` 已被其他程序修改则会跳过），并清理共享 `\EFI\40HX\LOGS\L*.LOG`。**不会**自动改写 40HX 显卡的显示/电源注册表 profile 或 Windows 快速启动/ASPM 设置；需要彻底恢复这些设置请使用 40HX 原工具。
- P104Unlock 的 `PSeriesUnlockNative\*.state` 是 PCIe 寄存器原值备份；清除会将其连同工具目录/任务/服务一起备份后删除，还原时可恢复。对于 `C:\ProgramData\P104Gen2x4`、`P2UNLOCK` 等状态目录同理。
- “还原上次清理”读取最近一次备份，恢复文件/目录、任务、服务/注册表键、启动注册表值和 UEFI 启动项/BootOrder/BootNext。当前用户以 `schtasks /create`（未指定用户）创建、导出 XML 中只含短用户名的任务，在还原时会尝试解析为本机 SID 后重新注册；所有更改仍可能需要重启后生效（服务/驱动不会自动启动）。
- 还原会覆盖同名文件/任务/服务/启动项；只应在同一台机器上还原。卸载本项目会一并删除 `conflict-backup`，所以如需保留可还原状态，请先还原再卸载。
- 清除/还原均需要管理员权限。程序目录和状态目录会被完整备份后删除；若正在使用对应程序，请先关闭。备份目录位于安装目录内，卸载时不会保留。

本机 2026-12-31 的实际扫描结果、合成回归测试和卸载回归证据见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。

## 工作原理

解锁链：

```text
UEFI BootNext
  └─ 旧版 CMP30HX Unlocker EFI（Gen3 / ReBAR / 可选 24SM / 可选 NVDEC/NVENC）
        └─ chain-target.txt
              └─ 显示 EFI（可选 DP/DVI 显示阶段、24SM TPC、视频 fuse）
                    └─ Windows Boot Manager
```

安装时的 VBIOS 流程：

```text
当前显卡运行中的 VBIOS
  ├─ 重建 327,168 B 显示覆盖 ROM ──> 显示输出开启时写入 GPU 注册表 vbios 值
  └─ 提取 40,432 B FWSEC ──> 替换显示 EFI 中的基准 FWSEC ──> 写入 ESP
```

Windows 侧：

- `CMP30HX-ChainBootNext`（SYSTEM，启动 8 秒后）运行本程序 `--boot-task`：
  检查最新显示 EFI 日志、`HANDOFF_READY`、`chain-target.txt`、旧/显示 EFI 文件；通过则把 `BootNext` 指回旧解锁 EFI，失败则回退 Windows Boot Manager，避免启动循环。
- `CMP30HX-Gen3Speed`（SYSTEM）运行内嵌 `Gen3Set.exe --gen 3 --wait 30`，在驱动就绪后通过 RM 设置 Gen3。
- 安装时在 GPU 类键写入显示/RM profile 和运行时生成的 VBIOS 覆盖；显示输出关闭时移除显示 VBIOS/显示专用 profile，只保留 CPU-RM/GSP-off 与 Gen3 相关设置。旧 EFI 的启动项如果存在则复用，否则从 Windows Boot Manager 的 HD 设备路径新建。
- `\EFI\30HX\FEATURES.CFG` 的 `TPC`、`MEDIA`、`DISPLAY` 三个位由显示 EFI 在每次启动时读取；文件缺失时按历史行为全部启用。显示 EFI 在 ESP 日志中记录 `CMPUNLOCKER-FEATURES` 和 `FUSE_FEATURES`。
- 不修改 BIOS，不刷写 SPI/VBIOS，不写 OTP。详细架构见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 安装内容与文件位置

程序安装到：

```text
C:\ProgramData\CMP30HX-Unlocker\
```

包括：主程序、`Gen3Set.exe`、`GPU-Z.exe`、`config.ini`、`install.log`、`boot-task.log`、许可证，以及每次安装前的备份（含本次提取/重建的 VBIOS 镜像、显示覆盖、FWSEC 和显示 EFI）。

ESP 上会写入/更新：

```text
\EFI\CMP30HX\CMP30HX.EFI
\EFI\30HX\BOOTX64.EFI
\EFI\30HX\FEATURES.CFG
\booter_load_tu11x.bin
\fwimage_tu11x.bin
\fwsignature_tu11x.bin
\gsp_boot_tu11x.bin
\gsp_boot_desc_tu11x.bin
\sec2_bl_tu11x.bin
\v67-tu11x-four-plm.bin
\tx.ini
\chain-target.txt
\tu116-gen3.txt
\tu116-media.txt
\tu116-rebar.txt
\tu116-tpc-unlock.txt
```

## 校验与排查

- 正常引导任务日志：`C:\ProgramData\CMP30HX-Unlocker\boot-task.log`，应包含 `ARM old Bootxxxx (guard=true)`。
- 显示 EFI 日志：ESP 上 `\EFI\40HX\LOGS\L*.LOG`，应包含 `HANDOFF_READY`、`CMPUNLOCKER-FEATURES: tpc=... media=... display=...` 和 `FUSE_FEATURES ...`；`sms=24` 表示 24 SM 已启用，关闭 24 SM 时为 `sms=22`；显示关闭时不应出现 `FUSE_DISPLAY_V2 READY`。
- 旧 EFI 日志：ESP 根目录 `loader.log`，应包含 `CMP30HX-GEN3: SUCCESS`、`TPC-UNLOCK`、`MEDIA-TEST` 等记录。
- `config.ini` 记录 `vbios_source=nvapi`、基础镜像和生成覆盖的 SHA-256，以及 `gen3/rebar/sm/media/display` 五项开关。
- 每次安装的备份目录中包括 `vbios-nvapi-image.bin`、`vbios-option-rom.bin`、`display-override-built.rom`、`fwsec-prod.bin`、`display-efi-original.efi`、`display-efi-patched.efi` 和 `vbios-build-info.txt`。
- 诊断命令（管理员）：

```powershell
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --diag
```

结果写入 `C:\ProgramData\CMP30HX-Unlocker\diag.txt`。

- VBIOS 重建自检（不修改系统；管理员运行）：

```powershell
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --vbios-selftest C:\Temp\cmp30hx-selftest
```

自检报告写入指定目录的 `vbios-selftest.txt`。也可以追加一个 VBIOS 文件路径作为第三个参数进行离线自检。

- U 盘救援盘制作日志：`C:\ProgramData\CMP30HX-Unlocker\install.log` 中以 `[USB]` 标记的条目。
- 制作完成后，U 盘上的 `Tools\rescue-build-info.txt` 记录本次 VBIOS、FWSEC、显示 EFI 和生成选项；`USB_RESCUE_README.txt` 为使用说明。可在管理员命令行核对 U 盘 BCD：

```powershell
bcdedit /store X:\EFI\Microsoft\Boot\BCD /enum
```

## 卸载 / 备份

软件内“卸载 / 清理”按钮在当前版本（v1.4.0）中会**清除本项目的安装目录和全部系统改动**，包括：

- `C:\ProgramData\CMP30HX-Unlocker\` 整个安装目录：主程序、`Gen3Set.exe`、`GPU-Z.exe`、`config.ini`、日志、工具、许可证、每次安装的备份，以及 `conflict-backup\`；
- 本项目计划任务 `CMP30HX-ChainBootNext`、`CMP30HX-Gen3Speed`，以及旧版集成组件任务 `CMP30HX-DisplayBootNext`、`CMP30HX-PCIe-Speed`（按“清除”处理，不恢复）；
- 所有描述含 `CMP30HX` 的固件启动项（包括旧显示启动项）及 `BootOrder` 引用；下次启动回退 Windows Boot Manager；
- ESP 的 `\EFI\CMP30HX\`、`\EFI\30HX\` 整个项目目录（含其中的旧 `.bak` 备份），以及根目录载荷、marker、`tx.ini`、`chain-target.txt`、`loader.log` 和共享显示日志 `\EFI\40HX\LOGS\L*.LOG`；
- GPU 显示/RM 注册表 profile 值与 `vbios` 覆盖；
- 旧版显示安装器目录 `C:\ProgramData\cmp-display`（安装后的 `Gen3Set.exe --status` 可能在正常使用期间重新生成该目录，卸载时在任务删除后会再次清除）；
- 程序退出后的安装目录自删除；UI 会自动关闭，不再询问是否保留日志/备份。

不自动删除的内容：

- 桌面、下载目录、构建目录中的 `CMP30HX-Unlocker-AllInOne.exe`/`CMP30HX-Unlocker.exe` 副本；
- 已制作好的外置 U 盘救援盘及其 `Tools\` 副本；
- 非本项目管理的第三方文件，例如 40HX 的 `\EFI\40HX\REBAR.CFG`、40HX 显卡注册表 profile，或 P104Unlock 的 `C:\ProgramData\PSeriesUnlockNative` 状态备份。这些可通过“冲突检测”单独处理。

> **注意**：卸载不保留安装目录、备份和日志；“卸载后不可恢复”也适用于 `conflict-backup` 中的冲突清理还原数据。卸载过程中会删除本项目所有任务和启动项，并尝试自删除；如果某个步骤失败，程序会报错而不会假装成功或继续自删除。若需要保留当前显示/Gen3 配置的证据，请先导出日志或备份。

每次安装前会在 `C:\ProgramData\CMP30HX-Unlocker\backup\<时间戳>\` 保存：

- 安装前 GPU 类注册表键导出（`gpu-class.reg`）；
- 将被覆盖的 ESP 文件（`esp\`）；
- 安装前的相关计划任务 XML（`tasks\`）；
- `BootOrder.bin` / `BootNext.bin` / `info.txt`；
- 本次动态 VBIOS 构建的输入/输出（见上节）。

冲突检测的清除备份存放在 `C:\ProgramData\CMP30HX-Unlocker\conflict-backup\<时间戳>\`，包含文件/目录、任务 XML、服务与注册表导出、启动注册表值和 UEFI 启动项快照；它不能替代安装前备份，且卸载时会被删除。

## 已知限制

- 关闭显示输出后 30HX 不提供显示器输出，必须由核显或第二张显卡显示画面；这是显示解锁功能本身的限制，不是故障。
- Secure Boot 必须关闭；本版本没有内置 Secure Boot 自签名助手。
- 不再限制 VBIOS 版本号，但显示补丁针对 30HX TU116 Option ROM 布局；目前仅 `90.16.58.00.21` 经实机验证。其他版本/板型可能因 PADCTL/表偏移/FWSEC 元数据不匹配而中止。
- 原厂 NVAPI 运行镜像链长度可能短于 327,168 B（本机为 326,656 B）；v1.1.1 会自动补齐末尾 0xFF 填充，但仍要求镜像至少覆盖补丁和校验块（≥0x4E000 B）。
- 驱动必须提供 `NvAPI_GPU_GetVbiosImage`；驱动版本限制已移除，但缺少该接口的旧驱动无法自动提取 VBIOS。
- 自动读取的是“正在运行”的 VBIOS 镜像；若卡上已有覆盖，读到的是覆盖而不是原厂 SPI 镜像。
- DVI 输出、双 30HX、其他主板/BIOS 组合未完整验证。
- `nvidia-smi` 在部分驱动/本卡上对 PCIe 当前代显示不准确；请以 RM 状态/日志和 EFI 日志为准。
- 显示 EFI 的 FWSEC 元数据/长度不兼容时无法自动重建为可用的新 FWSEC 映像。
- 显示 EFI 的功能开关依赖 `\EFI\30HX\FEATURES.CFG`；旧版 v1.3.0 及更早的显示 EFI 不识别该文件，需重新部署 v1.4.0 才能使用可选开关。
- 本版对 24SM/视频开关的验证使用实机重启、CUDA SM 数、NVIDIA fuse 寄存器读取和旧 EFI/显示 EFI 日志；未进行实体播放器中的 NVDEC/NVENC 编解码负载测试。
- U 盘救援盘目前只支持有盘符的可移动磁盘；尚未完成实体 U 盘的 UEFI 启动测试。使用前请先在同一台机器的 BIOS 启动菜单确认能选择该 U 盘。
- U 盘救援盘使用 `bcdboot /s` 写入 Windows Boot Manager/BCD，不添加固件启动项；它不会修复损坏的 Windows 系统分区，也不会自动重写内部 ESP 或注册表中的显示覆盖。
- 冲突检测只覆盖已知/常见位置和命名（见上文表格），不是完整的系统取证扫描；任意自定义目录、改名的工具、其他 P104/40HX 变体或纯注册表策略可能不会被发现。程序目录只会在常见用户/Program Files/ProgramData 路径及有限深度内按已知标记文件搜索。
- 40HX 清除不会自动清理其显卡级显示注册表 profile、Windows 快速启动/ASPM 设置或其他 OEM/第三方调整；需要彻底移除 40HX 解锁时仍应参考原工具。P104Unlock 的 `.state` 文件注明用于恢复，清除前请确认无需保留人工恢复数据。
- 冲突组件清除为整组件操作，不提供逐文件选择；清除程序目录/状态目录会先备份但会删除原目录，运行中的程序需要先关闭。还原服务只恢复注册表登记，不会自动启动服务；还原可能覆盖清理后新建的同名项，仅当前机器有效。
- 卸载不会自动删除桌面、下载/构建目录或外置 U 盘的副本；也不会恢复本项目安装前被覆盖的第三方旧配置（例如旧版显示安装器自己的状态）。旧版 `CMP30HX` 任务按清除处理。需要保留 40HX/P104/旧版显示工具自身数据时，请在卸载前备份。
- 卸载自删除依赖一个离线的 PowerShell 辅助进程在程序退出后删除安装目录；如果辅助进程无法启动，程序会报错并避免继续自删除；如果进程已启动但随后因安全软件/组策略无法完成删除，安装目录可能残留。

## 从源码构建

仓库自带构建所需资源。要求 Windows 10/11 x64、.NET Framework 4.x（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）和 Windows PowerShell。

```powershell
git clone https://github.com/ioifly/CMP30HX-AllInOne-Unlocker.git
cd CMP30HX-AllInOne-Unlocker
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

构建输出为 x64 单文件：`dist\CMP30HX-Unlocker-AllInOne.exe`。构建脚本会把 `assets\` 打包成 `CMP30HX.assets.zip` 并嵌入 exe；固定的 `display-override.rom` 已移除，显示覆盖在安装时由当前显卡的 VBIOS 生成。v1.4.0 的带功能开关显示 EFI 由 `third_party/cmp30hx-display-unlock/efi/` 中的两个源码补丁重建；重建步骤、Rust 版本和功能开关协议见 [docs/BUILDING.md](docs/BUILDING.md) 与 [显示 EFI 构建说明](https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/third_party/cmp30hx-display-unlock/efi/README.md)。

详细构建说明见 [docs/BUILDING.md](docs/BUILDING.md)。

## 仓库结构

```text
src/                         C# WinForms 源码（含 NvApi.cs / VbiosTools.cs / UsbRescue.cs / UsbRescueDialog.cs / ConflictScanner.cs / ConflictCleaner.cs / ConflictDialog.cs）
assets/old/                  旧版 CMP30HX Unlocker 的 EFI/固件载荷
assets/display/              带运行时功能开关的显示 EFI（内嵌基准 FWSEC，运行时按当前 VBIOS 替换）
assets/tools/                Gen3Set.exe、GPU-Z.exe
assets/licenses/             第三方许可证与声明
docs/                        架构、验证、构建与截图
third_party/                 可再分发组件的上游源码副本
build.ps1 / app.manifest     构建脚本与管理员清单
```

## 引用项目与致谢

本项目是社区工作的集成，**下列项目及其作者是解锁链/显示/驱动研究的主要贡献者**：

| 项目 | 在本项目中的用途 | 许可证/说明 |
|---|---|---|
| [rommel193911-sudo/cmp30hx-unlocker](https://github.com/rommel193911-sudo/cmp30hx-unlocker)（CMP 30HX Unlocker v1.1） | 旧版解锁 EFI 及 TU116 载荷、单文件 GUI 参考、原始 `GPU-Z.exe` 打包来源 | 上游仓库**未提供 LICENSE 文件**；版权归原作者，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) |
| [wen111222333/cmp30hx-display-unlock](https://github.com/wen111222333/cmp30hx-display-unlock) | 显示解锁 EFI、显示 fuse 影子阶段、显示 VBIOS 补丁算法/校准常量来源、`Gen3Set.exe` 来源 | GPL-2.0；上游源码副本、显示补丁及 v1.4.0 功能开关补丁见 `third_party/cmp30hx-display-unlock/` |
| [physicsdolphin/nv-uefi-unlocker](https://github.com/physicsdolphin/nv-uefi-unlocker) | UEFI 事务引擎与 TU116 booter/payload 资产链（旧 EFI 与显示 EFI 构建依赖） | GPL-2.0 |
| [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) | 显示 EFI 的 Rust 基线（提交 `dcdf63d9...`）；RM escape 协议参考 | MIT；上游源码副本见 `third_party/cmpunlocker-upstream-dcdf63d/` |
| [cat3399/cmp40hx-display-unlock](https://github.com/cat3399/cmp40hx-display-unlock) | 显示解锁 fuse-shadow 设计、显示/RM 注册表键、显示表研究 | MIT（按显示仓库的第三方声明） |
| [chenxluo/tu102-22g-uefi-unlock](https://github.com/chenxluo/tu102-22g-uefi-unlock) | FWSEC 提取脚本思路 | MIT |
| [pw066750-dotcom/cmp30hx-tu116-unlock](https://github.com/pw066750-dotcom/cmp30hx-tu116-unlock) | 早期 TU116 易失性解锁/资产提取研究 | 早期社区研究 |
| [NVIDIA NVAPI](https://docs.nvidia.com/nvapi/) | 驱动内置接口 `NvAPI_GPU_GetVbiosImage`，用于读取当前运行中的 VBIOS 镜像 | NVIDIA 专有接口/文档；不随本项目再分发 |
| [Panchovix/nvidia-windows-vbios-vix-loader](https://github.com/Panchovix/nvidia-windows-vbios-vix-loader) | 参考 `NvAPI_GPU_GetVbiosImage` 的请求结构、函数 ID 和“运行中镜像/覆盖”语义 | GPL-3.0-or-later；**未复制其代码** |
| [BreakZD/nvidia-vbios-studio](https://github.com/BreakZD/nvidia-vbios-studio) | 参考 NvAPI VBIOS 镜像提取的探测顺序/缓冲区大小 | GPL-3.0-or-later；**未复制其代码** |
| [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher) | 官方 NVIDIA 驱动补丁方向的参考；本项目**不包含** NVIDIA 驱动 | 上游无 LICENSE 文件；仅作为外部参考 |
| [RainCandyTech 驱动](https://github.com/orgs/RainCandyTech/discussions/2) | 本机验证环境中的驱动来源（621.72 / 32.0.16.2172）；本项目**不包含**驱动 | 上游未声明许可证 |
| [TechPowerUp GPU-Z](https://www.techpowerup.com/gpuz/) | 内嵌诊断工具（未修改） | GPU-Z 对个人/商业使用免费；非商业项目再分发。实际许可以 TechPowerUp 官方为准 |
| Microsoft .NET Framework / Windows PowerShell / `bcdboot.exe` / `Format-Volume` | 编译、运行时环境及 U 盘 Windows Boot Manager/FAT32 写入工具（不随仓库再分发） | 系统组件 |

以下项目仅用于 v1.3.0 的 40HX/P104 残留识别（依据其公开的任务名、安装路径、ESP/文件名与布局做互操作性检测）；本项目**没有复制其代码或再分发其二进制**，检测结果也不代表这些项目的完整安装状态：

- **40HX**：[Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) 的 Windows 40HX 工具（任务、`\EFI\40HX` 文件、回退文件和注册表布局）。
- **P104Unlock**：[luandapipi91/P104Unlock](https://github.com/luandapipi91/P104Unlock)（`P104Unlock-AutoX16` 任务、`PSeriesUnlockNative` 状态和脚本/引擎标记）。截至本版本，GitHub 未显示该仓库的 LICENSE 文件。
- **P104Gen2x4**：[skbskhud/p104-unlock-v3](https://github.com/skbskhud/p104-unlock-v3) 与 [kagenouReal/p104-unlock-v3](https://github.com/kagenouReal/p104-unlock-v3)（任务、服务和 ProgramData/Program Files 布局）。截至本版本，GitHub 未显示这两个仓库的 LICENSE 文件。
- **P2UNLOCK**：[kagenouReal/P2UNLOCK](https://github.com/kagenouReal/P2UNLOCK)（MIT；服务/ProgramData 与状态布局）。

详细条款、文件来源和移除请求方式见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 许可证与第三方资产

- 本项目原创的 C# 源码、文档和构建脚本：**GPL-2.0**，见 [LICENSE](LICENSE)。
- Copyright (C) 2026 CMP30HX-AllInOne contributors.
- **第三方资产不是本项目原创代码，也未被本项目的 GPL 许可证覆盖**；包括旧版 CMP30HXUnlocker 的 EFI/固件、显示 EFI 模板（含基准 NVIDIA FWSEC）、GPU-Z 等。它们分别受其作者/上游项目条款约束；相关项目在上表中注明。运行时生成的显示覆盖不随仓库分发；FWSEC 来自用户自己的显卡。
- 旧版 `cmp30hx-unlocker` 仓库没有 LICENSE 文件。本项目保留这些历史二进制仅用于兼容性集成；如原作者或权利人要求，请在仓库 Issue 中提出，我们会移除/替换。
- NVIDIA GSP/FWSEC/Booter 等第三方固件权利归 NVIDIA 所有；使用本工具不表示获得 NVIDIA 授权。

## 免责声明

本项目仅供学习、研究和个人硬件实验使用，**不是 NVIDIA、ASUS 或 TechPowerUp 的官方产品**。修改 UEFI 启动项、ESP 文件、GPU 注册表、使用未签名 EFI 和第三方固件可能：

- 导致系统无法启动、显示异常或需要救援；
- 违反硬件/驱动/软件的使用条款、保修条款或当地法律；
- 影响 Secure Boot、反作弊、BitLocker 等安全/兼容功能。

作者不对任何直接或间接损失负责。请在能恢复的机器上操作并提前备份。

## English summary

An experimental, single-file Windows GUI that integrates volatile (no SPI flash, no OTP write) UEFI/fuse-shadow unlocks for the ASUS/NVIDIA CMP 30HX (`10DE:2189`): PCIe Gen3, 8 GiB ReBAR, 24 SM, NVDEC/NVENC and DP/DVI display output. Starting with v1.1.0, the installer no longer requires VBIOS `90.16.58.00.21`: it reads the **currently running VBIOS image** through `NvAPI_GPU_GetVbiosImage`, rebuilds the display override from that image, extracts FWSEC from the same image and patches the display EFI's FWSEC before writing anything. v1.1.1 handles stock NVAPI image chains shorter than the full Option ROM by padding the missing trailing 0xFF bytes (real stock 326,656 B → 327,168 B). No VBIOS/SPI flashing is performed. The legacy boot chain remains: legacy CMP30HX Unlocker EFI → display unlock EFI → Windows, with a SYSTEM BootNext guard task and a Gen3 startup task. v1.2.0 adds a **USB boot/rescue disk** builder: the GUI formats a selected removable USB drive as FAT32 and writes the legacy/display EFI chain plus a Windows Boot Manager/BCD generated with `bcdboot /s`; it adds no firmware boot entries and does not modify the internal ESP. USB creation has been validated on a temporary VHD but not yet on a physical USB drive. v1.3.0 adds **40HX/P104 unlock-software residue/conflict detection** (UEFI entries, ESP files, tasks, services/drivers, Run keys, ProgramData, program directories and running processes), component-level cleanup with backup/restore, and a rewritten **full uninstallation** that removes the installation directory, project/legacy tasks, all `CMP30HX` firmware entries, ESP files/logs, GPU profile/`vbios`, and the old `C:\ProgramData\cmp-display` directory, then self-deletes. Detection/cleanup and uninstall were tested with synthetic fixtures and two full uninstall/reinstall cycles; the final installed v1.3.0 was not reboot-verified. Requires Secure Boot off, a driver exposing NvAPI's VBIOS image API, and a 30HX Option ROM layout/FWSEC compatible with the patch. Only VBIOS `90.16.58.00.21` has been hardware-validated; other 30HX VBIOS versions are experimental. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for third-party assets and licenses. No warranty is provided.

v1.4.0 makes **24 SM (dynamic TPC), NVDEC/NVENC and DP/DVI display output independently optional** in the GUI alongside Gen3/ReBAR. The rebuilt display EFI reads `\EFI\30HX\FEATURES.CFG` (`TPC`, `MEDIA`, `DISPLAY`) at every boot; a missing file keeps the old all-enabled behavior. Display-off skips the TU116 display stage and omits the display VBIOS override/display-only RM entries while retaining CPU-RM/GSP-off and Gen3 settings, so a secondary/iGPU display is required. Real-hardware reboots verified display-on with 24 SM/video off (22 SMs), display-off with 24 SM/video on (24 SMs), and the final all-on configuration. No physical USB boot or actual media-playback load test was performed.

## Changelog

- **v1.4.0** — made 24 SM (TPC), NVDEC/NVENC and DP/DVI display output independently optional. Rebuilt the display EFI with runtime feature switches read from `\EFI\30HX\FEATURES.CFG`, synchronized with the legacy TPC/media markers; display-off skips the display stage and omits the display VBIOS/display-only RM profile while retaining CPU-RM/GSP-off and Gen3 settings. UI checkboxes now load the deployed selection; USB rescue stages include the feature file. Verified on the real 30HX with reboot tests for SM/video-off, display-off and all-on modes; final EFI/configuration is all-on. No physical USB boot or media-playback test.
- **v1.3.0** — added 40HX/P104 unlock-software residue/conflict detection and component-level backup/clear/restore; rewrote uninstall to remove all project files, tasks, CMP30HX firmware entries, ESP files/logs, GPU profile/`vbios`, and the legacy `cmp-display` directory, then self-delete the installation directory. Validated with synthetic detection fixtures, cleanup/restore tests for files/directories/registry values/tasks/services/UEFI entries/ESP/40HX boot fallback, and full uninstall/reinstall cycles, then reinstalled v1.3.0. No physical 40HX/P104 hardware was available; final install was not reboot-verified.
- **v1.2.0** — added the USB boot/rescue builder: formats a selected removable USB drive, builds the current VBIOS display EFI and legacy EFI chain, writes Windows Boot Manager/BCD with `bcdboot /s`, and includes a tool copy for repairs. No firmware boot entries are added; tested on a temporary VHD, not yet on physical USB hardware. Post-install reboot of v1.1.1 was verified.
- **v1.1.1** — fixed v1.1.0 failure on stock NVAPI VBIOS image chains shorter than 327,168 B: pads missing trailing 0xFF bytes (real stock 326,656 B → 327,168 B); verified on actual stock VBIOS selftest, install and post-install reboot.
- **v1.1.0** — removed the fixed VBIOS version check and bundled `display-override.rom`; reads the running VBIOS via `NvAPI_GPU_GetVbiosImage`, rebuilds the display override and patches the display EFI's FWSEC at install time; dynamic selftest CLI.
- **v1.0.1** — removed driver-version checks/warnings and related documentation requirements; re-tested install and SYSTEM boot tasks.
- **v1.0.0** — initial all-in-one build with the legacy unlocker EFI, display unlock EFI, Gen3 task, ReBAR/24SM/video, one-click GUI, backup/rollback and verification.
