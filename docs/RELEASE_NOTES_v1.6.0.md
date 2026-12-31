# CMP 30HX All-in-One Unlocker v1.6.0

v1.6.0 在默认的 NVAPI 运行镜像读取之外，新增 **使用内置 GPU-Z 导出的 VBIOS** 方案。主界面可以直接启动内嵌的 GPU-Z，由用户导出 `.rom` 后选择该文件；工具会校验文件结构，并在系统部署与 U 盘构建中统一使用。默认 NVAPI 路径、五项功能开关、安全警告、部署链和 U 盘布局均保持不变。

GPU-Z 2.69.0 没有可用的自动保存 BIOS 命令行，因此本版的导出动作必须在 GPU-Z 界面中手动完成；这不是“完全自动提取”。工具不会自动点击 GPU-Z、不会自动选择显卡、不会刷写 VBIOS/SPI，也不会写 OTP。

![v1.6.0 主界面：系统部署全开，VBIOS 提取方案已选择并校验 GPU-Z 导出的 cmp30hx-vbios.rom](images/screenshot.png)

## 新增与改动

### 1. 主界面新增“VBIOS 提取方案”

- **自动读取（NVAPI 当前运行镜像）**：默认选项，行为与 v1.5.0 相同；
- **使用 GPU-Z 导出的 VBIOS 文件**：切换到文件来源；
- **运行内置 GPU-Z 提取...**：从程序内嵌资源释放 GPU-Z 2.69.0 到 `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe` 并启动；即使尚未做系统部署也可以使用；
- **选择 .rom 文件...**：选择 GPU-Z 导出的 `.rom/.bin`，先校验再切换；校验失败时保持原来源并报错；
- 文件校验通过后，标签显示“已校验: 文件名 (字节数)”，状态栏与日志记录来源、长度、SHA-256、归一化、FWSEC 和显示覆盖结果；系统与 U 盘的确认文本都会显示所选来源。

![U 盘模式与 GPU-Z 文件来源（v1.6.0 界面；本机已有系统部署的红色提示仍显示）](images/usb-gpuz.png)

### 2. 内置 GPU-Z 的导出流程

1. 点击“运行内置 GPU-Z 提取...”；
2. 在 GPU-Z 下拉框中确认选择 **NVIDIA CMP 30HX**（不要误选核显/其他 NVIDIA 显卡）；
3. 点击相机图标/“Save BIOS”，保存 `.rom` 或 `.bin`；
4. 回到本工具选择“使用 GPU-Z 导出的 VBIOS 文件”，点击“选择 .rom 文件...”并通过校验；
5. 按需选择系统或 U 盘模式，执行部署/构建。

命令能力探测结果：`/save`、`-savebios`、`/savebios`、`-save` 均只启动了 GPU-Z 而没有生成文件，只有 `-log` 成功写入 CSV。因此无法通过命令行安全地自动保存 BIOS；改为引导用户在 GPU-Z 内手动导出。工具不会自动判别 GPU-Z 中选的是哪张卡，也不验证文件确实来自本机这块卡，只校验文件内容结构。

### 3. 支持的输入与校验

文件必须与 30HX TU116 显示补丁兼容：

| 输入形式 | 说明 |
|---|---|
| 327,168 B Option ROM | 原厂或已经包含显示覆盖的 30HX Option ROM；按原厂/已覆盖站点幂等重建 |
| 1,047,040 B 完整 dump | 从 `0x28600` 提取 327,168 B Option ROM；两份 327,168 B 拷贝必须一致 |
| 0x4E000–0x4FE00 B 运行镜像链 | 末尾缺失的 0xFF 填充自动补齐到 327,168 B；仍需 `55 AA` 头 |

所有输入均需通过：

- PCI 厂商/设备 ID `10DE:2189`；
- 30HX 显示补丁 PADCTL 站点数量与布局（25 个站点）；
- FWSEC 提取为 40,432 B，且元数据与显示 EFI 加载常量兼容；
- 显示覆盖重建通过（校验成功日志会记录输出 SHA-256）。

两种来源最终都进入同一个 `VbiosTools`/显示 EFI 构建流程，不改变 EFI、固件载荷、显示补丁算法或 U 盘布局。

### 4. 系统部署与 U 盘构建

