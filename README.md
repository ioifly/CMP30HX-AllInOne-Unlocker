# CMP 30HX 全功能一键解锁 (CMP 30HX All-in-One Unlocker)

面向 **ASUS / NVIDIA CMP 30HX（TU116，`10DE:2189`，VBIOS `90.16.58.00.21`）** 的单文件图形化工具：把 PCIe Gen3、8 GiB ReBAR、24 SM 开核、NVDEC/NVENC 视频编解码和 DP/DVI 显示输出解锁整合成一次部署。

仓库：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>  
发布页：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases>

> 社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联。解锁方式是不刷写 SPI/VBIOS、不写 OTP 的易失式 fuse-shadow 解锁，但仍有硬件/驱动/保修及使用条款风险，请阅读文末免责声明。

![界面预览（示例数据，150% DPI）](docs/images/screenshot.png)

## 当前版本

- 版本：**v1.0.1**
- 单文件：`CMP30HX-Unlocker-AllInOne.exe`
- 图形界面：中文 WinForms（无外部运行库，依赖 Windows 自带的 .NET Framework 4.x / PowerShell）
- 本版变更：**解除驱动版本限制**。软件不再检查、警告或要求特定驱动版本；其他驱动版本的实际兼容性由驱动本身决定。
- 引导链的实际重启验证在 v1.0.0 部署上完成（Windows 11 Pro 10.0.26300、Secure Boot 关闭）；v1.0.1 只移除了驱动版本检查并补充许可证文件，重新安装和 SYSTEM 启动任务验证通过。

## 功能

| 功能 | 默认 | 说明 |
|---|---|---|
| PCIe Gen3 x16 | 开（可取消） | 旧版解锁 EFI + Windows 启动任务 `CMP30HX-Gen3Speed` |
| 8 GiB ReBAR | 开（可取消） | 旧版解锁 EFI 放置 8 GiB BAR1 |
| 24 SM 开核（TPC 动态） | 固定开 | 显示解锁 EFI 的 fuse 阶段会同时启用；当前版本不提供关闭 |
| NVDEC / NVENC | 固定开 | 显示解锁 EFI 同时解锁；当前版本不提供关闭 |
| DP / DVI 显示输出 | 固定开 | 内嵌显示解锁 EFI + 对应 VBIOS 覆盖 + 显示/RM 注册表 profile |

软件显示当前 GPU、驱动、VBIOS、显示状态、BAR1、PCIe 链路和 EFI 日志摘要；部署/卸载/状态核对都可在 GUI 内完成。

## 本机实测结果

2026-12-30 在本机 ASUS CMP 30HX（VBIOS `90.16.58.00.21`，Secure Boot 关闭）上完成实际重启验证（v1.0.0 引导链；v1.0.1 未改动 UEFI/注册表/任务代码）：

- `C:\ProgramData\CMP30HX-Unlocker\boot-task.log` 写入 `ARM old Boot0001 (guard=true)`；
- 重启后显示 `Enabled / Attached`，BAR1 **8192 MiB**，PCIe **Gen3 x16**；
- 显示 EFI 日志：`sms=24`、`display=ready`；
- 旧解锁 EFI 日志显示 24SM/TPC、NVDEC/NVENC、Gen3 已执行；
- 两个 SYSTEM 启动任务 `CMP30HX-ChainBootNext`、`CMP30HX-Gen3Speed` 均为 `LastResult=0`。

详细测试记录和限制见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。

## 前置条件

1. Windows 10/11 x64，UEFI 启动。
2. **Secure Boot 必须关闭**（旧版解锁 EFI 和显示 EFI 未做受信签名）。
3. 已安装可用的 CMP 30HX 驱动。软件不安装驱动，也不检查/限制驱动版本；VBIOS 读取依赖 NVIDIA 驱动和 `nvidia-smi` 正常。
4. 显卡 VBIOS 必须为 **`90.16.58.00.21`**；其他版本会被拒绝安装。
5. **建议先接 Intel 核显/第二显示输出**作为救援显示。
6. 当前仅验证了单张 ASUS CMP 30HX + 单 DP 输出 + Intel 副屏；DVI 输出和双 30HX 未在本项目完整验证。

> 如果想在 30HX 上使用官方驱动安装，可参考 [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher)。本项目不包含驱动安装包。

## 快速开始

1. 从 [GitHub Releases](https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases) 下载 `CMP30HX-Unlocker-AllInOne.exe`。
2. 右键 → 以管理员身份运行。
3. 保留/取消勾选 PCIe Gen3、8 GiB ReBAR；显示输出、24 SM、视频编解码在界面中固定勾选。
4. 点击“一键解锁并安装”，完成后重启。
5. 重启后可再次打开软件核对状态，或点击“打开 GPU-Z”人工检查 24 SM / 视频功能。

## 工作原理

解锁链：

