# Third-Party Notices / 第三方来源与许可

本项目是社区工作的集成。它不是 NVIDIA、ASUS 或 TechPowerUp 的官方产品。  
本文档说明仓库内第三方组件、来源、用途和许可状态；本项目原创代码的许可证见 [LICENSE](LICENSE)。

> **重要**：下文列出的第三方二进制资产不受本项目 GPL-2.0 许可证覆盖。它们的版权及使用条款仍属于各自作者/权利人。发布/使用前请阅读对应上游条款。

## 1. 旧版 CMP30HX Unlocker v1.1（legacy）

- 仓库：<https://github.com/rommel193911-sudo/cmp30hx-unlocker>
- 版本：CMP 30HX Unlocker v1.1（TU116-100 / `10de:2189`）
- 本仓库中的文件：
  - `assets/old/CMP30HX.EFI`：旧版解锁 EFI（原发布包中的 `payload\BOOTX64.EFI`）
  - `assets/old/booter_load_tu11x.bin`
  - `assets/old/fwimage_tu11x.bin`
  - `assets/old/fwsignature_tu11x.bin`
  - `assets/old/gsp_boot_desc_tu11x.bin`
  - `assets/old/gsp_boot_tu11x.bin`
  - `assets/old/sec2_bl_tu11x.bin`
  - `assets/old/v67-tu11x-four-plm.bin`
  - `assets/app.ico`：从旧版 exe 提取的图标
- 用途：旧版解锁 EFI 链（Gen3、ReBAR、24 SM、NVDEC/NVENC）及单文件 GUI 参考。
- 许可证状态：**上游 GitHub 仓库未提供 LICENSE 文件**。本项目无法确认其再分发授权；这些二进制按历史兼容性保留并注明出处。若你是原作者/权利人并希望移除，请在本仓库开 Issue。
- 旧版应用还曾捆绑 TechPowerUp GPU-Z；本项目同样保留了该工具（见第 9 节）。旧版应用的背景音乐未使用。

## 2. wen111222333/cmp30hx-display-unlock

- 仓库：<https://github.com/wen111222333/cmp30hx-display-unlock>
- 许可：**GPL-2.0**（上游 `LICENSE`；本仓库 `third_party/cmp30hx-display-unlock/` 中保留源码副本）
- 本项目使用的成果：
  - `assets/display/BOOTX64.EFI`：由该仓库的显示解锁补丁在本地构建的显示 EFI，并附加本项目 v1.4.0 的运行时功能开关补丁（`cmpunlocker-30hx-features.patch`）；
  - 显示 VBIOS 覆盖的构建算法与校准常量：安装时由本项目的 C# 移植实现（`src/VbiosTools.cs`）从当前显卡的 VBIOS 动态生成，不再随仓库内嵌固定覆盖 ROM；
  - `assets/tools/Gen3Set.exe`：该仓库 `tools/gen3set` 构建的 Gen3 设置工具；
  - 显示 fuse-shadow、显示/RM 注册表 profile、NOFLR 链路和安装/验证逻辑研究。
- 上游源码副本位于 `third_party/cmp30hx-display-unlock/`（不含 NVIDIA 固件输入；构建方法见其 `efi/README.md`），包含原始显示补丁和 v1.4.0 功能开关补丁。
- 说明：本项目内嵌的显示 EFI 模板是本机重建版（`549,376 B`，SHA-256 `9C40756D…`）；上游测试二进制与本地重建的 PE 头时间戳可能不同。模板中的基准 FWSEC 会在安装时按前缀+SHA-256 动态定位并由当前显卡 VBIOS 中提取的 FWSEC 替换。

## 3. physicsdolphin/nv-uefi-unlocker

- 仓库：<https://github.com/physicsdolphin/nv-uefi-unlocker>
- 许可：**GPL-2.0**
- 采用为 UEFI 事务引擎、TU116 booter/payload 资产链和显示阶段参考；旧版解锁 EFI 与显示 EFI 的构建依赖它。
- 上游源码/发行版：<https://github.com/physicsdolphin/nv-uefi-unlocker/releases>。

## 4. Cyridd/cmpunlocker

- 仓库：<https://github.com/Cyridd/cmpunlocker>
- 许可：**MIT**（原始版权声明见 `assets/licenses/cmpunlocker-MIT.txt`）
- 用途：显示 EFI 的 Rust 基线（上游提交 `dcdf63d9bce3000fe796f1b6d14155a44da5049d`）、`\\.\NvAdminDevice` / RM escape 协议参考。
- 源码副本：`third_party/cmpunlocker-upstream-dcdf63d/`（仅源文件，已去掉固件二进制）。

## 5. cat3399/cmp40hx-display-unlock