- `Installer.Install` 与 `UsbRescue.CreateCore` 共用 `VbiosSource.Load(opt)`；
- 系统部署的 `config.ini` 写入 `vbios_source=gpuz-file`，并追加 `vbios_source_file=<路径>`；默认仍为 `vbios_source=nvapi`；
- 文件来源的安装备份把原始输入保存为 `vbios-gpuz-image.bin`（NVAPI 仍为 `vbios-nvapi-image.bin`）；`vbios-build-info.txt` 记录 `source=gpuz-file`、`source file=...` 和 `source image`；
- U 盘 `Tools\rescue-build-info.txt` 写入 `source=gpuz-file`、`source file=...`、`source image bytes=... sha256=...`；U 盘仍是零系统改动，构建日志只写 U 盘 `Tools\usb-build.log`；
- 文件来源不调用 `NvAPI_GPU_GetVbiosImage` 读取 VBIOS，但设备识别、状态查询及安装/构建的其他步骤仍需要可用驱动、Secure Boot 关闭和当前 CMP 30HX。

### 5. 命令行

```powershell
CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file C:\path\cmp30hx-vbios.rom
CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file=C:\path\cmp30hx-vbios.rom
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E --vbios-file C:\path\cmp30hx-vbios.rom
```

`--vbios-file` 支持空格和等号两种写法；未提供时使用默认 NVAPI。静默模式仍不显示交互式安全确认，但会执行检测、校验并把结果/警告写入对应日志。GUI 文件选择器过滤 `.rom` 和 `.bin`；CLI 可使用其他文件名，但内容仍需通过相同校验。

### 6. 构建版本与资产

- `AppVersion`、`AssemblyVersion`、`FileVersion` 与清单版本更新为 `1.6.0` / `1.6.0.0`；`config.ini` 记录 `version=1.6.0`；
- 最终构建：**29,273,600 B**，`FileVersion 1.6.0.0`；
- SHA-256：`B22BDD320DB56C78E3DCA22962144CCA319BC87AC1953E08FD03CAF3075DD82D`；
- 不新增二进制资产：GPU-Z 2.69.0 原本已内嵌于 `assets/tools/GPU-Z.exe`（11,640,832 B，SHA-256 `064150DEBA75FA350CC46CD778345399DC12E059AE5FE2798B382074AEC2C76B`）；
- 未改动 EFI/VBIOS 固件载荷：显示 EFI 仍为 549,376 B，SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。

## 验证摘要

测试环境：ASUS CMP 30HX（VBIOS `90.16.58.00.21`，驱动 621.72 / 32.0.16.2172，Secure Boot 关闭），Intel 核显副屏，本机 Windows 11 x64。

