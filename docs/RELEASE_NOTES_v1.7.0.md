# CMP 30HX All-in-One Unlocker v1.7.0

v1.7.0 是一次**安全加固版**。它参考社区 SafeFix 工具的用户安全流程（环境自检、推荐不开核稳定模式、安装/启动失败自动回滚、更严格的 ROM 校验），但**没有复制其 C# 代码或内嵌 EFI/ROM 资源**；本版仍使用本机多次实机验证过的既有旧版解锁 EFI + 显示 EFI 链，不刷写 VBIOS/SPI、不写 OTP。

默认行为保持兼容：仍默认 NVAPI 读取 VBIOS、五项功能全开、支持 U 盘模式和内置 GPU-Z 文件来源。v1.7.0 在其上增加“先检查、可恢复”的保护层。

![v1.7.0 主界面：环境自检入口、稳定/全功能预设、系统全开，VBIOS 已选择并校验 GPU-Z 导出的 cmp30hx-vbios.rom](images/screenshot.png)

## 新增与改动

### 1. 环境自检（主界面按钮 + 部署前自动执行）

- 检查管理员权限、UEFI 启动模式、Secure Boot、CMP 30HX（`10DE:2189`）、BitLocker 保护/转换状态，以及名称匹配 `40HX/P104/PSeries/P2UNLOCK` 的已启用旧调速/解锁任务。
- **系统模式**会真实挂载 ESP，写入唯一的 `\EFI\cmp30hx_envcheck_<guid>.tmp`，读回校验后删除，并检查至少 64 MB 可用空间；失败会阻止系统部署。
- **U 盘模式**只做只读检查，明确不进行内部 ESP 写入测试，保持“只写 U 盘、不改本机系统”。
- 自检“未通过”会弹出详细列表并停止；“提醒”项会在部署确认框中再次汇总。`--install-silent` / `--usb-build-silent` 也会在写入前运行自检。
- BitLocker 仅提醒并建议先暂停保护或确认 48 位恢复密钥，**不会自动暂停 BitLocker**。旧调速任务只提醒，**不会自动暂停或删除**第三方任务。

![环境自检对话框（本机全部通过；ESP 已真实写入、读回并删除临时文件）](images/env-check.png)

### 2. 稳定预设与全功能预设

- **稳定预设（不开核）**：保留 DP/DVI 显示输出、PCIe Gen3 x16 和 8 GiB ReBAR；关闭 24 SM 开核和 NVDEC/NVENC fuse 解锁。更适合以点亮显示为主要目标、希望降低风险的场景。
- **全功能预设（开核）**：五项全部打开，仍会弹出开核核心屏蔽检测与显卡损毁风险确认。
- 预设只修改界面勾选，不自动部署；默认启动仍为五项全开，历史行为不变。

![稳定预设（关闭 24 SM 开核与视频 fuse，保留显示、Gen3 和 ReBAR）](images/stable-preset.png)

### 3. 安装失败事务回滚

系统安装现在在写入前先创建完整备份（GPU 类注册表导出、ESP 管理文件、计划任务 XML、`BootOrder.bin`/`BootNext.bin`、VBIOS 构建产物、旧 `config.ini` 和旧已安装程序副本）。如果之后任一步骤失败，安装器会自动：

- 删除项目写入的 17 个显示/RM 值与 `vbios`，再导入安装前注册表快照（确保原快照中不存在的键不会残留）；
- 恢复 ESP 管理文件，删除安装前不存在的新文件；
- 恢复计划任务旧 XML；安装前不存在的任务会移除；
- 恢复 `BootOrder`/`BootNext`，删除本次新建的 `BootXXXX` 项目条目；
- 恢复旧 `config.ini` 和旧已安装程序副本；首次安装失败时清理新建配置/程序副本；
- 保留日志、VBIOS 构建产物和备份目录，并抛出“已按安装前快照回滚”的错误。

### 4. 首次启动失败自动回滚

v1.7.0 在成功安装后写入 `guard_pending=1`、`guard_install_utc_ticks`、`guard_backup`、`guard_old_slot`、`guard_old_slot_created`。安装后的首次重启中：