- 仓库：<https://github.com/cat3399/cmp40hx-display-unlock>
- 用途：显示解锁 fuse-shadow 设计、显示/RM profile 键研究、显示表与 40HX 显示研究。
- 上游许可声明：显示仓库第三方声明中标为 MIT；许可证副本见 `assets/licenses/cat3399-MIT.txt`。

## 6. chenxluo/tu102-22g-uefi-unlock

- 仓库：<https://github.com/chenxluo/tu102-22g-uefi-unlock>
- 许可：**MIT**（许可证副本见 `assets/licenses/chenxluo-MIT.txt`）
- 用途：显示仓库的 FWSEC 提取脚本来源。

## 7. pw066750-dotcom/cmp30hx-tu116-unlock

- 仓库：<https://github.com/pw066750-dotcom/cmp30hx-tu116-unlock>
- 用途：早期 ASUS CMP 30HX TU116 易失性解锁/资产提取研究，是显示解锁项目的前作。未直接打包其二进制。

## 8. 驱动相关项目（不随本仓库分发）

- [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher)：官方 NVIDIA 驱动修改参考；本项目**不包含** NVIDIA 驱动包或补丁文件。上游仓库未检测到 LICENSE 文件。
- [RainCandyTech 驱动](https://github.com/orgs/RainCandyTech/discussions/2)：本机验证时使用的 CMP 30HX 修改版驱动来源；本项目**不包含**驱动。
- 软件 v1.0.1 已移除驱动版本检查/警告；实际驱动兼容性由驱动本身决定。

## 9. TechPowerUp GPU-Z

- 官方页面：<https://www.techpowerup.com/gpuz/>
- 本仓库文件：`assets/tools/GPU-Z.exe`（来自旧版 CMP30HXUnlocker v1.1 发布包，未修改）。
- v1.6.0 起，程序可在用户点击“运行内置 GPU-Z 提取...”时把该内嵌文件（GPU-Z 2.69.0，11,640,832 B）释放到 `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe` 并启动，供用户手动保存 VBIOS；本项目未修改其二进制、未自动化其界面，也不会自动刷写显卡。临时副本在用户机器上生成，可能包含 GPU-Z 自己的设置文件；其使用仍受 TechPowerUp 官方条款约束。
- 许可说明：GPU-Z 对个人和商业使用免费，但不得作为**商业产品**的一部分再分发。本项目是非商业开放源码项目；实际许可以 TechPowerUp 官方页面为准。GPU-Z 的商标/版权归 TechPowerUp 所有。

## 10. NVIDIA 固件与 VBIOS 数据

解锁必须在启动阶段使用 TU116 GSP/FWSEC/Booter、VBIOS Option ROM 等固件切片；它们来自 GPU 厂商驱动/VBIOS，版权归 NVIDIA 及其许可方。本项目不声称拥有这些固件；使用本项目不构成 NVIDIA 授权。v1.1.0 起，显示覆盖 ROM 与修补显示 EFI 所用的 FWSEC 在安装时从当前显卡读取/提取；仓库仍包含显示 EFI 模板及其基准 NVIDIA FWSEC。请只在你自己拥有/获授权的硬件上使用，并自行评估 EULA/当地法律。

## 12. NVAPI VBIOS 读取参考

本项目在安装时调用 NVIDIA 驱动提供的 `NvAPI_GPU_GetVbiosImage`，从当前显卡读取运行中的 VBIOS 镜像。`src/NvApi.cs` 是对该接口的独立 P/Invoke 实现；没有复制下方参考项目的源代码。参考来源：

- NVIDIA NVAPI（驱动内置接口；NVIDIA 版权/许可）。接口 ID、结构体布局和运行中镜像语义参考了 NVAPI 及以下公开实现：
- [Panchovix/nvidia-windows-vbios-vix-loader](https://github.com/Panchovix/nvidia-windows-vbios-vix-loader)（**GPL-3.0-or-later**）：参考 `NvAPI_GPU_GetVbiosImage` 的请求结构、函数 ID 和“读取运行中镜像/验证覆盖”的语义。未复制代码。
- [BreakZD/nvidia-vbios-studio](https://github.com/BreakZD/nvidia-vbios-studio)（**GPL-3.0-or-later**）：参考 NvAPI VBIOS 读取的版本/缓冲区回退顺序。未复制代码。

这些 GPL-3.0 项目与本项目 GPL-2.0 原创代码不链接、不混合同一文件；本项目只按公开接口调用 NVIDIA 驱动。若未来需要复制这些项目的代码，必须先单独处理许可证兼容性。

## 13. 40HX / P104 解锁工具检测兼容性参考（不随仓库分发）

v1.3.0 的冲突检测为了识别本机残留，参考了下列公开项目的任务名、安装路径、文件名和部分注册表/ESP 布局。本项目**没有复制这些项目的代码，也没有在仓库或发布包中再分发它们的二进制**；检测只做互操作性识别，并不代表这些项目的完整安装状态。相关名称和布局可能随上游版本变化。

- [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) — Windows 40HX 工具（`40HXInstaller.exe`、`40HX PCIe Gen2 Bring-up`/Gen3 任务、`\EFI\40HX` 文件、`\EFI\Boot\bootx64.efi.40hx.bak` 等）。该项目为 MIT，源码副本见第 4 节；其前身/历史上 PZH1gdmu 命名的 40HX 工具也使用同类文件名和任务特征。
- [luandapipi91/P104Unlock](https://github.com/luandapipi91/P104Unlock) — `P104Unlock-AutoX16` 任务、`C:\ProgramData\PSeriesUnlockNative` 状态备份、`unlock-x16.ps1`/`launch-hidden.vbs`/`engine\PSeriesUnlock.exe` 标记。截至本版本，GitHub 未显示 LICENSE 文件。
- [skbskhud/p104-unlock-v3](https://github.com/skbskhud/p104-unlock-v3) 与 [kagenouReal/p104-unlock-v3](https://github.com/kagenouReal/p104-unlock-v3) — `P104 PCIe Gen2x4 Bring-up` 任务、`P104Gen2x4*` 服务和 ProgramData/Program Files 布局。截至本版本，GitHub 未显示 LICENSE 文件。
- [kagenouReal/P2UNLOCK](https://github.com/kagenouReal/P2UNLOCK) — `P2UNLOCK` 服务及 ProgramData/Program Files 布局；**MIT**。

这些引用不改变上述组件的许可归属；如需复制其代码或再分发其二进制，请先分别取得/遵守上游许可并更新本项目声明。

## 14. v1.7.0 安全设计参考（不随仓库分发）

社区用户提供的 `CMP30HX-UnlockTool-v2-SafeFix.exe`（来自“大大怪”软件库，目录 ID `tool-a871e647`，目录版本 2.1.0，文件 SHA-256 `4BD0DA50E558A2B5CF58DE59E7096F9AE01425341740B07E5B1E7418C220C5A2`，内部版本字符串 `2.1.1-hellwing`）被用于对比安全流程。该工具未签名，未随包提供 LICENSE 或源代码；其内嵌资源包含 `efi_dp_gen3.efi`、`efi_flr.efi`、`efi_guard.efi`、`stock_2e.rom`。

本项目只借鉴其**产品设计思路**（环境自检、不开核稳定模式、安装事务回滚、首次启动失败自动回滚、更严格的 ROM 校验），并用本项目已有的 GPL-2.0/第三方许可资产独立实现。**没有复制**该工具的 C# 反编译代码或其 EFI/ROM/图标等二进制资产，也没有把其新单 EFI/FLR/预启动守卫架构纳入本版本。该工具及其资源仍归原作者/权利人所有；本项目的 GPL-2.0 不覆盖它们。

## 11. 运行时环境

- 编译：Microsoft .NET Framework 4.x `csc.exe`（Windows 自带）。
- 运行：Windows 10/11、.NET Framework 4.x、Windows PowerShell（用于挂载 ESP 与注册计划任务）；U 盘救援盘制作还使用 Windows 自带的 `Format-Volume` 与 `bcdboot.exe`。
- v1.4.1 的开核前检测通过已安装 NVIDIA 驱动提供的 `System32\nvcuda.dll`（CUDA Driver API 的 `cuInit`/`cuDeviceGetAttribute` 等）只读查询当前 SM 数；本项目不随附 CUDA Toolkit 或 `nvcuda.dll`，也不使用该接口修改 GPU。
- 这些系统组件不随本仓库再分发。

## 许可文件索引

- `LICENSE`：本项目原创代码/文档的 GPL-2.0。
- `assets/licenses/LICENSE-display-repo-GPL-2.0.txt`：显示解锁仓库 GPL-2.0。
- `assets/licenses/nv-uefi-unlocker-GPL-2.0.txt`：nv-uefi-unlocker GPL-2.0。
- `assets/licenses/cmpunlocker-MIT.txt`：cmpunlocker MIT。
- `assets/licenses/cat3399-MIT.txt`：cat3399 MIT 声明。
- `assets/licenses/chenxluo-MIT.txt`：chenxluo MIT。
- `assets/licenses/THIRD_PARTY_NOTICES-display-repo.md`：显示解锁仓库的第三方声明原文。

## 来源可获取性与移除请求

对于 GPL-2.0 组件，本项目在 `third_party/` 中提供可再分发的上游源码副本，并在 README 中给出上游链接。旧版 CMP30HXUnlocker 的附件和 GPU-Z 并不是本项目原创；若其权利人认为当前再分发不合适，请开 Issue 说明文件/权利依据，我们会移除或替换对应资产。