- **文件来源探针**：327,168 B Option ROM（SHA-256 `107fab88...`）与 1,047,040 B 完整 dump（`f3d08f0d...`）均通过校验，FWSEC 元数据匹配，重建出的显示覆盖均为 `585ecb871016a4f02d64bb7e16bd32ce2f260115bb197c89af4fdc93ecba24cd`；
- **NVAPI 默认路径**：仍正常读取当前运行镜像（327,168 B，`585ecb87...`），行为未被文件来源改动；
- **内置 GPU-Z 释放**：管理员探针从内嵌资源释放 11,640,832 B 的 `GPU-Z.exe`，SHA-256 与仓库资产一致；
- **系统部署**：`--install-silent --vbios-file ...` 退出码 0；日志、`config.ini`、`vbios-gpuz-image.bin`、Option ROM、显示覆盖和 build info 均按文件来源记录；随后用默认 `--install-silent` 恢复为 NVAPI 来源；
- **U 盘构建**：当前实体 U 盘已拔除，改在 512 MB 临时 VHD（FAT32，卷标 `GPUZTEST`）上调用同一 `UsbRescue.CreateCore` 完成文件来源构建，`harness exit=0`、`bcdboot exit=0`、校验通过；显示 EFI 为 `9C40756D...`，显示覆盖为 `585ECB87...`，独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI` 正确，`\EFI\30HX\BOOTX64.EFI` 不存在，build info 为 `source=gpuz-file`；
- **重启后最终状态**（启动时间 `2026-12-31 12:58:35`）：v1.6.0 默认 NVAPI 来源、五项全开；CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **active x16**；`CMP30HX-ChainBootNext`/`CMP30HX-Gen3Speed` 两个任务 Ready/SYSTEM，无 `TEMP-*` 任务；
- **界面**：系统模式/ U 盘模式 × 默认来源/已校验文件来源的截图均通过真实 `MainForm` 捕获，文件校验标签、来源显示和已有系统部署警告正常。

### 未测试/限制

- 测试时实体 U 盘已被拔除，**未进行 v1.6.0 的实体 U 盘构建或实体 U 盘启动测试**；v1.6.0 的 U 盘文件来源只验证了临时 VHD 构建。v1.5.0 的实体 16 GB U 盘启动/共存测试仍然有效，因为本版没有改动 U 盘布局、EFI 链或显示 EFI 模板。
- 未自动化点击 GPU-Z 界面，也没有自动化“Save BIOS”；GPU-Z 2.69.0 的命令行保存探测全部失败。工具不会替用户选择 GPU-Z 中的显卡。
- GPU-Z 保存的是当前运行的镜像；若已有显示覆盖，导出的也会是覆盖镜像，不等于 SPI 原厂 VBIOS。本版未实现 SPI 读取或 VBIOS 刷写。
- 未穷举所有 0x4E000–0x4FE00 B 运行镜像变体；文件校验基于已知 30HX 布局，其他 VBIOS 版本仍属实验性支持，PADCTL/FWSEC 不匹配会被拒绝。
- 临时目录 `%TEMP%\CMP30HX-Unlocker-GPUZ\` 不自动清理，GPU-Z 可能在其中保存自己的设置；非管理员探针写入该目录时曾遇到权限错误，正式程序以管理员清单运行，管理员探针通过。
- 没有重新进行物理硬件损坏试验；本版未改动 v1.4.1 的开核/接口清洁警告、v1.5.0 的 U 盘独占路径与 BCD 清理。此前观察到的热重启后 4K160 短暂显示异常仍未在本版修复。
- 未测试 BitLocker 恢复、其他 U 盘/主板/固件、DVI、双 30HX、实际 NVDEC/NVENC 编解码负载。

## 升级与兼容性

- 默认仍为 NVAPI 自动读取，旧配置和旧命令行用法保持兼容；升级后无需重新部署即可继续使用现有 NVAPI 流程。
- 需要 GPU-Z 文件来源时，在界面中切换来源并重新部署（系统或 U 盘）即可；只读取文件进行校验不会写系统或 U 盘。
- 旧版 v1.2–v1.4 制作的 U 盘建议用 v1.5.0 或 v1.6.0 重做（独占显示 EFI 路径与 BCD 清理属于 v1.5.0 的改动）；v1.6.0 不改变 U 盘构建布局，已有 v1.5.0 U 盘可继续使用。
- 本版不是 VBIOS 刷写器，也不会把 GPU-Z 导出的文件写回显卡；修改的只是可删除的显示覆盖、显示 EFI、GPU 注册表 profile、任务及（可选的）U 盘。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,273,600 B，`FileVersion 1.6.0.0`，SHA-256 `B22BDD320DB56C78E3DCA22962144CCA319BC87AC1953E08FD03CAF3075DD82D`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`（系统全开 + 已验证 GPU-Z 文件）、`options.png`（功能可独立取消）、`usb-installed-warning.png`（本机已有系统部署的 U 盘警告）、`usb-gpuz.png`（U 盘模式 + GPU-Z 文件来源）、`conflict.png`、`sm-warning.png`、`display-warning.png`、`usb-dialog.png`
- 发布说明：`RELEASE_NOTES_v1.6.0.md`
- 完整文档：`README.md`、`docs/VERIFICATION.md`、`docs/ARCHITECTURE.md`、`docs/BUILDING.md`、`THIRD_PARTY_NOTICES.md`

## 引用

- 仓库：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>
- 详细说明：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- 第三方声明：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。使用 GPU-Z 仍受 TechPowerUp 官方条款约束；本项目内置的 GPU-Z 二进制未修改。请在能恢复的机器上操作，并先阅读 README、验证文档与第三方声明。Secure Boot 必须关闭；开核、显示输出解锁和未签名 EFI 均有硬件、稳定性、保修及使用条款风险。