- 正常进入 Windows 时，`CMP30HX-ChainBootNext` 验证最新显示 EFI 日志包含 `HANDOFF_READY`、时间新鲜，且是在本次安装**之后**写入；成功则清除 `guard_pending`，记录 `guard_last_confirm`。
- 如果首次启动没有产生有效的安装后握手日志，启动任务会自动：
  - 恢复安装前 GPU 显示/RM 注册表快照；
  - 从 `BootOrder` 移除所有描述含 `CMP30HX` 的项目项（保留 Windows Boot Manager）；
  - 设置 `BootNext=Windows Boot Manager`；
  - 禁用 `CMP30HX-Gen3Speed` 任务，保留 `CMP30HX-ChainBootNext` 作为回退保护；
  - 设置 `boot_rollback=1`，写 `boot-task.log` 和 `auto-rollback-notice.txt`；
  - 安装目录、日志与备份保留，供重新部署或“卸载 / 清理”。
- 以后启动时 `ChainBootNext` 看到 `boot_rollback=1` 只维持 Windows 回退，不再重新挂载解锁链。打开本工具时会显示回滚通知，主界面状态变红；重新部署会覆盖回滚状态并重新开始首次启动保护。

### 5. VBIOS 校验增强

- 所有归一化后的 VBIOS 输入都会验证三个 sum8 校验和块（`0x0–0xF200`、`0x20200–0x2B800`、`0x2B800–0x4E000`）。损坏或跳字节的镜像会被拒绝。
- 若不是 327,168 B Option ROM、0x4E000–0x4FE00 B 运行镜像链或 1,047,040 B 完整 dump，还会按 512 B 对齐扫描文件，寻找通过 PCI ID（`10DE:2189`）与三段校验和的 327,168 B 30HX Option ROM；因此可接受更多 GPU-Z/芯片 dump 布局。
- 仍保留 PADCTL 数量/布局、FWSEC 元数据和显示覆盖重建校验；NVAPI、GPU-Z 文件、U 盘构建都走同一套逻辑。

### 6. 命令行与构建

- `--install-silent` 在安装前运行包含 ESP 写入测试的环境自检；`--usb-build-silent` 运行只读自检，不写内部 ESP。
- `AppVersion` / `AssemblyVersion` / `FileVersion` / 清单版本更新为 `1.7.0` / `1.7.0.0`；`config.ini` 记录 `version=1.7.0` 和新的 `boot_rollback`/`guard_*` 字段。
- 最终构建：**29,303,808 B**，`FileVersion 1.7.0.0`；
- SHA-256：`9202CB1B225F3A33B8169B4B852F180BA8E2B2A7E4407A65A7A966E555973119`；
- 不新增任何二进制资产：未加入参考工具的 EFI/ROM，也未改动既有 EFI/固件载荷；显示 EFI 仍为 549,376 B、SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。

## 验证摘要

在 ASUS CMP 30HX（VBIOS `90.16.58.00.21`，驱动 621.72 / 32.0.16.2172，Secure Boot 关闭）和 Windows 11 x64 上：

