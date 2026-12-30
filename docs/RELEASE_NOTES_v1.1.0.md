# CMP 30HX All-in-One Unlocker v1.1.0

> **已被 v1.1.1 及更新版本取代**：v1.1.0 在原厂 VBIOS 运行镜像链为 326,656 B 时因长度限制失败；v1.1.1 自动补齐末尾 512 B 的 0xFF 填充并修复。请使用 v1.1.1 或更新版本。

该版本移除了固定的 VBIOS 版本限制与内嵌显示覆盖：安装时会通过 NVIDIA NVAPI 从当前显卡提取运行中的 VBIOS，据此重建显示覆盖并更新显示 EFI 的 FWSEC。

## 主要变化

- **移除 VBIOS 版本检查**：不再要求 VBIOS `90.16.58.00.21`，也不再内嵌固定的 `assets/display/display-override.rom`。
- **运行时 VBIOS 提取**：通过 `NvAPI_GPU_GetVbiosImage` 读取当前驱动使用的 VBIOS 镜像（`src/NvApi.cs`）。
- **运行时 VBIOS 重建**：按当前镜像重建 327,168 B 显示覆盖；从同一镜像提取 FWSEC 并替换显示 EFI 内的 FWSEC（`src/VbiosTools.cs`）。
- 运行时读取的是“正在运行”的 VBIOS。若卡上已有旧的 `vbios` 覆盖（例如从 v1.0.1 升级），将使用该覆盖作为基础做幂等重建；日志会明确提示。
- 新增管理员自检命令：`--vbios-selftest <outdir> [VBIOS file]`（不修改 ESP/注册表）。
- 仍不检查/限制驱动版本，但驱动必须提供 `NvAPI_GPU_GetVbiosImage`。
- 仍不刷写 SPI/VBIOS，不写 OTP。

## 兼容性与限制

- 已实机验证的 VBIOS：ASUS CMP 30HX `90.16.58.00.21`。
- 显示补丁仍针对 30HX TU116 Option ROM 布局；FWSEC 需为 40,432 B 且元数据与显示 EFI 匹配。布局/FWSEC 不兼容时会在写入系统前中止。
- 不要求用户提供 VBIOS 文件，但需要驱动提供 `NvAPI_GPU_GetVbiosImage`。
- 尚未在 clean-stock 卡上重新启动验证；v1.1.0 的启动链沿用 v1.0.0/v1.0.1 已验证路径。

## 验证摘要（本机）

- NVAPI 提取当前卡运行镜像：327,168 B，SHA-256 `585ecb87…`。
- 显示覆盖重建：输出 SHA-256 `585ecb87…`；PADCTL 已改站点、幂等重建路径通过。
- stock-like 镜像（25 个待处理 PADCTL 站点）重建结果一致。
- FWSEC 提取：40,432 B，SHA-256 `f63a4c7b…`；显示 EFI FWSEC 校验通过。
- v1.1.0 静默安装成功；`CMP30HX-ChainBootNext` 以 SYSTEM 手动启动，`LastTaskResult=0`，写入 `ARM old Boot0001 (guard=true)`。

完整说明、源码、引用项目和第三方声明见仓库：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 引用项目

- [rommel193911-sudo/cmp30hx-unlocker](https://github.com/rommel193911-sudo/cmp30hx-unlocker)（旧版解锁 EFI/载荷；仓库未提供 LICENSE）
- [wen111222333/cmp30hx-display-unlock](https://github.com/wen111222333/cmp30hx-display-unlock)（显示解锁 EFI、显示补丁/校准常量；GPL-2.0）
- [physicsdolphin/nv-uefi-unlocker](https://github.com/physicsdolphin/nv-uefi-unlocker)（UEFI 事务/资产链；GPL-2.0）
- [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker)（Rust EFI 基线；MIT）
- [cat3399/cmp40hx-display-unlock](https://github.com/cat3399/cmp40hx-display-unlock)（显示研究）
- [chenxluo/tu102-22g-uefi-unlock](https://github.com/chenxluo/tu102-22g-uefi-unlock)（FWSEC 提取思路；MIT）
- [pw066750-dotcom/cmp30hx-tu116-unlock](https://github.com/pw066750-dotcom/cmp30hx-tu116-unlock)（早期 TU116 研究）
- [NVIDIA NVAPI](https://docs.nvidia.com/nvapi/)（`NvAPI_GPU_GetVbiosImage` 接口）
- [Panchovix/nvidia-windows-vbios-vix-loader](https://github.com/Panchovix/nvidia-windows-vbios-vix-loader)（NVAPI 读取语义参考；GPL-3.0；未复制代码）
- [BreakZD/nvidia-vbios-studio](https://github.com/BreakZD/nvidia-vbios-studio)（NVAPI 提取探测顺序参考；GPL-3.0；未复制代码）
- [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher)（驱动补丁参考；本包不含驱动）
- [RainCandyTech 驱动](https://github.com/orgs/RainCandyTech/discussions/2)（本机验证驱动；本包不含驱动）
- [TechPowerUp GPU-Z](https://www.techpowerup.com/gpuz/)（内嵌诊断工具）

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供任何担保。修改 UEFI 启动项、ESP、GPU 注册表和使用未签名 EFI 可能导致无法启动/显示异常，可能影响保修、Secure Boot、BitLocker 和软件使用条款。旧版 CMP30HXUnlocker 资产没有上游 LICENSE 文件；GPU-Z 仅允许非商业再分发。详细权利说明和移除请求方式见仓库的 `THIRD_PARTY_NOTICES.md`。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — SHA-256 `EE6691E0A9FA25DA5B602B9DFBC90C488F54266FBD44739F8A9B4D67E849D696`
- `SHA256SUMS.txt`