```text
UEFI BootNext
  └─ 旧版 CMP30HX Unlocker EFI（Gen3 / ReBAR / 24SM / NVDEC/NVENC）
        └─ chain-target.txt
              └─ 显示解锁 EFI（DP/DVI + 显示 fuse 影子 + 24SM/视频）
                    └─ Windows Boot Manager
```

Windows 侧：

- `CMP30HX-ChainBootNext`（SYSTEM，启动 8 秒后）运行本程序 `--boot-task`：
  检查最新显示 EFI 日志、`HANDOFF_READY`、`chain-target.txt`、旧/显示 EFI 文件；通过则把 `BootNext` 指回旧解锁 EFI，失败则回退 Windows Boot Manager，避免启动循环。
- `CMP30HX-Gen3Speed`（SYSTEM）运行内嵌 `Gen3Set.exe --gen 3 --wait 30`，在驱动就绪后通过 RM 设置 Gen3。
- 安装时在 GPU 类键写入显示/RM profile 和 327,168 字节 VBIOS 覆盖；旧 EFI 的启动项如果存在则复用，否则从 Windows Boot Manager 的 HD 设备路径新建。
- 不修改 BIOS，不刷写 SPI/VBIOS，不写 OTP。详细架构见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

## 安装内容与文件位置

程序安装到：

```text
C:\ProgramData\CMP30HX-Unlocker\
```

包括：主程序、`Gen3Set.exe`、`GPU-Z.exe`、`config.ini`、`install.log`、`boot-task.log`、许可证，以及每次安装前的备份。

ESP 上会写入/更新：

```text
\EFI\CMP30HX\CMP30HX.EFI
\EFI\30HX\BOOTX64.EFI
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
- 显示 EFI 日志：ESP 上 `\EFI\40HX\LOGS\L*.LOG`，应包含 `HANDOFF_READY` 和 `sms=24`。
- 旧 EFI 日志：ESP 根目录 `loader.log`，应包含 `CMP30HX-GEN3: SUCCESS`、`TPC-UNLOCK`、`MEDIA-TEST` 等记录。
- 诊断命令（管理员）：

```powershell
C:\ProgramData\CMP30HX-Unlocker\CMP30HX-Unlocker.exe --diag
```

结果写入 `C:\ProgramData\CMP30HX-Unlocker\diag.txt`。

## 卸载 / 备份

软件内“卸载 / 清理”按钮会移除本工具的启动任务、旧版 CMP30HX Unlock 固件启动项、ESP 解锁文件、显示/RM 注册表 profile 和 `vbios` 覆盖，并把下次启动回退到 Windows Boot Manager；备份和日志保留。

每次安装前会在 `C:\ProgramData\CMP30HX-Unlocker\backup\<时间戳>\` 保存：

- 安装前 GPU 类注册表键导出（`gpu-class.reg`）；
- 将被覆盖的 ESP 文件（`esp\`）；
- 安装前的相关计划任务 XML（`tasks\`）；
- `BootOrder.bin` / `BootNext.bin` / `info.txt`。

**卸载按钮尚未做过破坏性回归测试**；它不会自动恢复旧版 CMP30HXUnlocker 或旧显示安装器的状态，请保留备份并在有核显救援的环境下操作。

## 已知限制

- 开核、视频编解码、DP/DVI 显示输出当前由显示解锁 EFI 固定启用；取消固定需要重新编译显示 EFI（见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)）。
- Secure Boot 必须关闭；本版本没有内置 Secure Boot 自签名助手。
- 仅支持 VBIOS `90.16.58.00.21`。
- DVI 输出、双 30HX、其他主板/BIOS 组合未完整验证。
- 驱动版本限制已移除，但作者最初的显示解锁验证环境是 RainCandy 621.72（`32.0.16.2172`）；其他驱动版本需要自行验证。
- `nvidia-smi` 在部分驱动/本卡上对 PCIe 当前代显示不准确；请以 RM 状态/日志和 EFI 日志为准。

## 从源码构建

仓库自带构建所需资源。要求 Windows 10/11 x64、.NET Framework 4.x（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）和 Windows PowerShell。

```powershell
git clone https://github.com/ioifly/CMP30HX-AllInOne-Unlocker.git
cd CMP30HX-AllInOne-Unlocker
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