- **环境自检**：管理员、UEFI、Secure Boot、显卡、BitLocker（未启用）、旧调速任务（未发现）和 ESP 真实写入/读回/删除全部通过，ESP 剩余 234 MB，无临时文件残留。
- **UI**：主界面（系统/ U 盘、默认/ GPU-Z 文件、全开/关闭 SM+视频+显示）、环境自检对话框、稳定预设均通过真实 `MainForm` / `EnvCheckDialog` 截图与字段校验。
- **启动守卫成功路径**：安装后首次重启与最终候选重启都写入 `BOOT-GUARD CONFIRMED`，`guard_pending` 从 1 变 0，没有回滚通知。
- **模拟首次启动失败**：设置未来时间戳后执行 `--boot-task`，观察到删除并恢复 17 个 RM 值与 `vbios`、恢复 BootOrder/BootNext、移除 CMP30HX BootOrder 项、`BootNext=Windows Boot Manager`、Gen3 任务禁用、`boot_rollback=1`、通知生成；随后正常重装恢复。
- **模拟安装中途失败**：仅测试构建在写完 BootNext 后注入异常，安装器自动回滚；安装前后对配置哈希、已安装程序哈希、BootOrder/BootNext、任务、GPU 注册表和 ESP 文件哈希做快照，结果**完全一致**；日志与备份保留。
- **VBIOS**：327,168 B Option ROM、1,047,040 B 完整 dump、已覆盖的 `585ecb87…` 镜像、社区 `.2e` 镜像均通过三段校验和；在 328,704 B 文件偏移 `0x400` 放置的 Option ROM 也能自动定位；翻转一字节的损坏镜像被拒绝。
- **U 盘回归**：v1.7.0 源码在 512 MB 临时 VHD（FAT32，卷标 `GPUZTEST`）上完成只读自检与 GPU-Z 文件来源构建，`harness exit=0`、`bcdboot exit=0`、校验通过；独占路径和 U 盘显示覆盖保持正常。
- **最终状态**：安装副本 `9202CB1B…`，`version=1.7.0`，五项全开、`boot_rollback=0`、`guard_pending=0`、`guard_last_confirm=2026-12-31 13:37:13`；CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **active x16**；两个任务 Ready/SYSTEM，无 `TEMP-*` 任务。

## 未测试 / 限制

- 当前机器没有实体 U 盘，v1.7.0 只做了临时 VHD 的 U 盘构建回归；未做 v1.7.0 实体 U 盘启动。v1.5.0 的实体 16 GB U 盘启动/共存验证仍然有效；EFI/U 盘布局未变。
- 自动回滚只覆盖**安装后首次重启的 Windows 握手**以及**安装进程内失败**；不是完整系统备份，也不会自动修复 Windows 进入后的 Code 43、花屏、掉卡、驱动异常或后续某次启动失败。
- BitLocker 只查询提醒，不自动暂停；本机未启用 BitLocker，已启用场景的真实恢复流程未测试。旧 40HX/P104 任务只提醒，不自动暂停或删除。
- 没有重新做真实硬件损坏试验；没有测试其他主板/显卡、DVI、双 30HX、BitLocker 恢复或实际 NVDEC/NVENC 编解码负载。热重启后 4K160 短暂显示异常仍未在本版修复。
- 没有采用参考工具的新单 EFI/FLR/预启动 NVRAM 守卫固件架构；没有复制其代码或 EFI/ROM 资源。参考工具的无签名文件/资源许可状态不明，本版仅借鉴其安全流程设计。

## 升级与兼容性

- 默认 NVAPI、五项全开、GPU-Z 文件来源、U 盘模式和旧版 v1.5.0 U 盘布局全部保持兼容；本版不要求刷写或更换 EFI 资产。
- 升级后直接重新部署一次即可写入新的守卫与回滚字段；现有安装的配置和 VBIOS 选择保持可用。
- 若首次重启看到“自动回滚保护已执行”，请查看 `install.log`、`boot-task.log`，确认显示接口/显卡/驱动后重新部署。需要恢复原厂状态时使用“卸载 / 清理”。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,303,808 B，`FileVersion 1.7.0.0`，SHA-256 `9202CB1B225F3A33B8169B4B852F180BA8E2B2A7E4407A65A7A966E555973119`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`（系统全开 + GPU-Z 文件来源 + 新按钮）、`stable-preset.png`、`env-check.png`、`options.png`、`usb-installed-warning.png`、`usb-gpuz.png`、`conflict.png`、`sm-warning.png`、`display-warning.png`、`usb-dialog.png`
- 发布说明：`RELEASE_NOTES_v1.7.0.md`
- 详细文档：`README.md`、`docs/VERIFICATION.md`、`docs/ARCHITECTURE.md`、`docs/BUILDING.md`、`THIRD_PARTY_NOTICES.md`

## 引用

- 仓库：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>
- 详细说明：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- 第三方声明：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。环境自检、稳定预设和自动回滚是降低部分操作风险的保护措施，不等于零风险，也不能修复硬件、驱动或显示接口问题。请在能恢复的机器上操作，并先阅读 README、验证文档和第三方声明。Secure Boot 必须关闭；开核、显示输出解锁和未签名 EFI 仍有硬件、稳定性、保修及使用条款风险。