输出：`dist\CMP30HX-Unlocker-AllInOne.exe`。构建脚本会把 `assets\` 打包成 `CMP30HX.assets.zip` 并嵌入 exe。

## 仓库结构

```text
src/                         C# WinForms 源码
assets/old/                  旧版 CMP30HX Unlocker 的 EFI/固件载荷
assets/display/              显示解锁 EFI、显示 VBIOS 覆盖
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
| [wen111222333/cmp30hx-display-unlock](https://github.com/wen111222333/cmp30hx-display-unlock) | 显示解锁 EFI、显示 fuse 影子阶段、显示 VBIOS 覆盖生成、`Gen3Set.exe` 来源、`CMP30HX` 显示安装器与测试（仓库 GPL-2.0） | GPL-2.0；上游源码副本见 `third_party/cmp30hx-display-unlock/` |
| [physicsdolphin/nv-uefi-unlocker](https://github.com/physicsdolphin/nv-uefi-unlocker) | UEFI 事务引擎与 TU116 booter/payload 资产链（旧 EFI 与显示 EFI 构建依赖） | GPL-2.0 |
| [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) | 显示 EFI 的 Rust 基线（提交 `dcdf63d9...`）；RM escape 协议参考 | MIT；上游源码副本见 `third_party/cmpunlocker-upstream-dcdf63d/` |
| [cat3399/cmp40hx-display-unlock](https://github.com/cat3399/cmp40hx-display-unlock) | 显示解锁 fuse-shadow 设计、显示/RM 注册表键、显示表研究 | MIT（按显示仓库的第三方声明） |
| [chenxluo/tu102-22g-uefi-unlock](https://github.com/chenxluo/tu102-22g-uefi-unlock) | FWSEC 提取脚本思路 | MIT |
| [pw066750-dotcom/cmp30hx-tu116-unlock](https://github.com/pw066750-dotcom/cmp30hx-tu116-unlock) | 早期 TU116 易失性解锁/资产提取研究 | 早期社区研究 |
| [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher) | 官方 NVIDIA 驱动补丁方向的参考；本项目**不包含** NVIDIA 驱动 | 上游无 LICENSE 文件；仅作为外部参考 |
| [RainCandyTech 驱动](https://github.com/orgs/RainCandyTech/discussions/2) | 本机验证环境中的驱动来源（621.72 / 32.0.16.2172）；本项目**不包含**驱动 | 上游未声明许可证 |
| [TechPowerUp GPU-Z](https://www.techpowerup.com/gpuz/) | 内嵌诊断工具（未修改） | GPU-Z 对个人/商业使用免费；非商业项目再分发。实际许可以 TechPowerUp 官方为准 |
| Microsoft .NET Framework / Windows PowerShell | 编译和运行时环境（不随仓库再分发） | 系统组件 |

详细条款、文件来源和移除请求方式见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 许可证与第三方资产

- 本项目原创的 C# 源码、文档和构建脚本：**GPL-2.0**，见 [LICENSE](LICENSE)。
- Copyright (C) 2026 CMP30HX-AllInOne contributors.
- **第三方资产不是本项目原创代码，也未被本项目的 GPL 许可证覆盖**；包括旧版 CMP30HXUnlocker 的 EFI/固件、显示解锁 EFI/VBIOS 覆盖、GPU-Z 等。它们分别受其作者/上游项目条款约束；相关项目在上表中注明。
- 旧版 `cmp30hx-unlocker` 仓库没有 LICENSE 文件。本项目保留这些历史二进制仅用于兼容性集成；如原作者或权利人要求，请在仓库 Issue 中提出，我们会移除/替换。
- NVIDIA GSP/FWSEC/Booter 等第三方固件权利归 NVIDIA 所有；使用本工具不表示获得 NVIDIA 授权。

## 免责声明

本项目仅供学习、研究和个人硬件实验使用，**不是 NVIDIA、ASUS 或 TechPowerUp 的官方产品**。修改 UEFI 启动项、ESP 文件、GPU 注册表、使用未签名 EFI 和第三方固件可能：

- 导致系统无法启动、显示异常或需要救援；
- 违反硬件/驱动/软件的使用条款、保修条款或当地法律；
- 影响 Secure Boot、反作弊、BitLocker 等安全/兼容功能。

作者不对任何直接或间接损失负责。请在能恢复的机器上操作并提前备份。

## English summary

An experimental, single-file Windows GUI that integrates volatile (no SPI flash, no OTP write) UEFI/fuse-shadow unlocks for the ASUS/NVIDIA CMP 30HX (`10DE:2189`, VBIOS `90.16.58.00.21`): PCIe Gen3, 8 GiB ReBAR, 24 SM, NVDEC/NVENC and DP/DVI display output. The chain is: legacy CMP30HX Unlocker EFI → display unlock EFI → Windows, with a SYSTEM BootNext guard task and a Gen3 startup task. Verified after an actual reboot on one ASUS CMP 30HX machine. Requires Secure Boot off and a working CMP 30HX driver. It does not install or redistribute a driver. Third-party assets and their licenses/credit are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). The tool is experimental, unaffiliated, and risk-bearing; no warranty is provided.

## Changelog

- **v1.0.1** — removed driver-version checks/warnings and related documentation requirements; re-tested install and SYSTEM boot tasks.
- **v1.0.0** — initial all-in-one build with the legacy unlocker EFI, display unlock EFI, Gen3 task, ReBAR/24SM/video, one-click GUI, backup/rollback and verification.
