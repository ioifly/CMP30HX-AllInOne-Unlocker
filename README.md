# CMP 30HX 全功能一键解锁 (CMP 30HX All-in-One Unlocker)

面向 **ASUS / NVIDIA CMP 30HX（TU116，`10DE:2189`）** 的单文件图形化工具：把 PCIe Gen3、8 GiB ReBAR、24 SM 开核、NVDEC/NVENC 视频编解码和 DP/DVI 显示输出解锁整合成一次部署；v1.2.0 起可在 GUI 中制作 U 盘启动/救援盘；v1.3.0 起可检测 40HX/P104 解锁软件残留并清除/还原冲突，卸载会清除本项目的全部文件和系统改动；v1.4.0 起 24 SM、视频编解码和显示输出也改为可独立取消；v1.4.1 起在开核和显示输出解锁前加入核心屏蔽检测与硬件安全警告；v1.5.0 起“部署方式”可选 **U 盘启动**，一键只写 U 盘、不改本机系统；v1.6.0 起 VBIOS 来源可选 **NVAPI 自动读取** 或 **内置 GPU-Z 导出的 VBIOS 文件**；v1.7.0 起加入环境自检、稳定预设、安装失败事务回滚和首次启动失败自动恢复。

v1.5.0 的 **U 盘启动模式** 把一键部署的目标分为“本机系统”与“U 盘启动”：选择 U 盘启动后，主按钮变为“一键写入 U 盘启动”，只格式化并写入所选 U 盘。构建过程不写内部 ESP、GPU 注册表 profile/vbios、计划任务、固件启动项、BootOrder/BootNext 或本机安装目录，日志只写入 U 盘 `Tools\usb-build.log`。U 盘显示 EFI 使用独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`，与内部的 `\EFI\30HX\BOOTX64.EFI` 分离，避免 U 盘插入时被旧 EFI 的跨卷 chain-target 匹配劫持。实测纯 U 盘启动进入 Windows 后可保持 **24 SM 与 8 GiB ReBAR**；**显示输出与 Gen3 依赖 Windows 系统 profile，纯 U 盘模式下不生效**，需要这两项时请使用“安装到本机系统”。

v1.3.0 的 **冲突检测** 会扫描 UEFI 启动项、ESP 文件、计划任务、服务、启动注册表值、ProgramData、程序目录和运行中的进程，检测 40HX（cmpunlocker Windows 工具）和 P104 系列（P104Unlock、P104Gen2x4、P2UNLOCK 等）解锁软件残留；清除前自动备份，可还原上次清理。**卸载 / 清理** 会删除安装目录、全部任务、所有 CMP30HX 固件启动项、ESP 项目文件、显示/RM 注册表 profile、旧版显示安装器目录、日志和备份，并自删除安装目录。

v1.4.0 的 **功能开关** 让 24 SM（TPC 动态）、NVDEC/NVENC 和 DP/DVI 显示输出可以像 Gen3/ReBAR 一样分别取消。三个位写入 `\EFI\30HX\FEATURES.CFG`，同时与旧 EFI 的 TPC/media marker 同步；显示输出关闭时显示 EFI 跳过显示阶段，安装器不写入 VBIOS 覆盖和显示专用 RM 配置，但保留 CPU-RM/GSP-off 与 Gen3 设置。关闭显示输出后 30HX 不点亮显示器，必须使用核显或第二显卡。

v1.4.1 的 **解锁前安全保护** 在启用开核时先检测当前可用 SM 数和最近 EFI 日志中的 TPC 屏蔽记录，再弹出开核显卡损毁风险确认；启用显示输出时，必须在写入部署或制作 U 盘前确认已关机清洁显示器和 30HX 的 DP/DVI 接口及线缆，排除会导致短路的灰尘、金属碎屑、弯针等导电异物。两处确认的默认按钮都是“否”，检测结果和用户确认会写入日志。

v1.5.0 也修复了卸载时固件启动项清理不彻底的问题：除了删除 UEFI `BootXXXX` 和 `BootOrder` 引用，还会调用 `bcdedit` 删除 BCD 中的固件应用条目，避免重启后固件重新生成 `CMP30HX Unlock`。

v1.6.0 的 **VBIOS 提取方案** 在默认 NVAPI 自动读取之外增加“**使用内置 GPU-Z 导出的 VBIOS 文件**”：主界面可运行内嵌的 GPU-Z 2.69.0，用户在 GPU-Z 中点击相机/Save BIOS 保存 `.rom` 后，回到本工具选择该文件并校验（PCI ID `10DE:2189`、30HX Option ROM 布局、PADCTL 站点、FWSEC 元数据）；校验通过后，系统部署与 U 盘构建都使用该文件，走与 NVAPI 相同的显示覆盖/显示 EFI 重建和部署流程。GPU-Z 2.69 没有可用的自动保存命令行，因此导出这一步由用户在其界面中完成；工具不会自动操作 GPU-Z 或刷写显卡。

v1.7.0 的 **安全加固** 参考了社区 SafeFix 工具的安全流程并独立实现，没有复制其代码或内嵌 EFI：主界面新增“环境自检”和“稳定预设（不开核）”，系统安装前会实际检查 UEFI、Secure Boot、BitLocker、CMP 30HX、旧调速任务及 ESP 真实读写（U 盘模式只读检查，不写内部 ESP）；安装过程在中途失败时会按安装前快照自动恢复 GPU 注册表、ESP、计划任务、BootOrder/BootNext、配置和已安装程序；首次重启若没有完成有效的显示 EFI→Windows 握手，启动任务会自动恢复显示注册表快照、从 BootOrder 移除项目项、切回 Windows 启动并停用 Gen3 任务，同时留下可查看的通知与日志。VBIOS 输入还新增三段校验和验证，并可从任意 512 B 对齐的芯片 dump 中定位有效的 30HX Option ROM。

**v1.1.0 起不再检查、也不使用固定的 VBIOS 版本/覆盖文件**：安装时通过 `NvAPI_GPU_GetVbiosImage` 从当前显卡提取正在运行的 VBIOS 镜像，用该镜像重建显示 VBIOS 覆盖，并从同一镜像提取 FWSEC 写入显示 EFI。原厂运行镜像链可能比完整 Option ROM 少末尾 0xFF 填充（本机实测 326,656 B）；v1.1.1 会自动补齐到 327,168 B。整个过程不刷写 SPI/VBIOS、不写 OTP。

仓库：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker>  
发布页：<https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases>

> 社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联。解锁方式是不刷写 SPI/VBIOS、不写 OTP 的易失式 fuse-shadow 解锁，但仍有硬件/驱动/保修及使用条款风险，请阅读文末免责声明。

![界面预览（v1.7.0：系统部署全开状态，含“环境自检”和稳定/全功能预设，VBIOS 已验证 GPU-Z 导出的 cmp30hx-vbios.rom）](docs/images/screenshot.png)

![稳定预设（v1.7.0：关闭 24 SM 开核与视频 fuse，保留 DP/DVI 显示、Gen3 x16 和 ReBAR）](docs/images/stable-preset.png)

![环境自检（v1.7.0：UEFI、Secure Boot、BitLocker、显卡、旧调速任务和 ESP 真实读写测试均通过）](docs/images/env-check.png)

![本机已安装系统解锁时选择 U 盘启动模式的红色警告（v1.7.0：U 盘模式不会移除现有系统部署）](docs/images/usb-installed-warning.png)

![制作 U 盘启动盘的确认对话框（v1.5.0；只写 U 盘，不写内部 ESP/注册表/任务/固件启动项）](docs/images/usb-dialog.png)

![功能可独立取消的勾选示例（v1.7.0 界面；上方运行状态仍为当前已部署的全开状态，勾选变化在重新部署后生效）](docs/images/options.png)

![40HX / P104 解锁软件冲突检测（本机实际扫描结果：仅发现 P104Unlock 的 PSeriesUnlockNative 状态备份）](docs/images/conflict.png)

## 当前版本

- 版本：**v1.7.0**
- 单文件：`CMP30HX-Unlocker-AllInOne.exe`
- 图形界面：中文 WinForms（Windows 自带 .NET Framework 4.x / PowerShell）
- v1.7.0 变更：
  - 新增“环境自检”按钮和部署前自动自检：管理员权限、UEFI 启动、Secure Boot、CMP 30HX（`10DE:2189`）、BitLocker 状态、常见 40HX/P104 旧调速任务；系统模式会真实写入、读回并删除一个唯一的 ESP 临时文件（U 盘模式只读，不写 ESP）。
  - 新增“稳定预设（不开核）”和“全功能预设（开核）”快捷按钮；稳定预设只保留 DP/DVI 显示、Gen3 x16 和 8 GiB ReBAR，关闭 24 SM 开核与 NVDEC/NVENC fuse 解锁。默认全选状态保持不变，界面会根据操作者选择明确显示勾选项。
  - 系统安装改为事务式：部署前先备份，任一后续步骤失败时自动恢复安装前 GPU 类注册表、ESP 管理文件、计划任务、BootOrder/BootNext、`config.ini` 和已安装程序副本；安装日志、VBIOS 构建产物和备份目录保留用于排查。
  - 新增首次启动失败保护：安装成功后写入 `guard_pending=1` 和安装时间戳。Windows 启动任务确认本次显示 EFI 日志确实在安装后生成且包含 `HANDOFF_READY` 后清除标记；若首次重启未完成 Windows 握手，则自动恢复 GPU 显示/RM 注册表快照、从 BootOrder 移除 CMP30HX 项目项、设置回退 Windows Boot Manager、禁用 `CMP30HX-Gen3Speed`，设置 `boot_rollback=1` 并生成 `auto-rollback-notice.txt`。主界面会显示红色回滚提示和一次性通知。
  - VBIOS 校验新增三个校验和块的验证（覆盖 Option ROM 原厂输入、完整 dump、运行镜像链和已覆盖镜像）；若文件不是固定长度格式，还会按 512 B 对齐扫描并定位通过 PCI ID 与三段校验和的 327,168 B 30HX Option ROM，因此可接受更多 GPU-Z/芯片 dump 布局。
  - 命令行 `--install-silent` 与 `--usb-build-silent` 在写入前执行环境自检；失败则不进入后续流程。U 盘命令行的自检不写内部 ESP。
  - 本版不新增或修改 EFI/VBIOS 固件载荷；仍使用既有旧版解锁 EFI、显示 EFI、FWSEC 和显示覆盖算法；底层解锁链的行为不变，但备份/安装/启动失败回退更完整。
  - 实测：环境自检、ESP 真实写入/删除、首次启动守卫成功确认、模拟首次启动失败自动回滚、模拟安装中途失败后与安装前快照完全一致、VBIOS 校验和对齐扫描、v1.7.0 临时 VHD U 盘构建均通过；最终本机保持 v1.7.0 全开系统部署（NVAPI 来源）。
- v1.6.0 变更：
  - 新增“VBIOS 提取方案”设置组：默认 **自动读取（NVAPI 当前运行镜像）**，也可以选择 **使用 GPU-Z 导出的 VBIOS 文件**；
  - 新增“运行内置 GPU-Z 提取...”按钮：从内嵌资源释放 GPU-Z 2.69.0 到 `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe`（未安装系统部署时也可用）并启动；工具不会自动点击 GPU-Z 界面，也不会刷写显卡；
  - 新增“选择 .rom 文件...”按钮：读取 GPU-Z 导出的 `.rom/.bin`，校验长度（327,168 B Option ROM、1,047,040 B 完整 dump、或 0x4E000–0x4FE00 B 运行镜像链）、PCI ID `10DE:2189`、PADCTL 和 FWSEC；失败时不切换来源；
  - 系统部署与 U 盘构建共用 `VbiosSource.Load`：来源为 GPU-Z 文件时 `install.log` 记录 `VBIOS 来源: GPU-Z 导出文件 path=...`，`config.ini` 写入 `vbios_source=gpuz-file` 与 `vbios_source_file=...`；备份文件为 `vbios-gpuz-image.bin`；U 盘 `rescue-build-info.txt` 写入 `source=gpuz-file`；
  - 新增命令行 `--vbios-file <path>`，可用于 `--install-silent --vbios-file <path>` 和 `--usb-build-silent E --vbios-file <path>`；
  - 默认 NVAPI 路径保持不变；本版不新增二进制资产（GPU-Z 2.69.0 原本已内嵌），未改动 EFI/VBIOS 固件载荷；
  - 实测：327,168 B Option ROM 与 1,047,040 B 完整 dump 均通过校验并重建出同一显示覆盖 `585ecb87…`；GPU-Z 文件来源系统部署与 U 盘暂存/VHD 整盘构建通过；本机最终恢复为 v1.6.0 全开系统部署（默认 NVAPI 来源），24 SM/显示/8 GiB ReBAR/Gen3 x16 正常。
- v1.5.0 变更：
  - 主界面新增“部署方式”：**安装到本机系统** / **U 盘启动（只写 U 盘，不改本机系统）**；主按钮随模式显示“一键解锁并安装 / 重新部署 / 修复”或“一键写入 U 盘启动”；
  - U 盘构建完全只读本机：不写内部 ESP、GPU 注册表 profile/vbios、计划任务、固件启动项、BootOrder/BootNext 或 `C:\ProgramData\CMP30HX-Unlocker`；构建日志写入 U 盘 `Tools\usb-build.log`；
  - U 盘显示 EFI 改为独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`，`chain-target.txt` 同步指向该路径；U 盘不再包含内部的 `\EFI\30HX\BOOTX64.EFI`，修复 U 盘插入时劫持内部启动链的问题；
  - 卸载流程新增 `bcdedit` 固件条目清理，删除被固件在重启后恢复的 `CMP30HX` BCD 固件应用项；
  - 新增命令行 `--usb-build-silent <盘符> [gen3=1,rebar=1,sm=1,media=1,display=1]`（仅可移动 U 盘、无交互确认，安全提示写入 U 盘日志）；
  - 实机验证：纯 U 盘启动进入 Windows 后 **24 SM 与 8 GiB ReBAR** 保持，显示输出 `Disabled/No`、Gen3 不生效（需要系统 profile）；本机不存在系统部署时，拔掉 U 盘（或正常不选 U 盘启动）恢复原厂 **22 SM / 64 MiB ReBAR** 默认；
  - 本机已安装系统解锁时选择 U 盘模式会显示红色警告：U 盘模式不会移除现有系统部署，拔掉 U 盘后仍按原系统安装生效；要恢复默认需先“卸载 / 清理”并重启；
  - 最终本机恢复并验证 v1.5.0 全开系统部署（U 盘插入时内部链仍使用内部 ESP，未被 U 盘劫持）；本版未改动内嵌 EFI/固件资产。
- v1.4.1 变更：
  - 新增**开核前核心屏蔽检测**：通过系统自带 CUDA 驱动接口只读查询当前可用 SM 数，并读取最近显示 EFI 日志中的 `sms=`/`tpc=`、`loader.log` 中的 `TPC-UNLOCK` 屏蔽掩码；安装日志会记录检测结果；
  - 启用 24 SM 开核时弹出**显卡损毁风险警告**（供电/散热/电流应力、稳定性、花屏、驱动异常与保修风险），确认框默认按钮为“否”；
  - 启用 DP/DVI 显示输出时弹出**接口清洁警告**：必须关机断电清洁显示器与 30HX 的 DP/DVI 接口及线缆两端；灰尘、金属碎屑、弯针等导电异物可能造成引脚短路并烧毁显卡或显示器；
  - 主界面新增常驻红色安全警告；GUI 的“一键解锁并安装”和“U 盘救援”在真正写入前都会先执行这两项确认，取消则不会安装或格式化 U 盘；
  - `--install-silent` 仍会把检测结果与两条风险说明写入 `install.log`，但不会显示交互确认框；
  - 本版只改主程序 C# 源码与界面，未改动 EFI、固件载荷、VBIOS 覆盖逻辑或启动任务；安装副本与引导链保持全开。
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
- 已在本机完成 v1.0.0/v1.0.1 引导链的实际重启验证；v1.1.1 在本机真实原厂 VBIOS 路径上完成自检、安装，并于 2026-12-30 23:19 重启后验证显示/Gen3/BAR1；v1.2.0 的 U 盘启动链在临时 VHD 上验证了格式化、`bcdboot` 与文件/BCD 完整性；v1.3.0 在 2026-12-31 完成冲突检测/清理/还原的合成回归测试，以及两次完整卸载→重装回归。v1.4.0 在 2026-12-31 完成关闭 24 SM/视频、关闭显示和最终全开状态的实机重启验证；随后安装副本更新为最终 v1.4.0 UI 构建（相对最终引导验证仅界面提示文字变化），最终 EFI/配置保持全开。v1.4.1 在 2026-12-31 于本机完成真实开核状态下的检测、警告框/主界面截图、六种检测结论文案分支测试，以及安装后冷启动复核（24 SM、BAR1 8 GiB、Gen3 x16、双屏 4K160）。v1.5.0 在 2026-12-31 使用实体 16 GB U 盘完成纯 U 盘启动、系统零改动、普通重启恢复原厂默认、独占显示路径与内部链并存的实机验证，并恢复本机 v1.5.0 全开系统部署。

## 功能

| 功能 | 默认 | 说明 |
|---|---|---|
| 环境自检（v1.7.0） | GUI 按钮 + 部署前自动执行 | 检查管理员、UEFI、Secure Boot、CMP 30HX、BitLocker、常见旧调速任务；系统模式下真实写入/读回/删除 ESP 临时文件；失败时阻止部署，提醒项需在确认框中知悉 |
| 稳定 / 全功能预设（v1.7.0） | 可选按钮（默认勾选仍为五项全开） | 稳定预设关闭 24 SM 开核与视频 fuse，只保留 DP/DVI 显示、Gen3 x16 和 ReBAR；全功能预设恢复五项全开 |
| 安装 / 首次启动失败自动回滚（v1.7.0） | 自动 | 安装中途失败恢复安装前 GPU 注册表、ESP、任务、BootOrder/BootNext、config 和已安装程序；安装后首次重启无有效 Windows 握手时恢复显示注册表、移除 BootOrder 中 CMP30HX 项、切回 Windows 并禁用 Gen3 任务 |
| VBIOS 来源 | NVAPI 自动读取（可选 GPU-Z 导出文件） | v1.6.0 新增；默认读取当前运行镜像，也可运行内置 GPU-Z 导出 `.rom` 后选择该文件；校验长度/布局、PCI ID、PADCTL、FWSEC 和三段校验和；v1.7.0 起支持在任意 512 B 对齐的芯片 dump 中定位有效的 327,168 B 30HX Option ROM；GPU-Z 需用户手动保存 |
| PCIe Gen3 x16 | 开（可取消） | 旧版解锁 EFI + Windows 启动任务 `CMP30HX-Gen3Speed` |
| 8 GiB ReBAR | 开（可取消） | 旧版解锁 EFI 放置 8 GiB BAR1 |
| 24 SM 开核（TPC 动态） | 可取消（默认开） | 旧 EFI 的 TPC marker + 显示 EFI fuse 阶段；显示 EFI 读取 `\EFI\30HX\FEATURES.CFG` 的 `TPC` 开关。关闭后恢复原厂 SM 数（本机 22 SM）；v1.4.1 起启用前会检测当前 SM 数/EFI 屏蔽掩码并弹出显卡损毁风险确认；纯 U 盘启动实测 24 SM 可在 Windows 内保持 |
| NVDEC / NVENC | 可取消（默认开） | 旧 EFI 的 media marker + 显示 EFI 视频 fuse 阶段；显示 EFI 读取 `MEDIA` 开关。关闭后 NVDEC/NVENC fuse 保持原厂屏蔽值 |
| DP / DVI 显示输出 | 可取消（默认开） | 显示 EFI 显示阶段 + 运行时 VBIOS 覆盖 + 显示专用 RM profile；关闭后跳过显示阶段、移除显示 VBIOS/专用 profile，但保留 CPU-RM/GSP-off 与 Gen3 设置；需核显或第二显卡；v1.4.1 起启用前必须确认已关机清洁接口、无异物短路风险；纯 U 盘模式不安装 Windows 显示 profile，进入 Windows 后不生效 |
| U 盘启动模式（含原 U 盘救援盘） | 可将主部署方式切换为“U 盘启动”（也可点击“U 盘救援”） | 一键只写可移动 U 盘（FAT32）：解锁 EFI 链、独占路径的显示 EFI、功能开关、Windows Boot Manager/BCD 和工具副本；不写内部 ESP、GPU 注册表 profile/vbios、计划任务、固件启动项或本机安装目录；纯 U 盘启动 Windows 内 24 SM/8 GiB ReBAR 可保持，显示/Gen3 需系统 profile |
| 40HX / P104 解锁软件冲突检测 | 可选（GUI 按钮） | 检测并分组显示 UEFI 启动项、ESP 文件、计划任务、服务、启动注册表值、ProgramData、程序目录和进程；报告与本项目的冲突等级 |
| 冲突清除 / 还原 | 可选（GUI 按钮） | 整组件备份后清除；可还原上次清理。备份位于安装目录 `conflict-backup\`，卸载时一并删除 |
| 完整卸载 / 清理 | 可选（GUI 按钮） | 删除本项目全部文件与系统改动（包括旧版显示安装器目录），退出后自删除安装目录 |

软件显示当前 GPU、驱动、VBIOS、显示状态、BAR1、PCIe 链路和 EFI 日志摘要；部署/卸载/状态核对都可在 GUI 内完成。

## 解锁前安全检测与警告（v1.4.1）

打开 24 SM 或 DP/DVI 显示输出时，从 v1.4.1 起会在真正写入系统或 U 盘之前增加两道保护。两者都是**咨询性安全提示**，不能替代硬件检查，也不代表检测到了实际故障。

### 开核前核心屏蔽检测

点击一键部署（系统或 U 盘模式）或“U 盘救援”时，如果勾选了 24 SM，程序会先做一次只读检测：

1. 通过 Windows 系统目录自带的 NVIDIA CUDA 驱动接口（`System32\nvcuda.dll`，不需要安装 CUDA Toolkit）查询当前可用 SM 数；本机目标为 24 SM，若只读到 22 SM 说明至少有 2 个 SM 处于屏蔽/不可用状态。
2. 读取 ESP 上最近的显示 EFI 日志（`\EFI\40HX\LOGS\L*.LOG`）中的 `sms=` 和 `FUSE_FEATURES ... tpc=` 记录，以及 `\loader.log` 中的 `TPC-UNLOCK` 屏蔽掩码（例如本机为 `GPC0 detected disabled TPC mask=0x1`，即 1 个 TPC、2 个 SM）。
3. 汇总为对话框中的“当前可用 SM 数 / 检测结论 / 最近 EFI 屏蔽记录”，并写入日志（系统部署写 `install.log`，U 盘模式写 U 盘 `Tools\usb-build.log`）。

检测的几种结论：

- 读到 22 SM（或不足 24 SM）：报告检测到被屏蔽/不可用的 SM 数量；开核仍由 EFI 按实际屏蔽情况执行。
- 读到 24 SM 且日志有屏蔽记录：说明该卡有屏蔽核心，当前处于已开核状态。
- 读到 24 SM 但日志不可读或没有开核记录：明确提示无法确认原来是否还有可解锁核心，而不是断言“没有被屏蔽核心”。
- CUDA 查询失败：回退到 EFI 日志中的 `sms=`；两者都失败时报告检测失败，不会阻止用户自行决定是否继续。

![开核前核心屏蔽检测与显卡损毁风险警告（本机实测：CUDA 24 SM，EFI 日志检测到 2 个屏蔽 SM，默认按钮“否”）](docs/images/sm-warning.png)

确认框会同时给出**显卡损毁风险警告**：开核会改变 GPU 的 TPC 配置并让原本屏蔽的核心参与工作，可能带来更高的供电/电流与散热压力、稳定性问题、花屏/驱动异常，以及保修和硬件损坏风险；若显卡供电、散热或供电接口本身存在问题，不应继续。未勾选开核时不会弹出该确认。

### 显示输出解锁前接口清洁警告

勾选 DP/DVI 显示输出时，程序会在部署前弹出独立的接口清洁确认：

- 必须**先完全关机并断开电源**，再清洁显示器与 30HX 显卡的 DP/DVI 接口，以及线缆两端的插头；
- 接口内的灰尘、金属碎屑、弯针、氧化碎屑等导电异物可能造成引脚短路，**进而烧毁显卡或显示器**；
- 只能使用干燥压缩空气或无绒布清洁，不要用金属工具伸入接口；若接口弯针、破损或异物无法清除，请勿启用显示输出解锁。

![显示输出解锁前接口清洁警告（默认按钮“否”）](docs/images/display-warning.png)

显示输出解锁在下次启动时生效；安装完成提示会提醒用户先完全关机、拔掉电源并清洁检查接口后再开机。制作 U 盘时同样会弹出这两个确认（若勾选了对应功能），完成提示也会提醒在从该盘启动前关机清洁；U 盘模式的显示确认还会明确提示：纯 U 盘模式不安装 Windows 显示 profile，进入 Windows 后 30HX 显示输出不会生效。主界面功能选项旁常驻红色安全警告：

> 警告：开核可能损毁显卡；显示解锁前必须断电清洁接口，异物短路可能烧毁显卡。

两个确认框都使用“是/否”，**默认焦点在“否(N)”**；选择“否”或关闭对话框会停止本次安装/U 盘制作，不写入任何文件。确认或取消都会在界面日志中记录。命令行 `--install-silent` 没有交互界面：它仍会执行检测并把检测结果、损害警告和清洁警告写入 `install.log`，但**不会等待人工确认**，使用者需自行确保已阅读并接受风险。`--usb-build-silent` 同样不弹出确认框，检测结果和警告写入 U 盘 `Tools\usb-build.log`。

## 环境自检、稳定预设与自动回滚（v1.7.0）

### 环境自检

主界面右上角新增 **环境自检** 按钮；系统安装和 U 盘制作开始前也会自动执行同一套自检。自检项目：

1. **管理员权限**：本 GUI 需要以管理员运行。
2. **UEFI 启动**：当前 Windows 必须是 UEFI 启动；Legacy/CSM 不支持。
3. **Secure Boot**：从注册表读取状态；开启时禁止部署。
4. **CMP 30HX**：检查 `10DE:2189` 的显示类注册表键。
5. **BitLocker**：查询系统盘保护/转换状态；已开启或正在转换时会提醒可能要求 48 位恢复密钥，并建议先暂停保护或确认密钥已备份。本工具**不会自动暂停 BitLocker**。
6. **旧调速/解锁任务**：检查 `40HX`、`P104`、`P2UNLOCK`、`PSeries` 等名称的已启用任务并提醒；本版**不会自动暂停或删除**第三方任务，请在“冲突检测”中自行处理。
7. **ESP 实际读写测试（仅系统模式）**：挂载 ESP，在 `\EFI\` 写入一个唯一的 `cmp30hx_envcheck_*.tmp`，读回校验后删除；同时检查 ESP 剩余空间是否至少 64 MB。测试失败会阻止系统部署。U 盘模式只做只读检查，明确不写内部 ESP。

![环境自检对话框（v1.7.0，本机实测全部通过；ESP 真实写入后已删除）](docs/images/env-check.png)

自检发现“未通过”项时会弹出详细列表并停止部署；只有“提醒”项时继续，并在部署确认框中再次汇总。命令行 `--install-silent` 会执行包含 ESP 写入测试的自检；`--usb-build-silent` 执行只读自检。U 盘 GUI 模式在选定目标盘之后、格式化之前执行只读自检。

### 稳定预设

“解锁功能”区域新增两个快捷按钮：

- **稳定预设（不开核）**：开启 DP/DVI 显示输出、PCIe Gen3 x16 和 8 GiB ReBAR；关闭 24 SM 开核与 NVDEC/NVENC fuse 解锁。适合主要目的是点亮显示器、需要较低风险的场景。
- **全功能预设（开核）**：五项全部开启，仍会进入开核前核心屏蔽检测和损毁风险确认。

![稳定预设（关闭 24 SM 开核与视频 fuse，保留显示、Gen3 和 ReBAR）](docs/images/stable-preset.png)

预设只改变界面勾选，不会自动部署；默认启动状态仍是五项全开，以保持历史行为。已部署的配置会在启动时读入 `config.ini`；点击预设后可以继续单独调整任意复选框。

### 安装失败事务回滚

从 v1.7.0 起，`Installer.Install` 在写入前先创建安装备份（GPU 类注册表导出、ESP 管理文件、计划任务 XML、`BootOrder.bin`/`BootNext.bin`、VBIOS 构建产物，以及旧 `config.ini`、旧已安装程序副本）。`EnsureOldEntry` 之后的安装写入被包在事务中；任一后续步骤失败时自动执行：

1. 清除并恢复安装前 GPU 显示/RM 注册表值（先删项目写入的 17 个值与 `vbios`，再 `reg import` 快照，确保“原快照中不存在”的值不会残留）；
2. 按备份恢复 ESP 管理文件，删除安装前不存在的新文件；
3. 恢复四个计划任务的旧 XML；安装前不存在的任务会被移除，安装前禁用的任务按备份 XML 恢复；
4. 恢复原始 `BootOrder`/`BootNext`，并删除本次新建的 `BootXXXX` 项目条目；
5. 恢复旧 `config.ini` 与旧已安装程序副本；首次安装失败时删除新建配置和程序副本（若程序正在运行无法删除，会保留并记录）；
6. 保留安装目录内的日志、VBIOS 构建产物和备份用于排错，然后向 GUI/命令行抛出“已按安装前快照回滚”的错误。

事务回滚是**进程内 best-effort**：如果回滚过程中再次遇到权限、安全软件或磁盘错误，程序会记录失败项并提示使用“卸载 / 清理”。

### 首次启动失败自动回滚

v1.7.0 在正常安装后给 `config.ini` 写入 `guard_pending=1`、`guard_install_utc_ticks=<安装UTC时间>`、`guard_backup=<本次安装备份目录>`、`guard_old_slot`/`guard_old_slot_created`。首次重启时：

- 系统正常进入 Windows 后，`CMP30HX-ChainBootNext` 仍检查最近的显示 EFI 日志是否包含 `HANDOFF_READY`、时间是否新鲜，并额外要求该日志是在本次安装**之后**写入；确认成功后设置 `guard_pending=0`、`boot_rollback=0` 并记录 `guard_last_confirm`。
- 若本次启动没有产生安装后的有效 `HANDOFF_READY` 日志（例如链卡死、无法进入 Windows 或显示 EFI 未执行），启动任务将其视为首次启动失败，自动执行：
  - 从 `guard_backup` 恢复安装前 GPU 显示/RM 注册表（同样先删除项目值再导入）；
  - 恢复备份中的启动变量，然后从 `BootOrder` 中移除所有描述含 `CMP30HX` 的项目项，保留 Windows Boot Manager；
  - 设置 `BootNext=Windows Boot Manager`；
  - 禁用 `CMP30HX-Gen3Speed` 任务（保留 `CMP30HX-ChainBootNext` 作为后续回退保护）；
  - 设置 `boot_rollback=1`，写入 `boot-task.log` 和 `auto-rollback-notice.txt`；
  - 安装目录、日志和备份保留，供重新部署或“卸载 / 清理”。之后每次启动 `ChainBootNext` 检测到 `boot_rollback=1` 时只维持 Windows 回退，不再重新挂载解锁链。
- 下次打开本工具时，`auto-rollback-notice.txt` 会以对话框显示；主界面“本机状态”用红色文字提示“已自动回滚显示注册表并停止解锁链”。重新部署会覆盖 `boot_rollback=0` 并重新开始首次启动保护流程。

**边界**：该保护针对“安装后首次重启的 Windows 握手”。如果 Windows 已成功进入但驱动运行期出现 Code 43、花屏或掉卡，或后续某次启动才失败，本版不会自动触发首次启动回滚；请查看 `install.log`/`boot-task.log`，用“卸载 / 清理”恢复或重新部署。该机制不是完整系统备份，也不会自动修复硬件、驱动或显示接口问题。

## 本机验证摘要

**2026-12-31 v1.7.0 环境自检、稳定预设与自动回滚验证（本机系统部署 + 临时 VHD U 盘构建）**：

- **最终构建与安装副本**：29,303,808 B，`FileVersion 1.7.0.0`，SHA-256 `9202CB1B225F3A33B8169B4B852F180BA8E2B2A7E4407A65A7A966E555973119`；安装副本哈希相同。最终安装为默认 NVAPI 来源、五项全开、`boot_rollback=0`、`guard_pending=0`。最终重启（启动时间 `2026-12-31 13:36:44`）后 `guard_last_confirm=2026-12-31 13:37:13`；CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **active x16**；`CMP30HX-ChainBootNext` 与 `CMP30HX-Gen3Speed` 均 Ready/SYSTEM，无 `TEMP-*` 任务。本版未改动 EFI/VBIOS 固件资产。
- **环境自检**：管理员权限、UEFI、Secure Boot、CMP 30HX、BitLocker、旧调速任务和 ESP 真实写入/读回/删除测试全部通过；自检后无 `cmp30hx_envcheck_*.tmp` 残留文件。对话框截图见 [docs/images/env-check.png](docs/images/env-check.png)。非管理员探针会把管理员权限、BitLocker WMI 和 ESP 写入标为未通过，正式 GUI 通过管理员清单运行。
- **稳定预设 UI**：通过真实 `MainForm` 测试程序验证：稳定预设把 Gen3/ReBAR/显示保持为开、24 SM 与视频改为关；全功能预设恢复五项全开；环境自检、预设按钮、VBIOS 文件来源和 U 盘模式均正常显示。截图见 [docs/images/stable-preset.png](docs/images/stable-preset.png)。
- **首次启动守卫成功路径**：分别用安装后的首次重启和最终候选重启验证：`boot-task.log` 写入 `BOOT-GUARD CONFIRMED`，`guard_pending` 从 1 变 0，未生成回滚通知，链继续由 `BootNext=Boot0000` 启动。
- **模拟首次启动失败**：用测试脚本临时把 `guard_install_utc_ticks` 设为未来时间并设置 `guard_pending=1`，运行 `--boot-task`。日志/配置显示执行了：删除并恢复 17 个 RM 值和 `vbios`、`reg import` 退出 0、恢复 `BootOrder`/`BootNext`、从 BootOrder 移除 CMP30HX 项、`BootNext=Windows Boot Manager`、`CMP30HX-Gen3Speed` 被禁用、`boot_rollback=1`、生成通知。之后重新安装 v1.7.0 恢复。`CMP30HX-ChainBootNext` 保留并继续维持 Windows 回退。
- **安装失败事务回滚**：使用**仅测试构建**（编译时定义 `CMP30HX_TEST`，正式构建不包含该分支）在 `SetBootNext` 后注入异常。安装器返回失败并自动回滚。安装前后对配置哈希、已安装程序哈希、ESP 管理文件哈希、任务状态、GPU 注册表值（`vbios`/`RMPcieLinkSpeed` 等）、BootOrder/BootNext 做快照对比，**无差异**；日志与备份目录保留。测试用环境变量在正式 exe 中不存在对应测试分支。
- **VBIOS 校验增强**：327,168 B 原厂 Option ROM、1,047,040 B 完整 dump、预先覆盖的 `585ecb87…` 输出镜像、社区 `.2e` 原厂镜像（`f821ef96…` → 输出 `0b810fad…`）均通过三段校验和；在 328,704 B 文件偏移 `0x400` 放置原厂 Option ROM 也能定位并重建出 `585ecb87…`；故意翻转一个字节的 Option ROM 被三段校验和检查拒绝。
- **U 盘构建回归**：v1.7.0 源码在 512 MB 临时 VHD（FAT32，卷标 `GPUZTEST`）上完成只读环境自检和 GPU-Z 文件来源构建，`harness exit=0`、`bcdboot exit=0`、校验通过；U 盘仍使用独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`，`\EFI\30HX\BOOTX64.EFI` 不存在，未写内部 ESP。
- **限制**：当前机器没有实体 U 盘（仅 C:/D: 卷），v1.7.0 未做实体 U 盘构建/启动；此前 v1.5.0 的实体 16 GB U 盘启动验证仍然有效。未进行 BitLocker 已开启场景的实机测试（本机未启用），未做真实硬件损坏试验，未测试其他主板/显卡。自动回滚只覆盖安装后首次 Windows 握手失败；运行期 Code 43、花屏、后续启动失败不做自动修复。旧调速任务只提醒，不自动暂停。

**2026-12-31 v1.6.0 内置 GPU-Z VBIOS 来源验证（系统部署 + 临时 VHD U 盘构建）**：

- **最终构建与安装副本**：29,273,600 B，`FileVersion 1.6.0.0`，SHA-256 `B22BDD320DB56C78E3DCA22962144CCA319BC87AC1953E08FD03CAF3075DD82D`；`config.ini` 为 `version=1.6.0` 且五项全开。最终安装状态为默认 NVAPI 来源（`vbios_source=nvapi`），重启后 CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **active x16**；计划任务 `CMP30HX-ChainBootNext` 与 `CMP30HX-Gen3Speed` 均 Ready/SYSTEM，无 `TEMP-*` 任务。本版未改动 EFI/VBIOS 固件载荷：显示 EFI 仍为 549,376 B、SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。
- **GPU-Z 命令行探测**：内嵌 GPU-Z 2.69.0 不支持自动保存 BIOS；`/save`、`-savebios`、`/savebios`、`-save` 均未生成文件，只有 `-log` 生效。因此 v1.6.0 采用“内置 GPU-Z 引导导出 + 用户选择 `.rom` + 校验”的方式；工具不会自动操作 GPU-Z 界面。
- **内置 GPU-Z 释放**：管理员探针调用 `GpuZTool.EnsureExecutable()` 成功将内嵌 GPU-Z 释放到 `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe`（11,640,832 B），哈希 `064150DEBA75FA350CC46CD778345399DC12E059AE5FE2798B382074AEC2C76B` 与仓库 `assets/tools/GPU-Z.exe` 一致。
- **文件校验**：327,168 B 原厂 Option ROM（`107fab88…`）与 1,047,040 B 完整 dump（`f3d08f0d…`）均通过 PCI ID、PADCTL 站点和 FWSEC 元数据校验，并重建出同一个显示覆盖 `585ecb871016a4f02d64bb7e16bd32ce2f260115bb197c89af4fdc93ecba24cd`。默认 NVAPI 路径仍能正确读取当前运行镜像。
- **文件来源系统部署**：`--install-silent --vbios-file <327,168 B Option ROM>` 退出码 0；`install.log` 记录 `VBIOS 来源: GPU-Z 导出文件 path=...`，`config.ini` 写入 `vbios_source=gpuz-file` 与 `vbios_source_file=...`；备份包含 `vbios-gpuz-image.bin`（327,168 B，`107fab88…`）、`vbios-option-rom.bin` 与 `display-override-built.rom`（`585ecb87…`）。随后用默认 `--install-silent` 重新部署，最终状态恢复为 NVAPI 来源。
- **文件来源 U 盘构建**：当前实体 U 盘已拔除（无 `E:`）。使用同一 `UsbRescue.CreateCore` 流程在 512 MB 临时 VHD（V:，FAT32，卷标 `GPUZTEST`）上构建成功：`bcdboot exit=0`，校验通过；U 盘显示 EFI 为 `549,376 B / 9C40756D…`，`Tools\display-override-auto.rom` 为 `585ECB87…`，独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI` 正确，`\EFI\30HX\BOOTX64.EFI` 不存在；`rescue-build-info.txt` 记录 `version 1.6.0`、`source=gpuz-file`、来源文件名/长度/哈希和 `source image bytes=327168`。
- **限制**：v1.6.0 未在实体 U 盘上重新构建或做实体 U 盘启动测试（U 盘当时不在）；仅用临时 VHD 验证文件来源的 U 盘构建。未自动化点击 GPU-Z 界面，“运行内置 GPU-Z”后需要用户手动点击 Save BIOS；导出的是 GPU-Z 所选的当前运行镜像，若之前已有显示覆盖，导出文件也会是覆盖镜像。

**2026-12-31 v1.5.0 U 盘启动模式与零系统改动验证（实体 16 GB U 盘）**：

- **最终构建与安装副本**：29,264,384 B，`FileVersion 1.5.0.0`，SHA-256 `5B7FF5AD2B786021A24DE60100A23BC41D40196563EACB44E009E194551AB30F`；`config.ini` 为 `version=1.5.0` 且五项全开；内嵌 EFI/固件资产与 v1.4.1 相同（显示 EFI 549,376 B，SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`）。
- **实体 U 盘**：`Generic STORAGE DEVICE` 16 GB，FAT32，卷标 `CMP30HX`；使用 `--usb-build-silent E` 和最终安装器均成功制作/重建。
- **U 盘构建零系统改动**：在已恢复原厂默认的系统上制作 U 盘前后，快照对比无任何差异——无 `C:\ProgramData\CMP30HX-Unlocker`、无 ESP 项目文件、无 GPU `vbios`/显示/RM profile、无 `CMP30HX-*`/`TEMP-*` 任务、无 CMP30HX 固件启动项、BootOrder/BootNext 不变；构建日志只写入 `E:\Tools\usb-build.log`。`bcdboot /s` 只写 U 盘。
- **纯 U 盘启动**（无系统部署的原厂状态，固件启动 U 盘项）：U 盘 `loader.log`（11:31:44）和 `L0000001.LOG`（11:31:46）由本次启动生成；显示日志为 `tpc=true media=true display=true`、`sms=24`、`FUSE_DISPLAY_V2 READY`、`HANDOFF_READY Full`。进入 Windows 后 CUDA **24 SM**、BAR1 **8192 MiB**；显示状态为 **Disabled/No**；Gen3 测试中 `Gen3Set --status` 为 `cur=Gen1 x16 max=Gen2 x16 cap=Gen2`，请求 Gen3 返回 `0x56` 并失败（纯 U 盘模式不写 `RMPcieLinkSpeed`/显示 profile，属预期限制）。
- **普通重启恢复原厂默认**：不选择 U 盘直接重启后 CUDA **22 SM**、BAR1 **64 MiB**、显示 **Disabled/No**；U 盘日志时间不变（11:31），安装目录/ESP 项目文件均不存在；活动 BCD 回到内部 `Q:`。
- **独占显示 EFI 路径**：最终 U 盘 `chain-target.txt` 内容为 `\EFI\CMP30HX-USB\BOOTX64.EFI`，该显示 EFI 存在（549,376 B，SHA-256 `9C40756D…`），而旧的共享路径 `\EFI\30HX\BOOTX64.EFI` 不存在。失败复现表明旧共享路径会被内部旧 EFI 的跨卷 chain-target 匹配到，导致活动 BCD 变成 U 盘并改写固件条目；独占路径消除了该冲突。
- **U 盘插入 + 系统部署共存**：最终 v1.5.0 全开安装（Boot0000 项目项 + Boot0002 内部 Windows Boot Manager）在 U 盘保持插入时重启；U 盘日志保持 11:31 未更新，内部 `Q:\loader.log` 于 11:36:06 更新、`Q:\EFI\40HX\LOGS\L0000001.LOG` 于 11:36:08 更新，活动 BCD 为内部 `Q:`，BootTask 日志 `ARM old Boot0000 (guard=true)`；CUDA **24 SM**、显示 **Enabled/Yes**、BAR1 **8192 MiB**、Gen3 **x16**。
- **卸载固件条目清理**：发现仅删除 `BootXXXX` 后固件会在重启后恢复 `CMP30HX Unlock`；`bcdedit /delete {GUID}` 可持久移除（重启复核）。新版卸载加入 `bcdedit` 清理，最终卸载检查固件 BCD 中 `CMP30HX` 条目数为 0。
- **界面**：最终源码重新编译的主窗口/对话框验证：选择 U 盘启动时主按钮显示“一键写入 U 盘启动”；未安装系统时提示“只写 U 盘，拔盘正常启动即默认；Windows 内显示输出与 Gen3 不生效”；已安装系统时显示红色警告“U 盘模式不会移除它”。U 盘确认对话框明确列出不写内部 ESP/GPU 注册表/计划任务/固件启动项，并提示显示/Gen3 限制；日志只有内存/界面和 U 盘日志。
- 最终本机状态：v1.5.0 全开系统部署（24 SM、显示 Enabled、BAR1 8 GiB、Gen3 x16），`CMP30HX-ChainBootNext`/`CMP30HX-Gen3Speed` 两个任务 Ready，无 `TEMP-*` 任务；U 盘保留最终镜像。未测试 BitLocker 恢复、其他品牌/容量 U 盘、其他主板固件、实际 NVDEC/NVENC 解码负载、DVI 和双 30HX。要让当前机器仅靠 U 盘解锁并拔盘恢复默认，请先执行“卸载 / 清理”并重启；本机已有的系统部署不会被 U 盘模式自动删除。

**2026-12-31 v1.4.1 安全检测与警告验证（最终安装并冷启动复核）**：

- 最终构建与安装副本：29,253,632 B，`FileVersion 1.4.1.0`，SHA-256 `F24A7A7C399EE0AA48141BC9D3B8CCAD12E3E7920E95E2ADD0206767D61D22A0`；`config.ini` 为 `version=1.4.1` 且五项全开。本版未改动 EFI/VBIOS 资源：显示 EFI 仍为 549,376 B、SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。
- **真实检测**：管理员权限下调用 `SmCheck.Detect` 得到 CUDA SM=24、EFI SM=24、`tpcUnlockActive=true`，屏蔽掩码 `GPC0 mask=0x1（1 个 TPC，2 个 SM）`；非管理员无法读取 ESP 日志时仍读到 CUDA 24 SM，但检测结论改为“无法确认是否已启用 TPC 开核”，不会误报“没有屏蔽核心”。
- **结论文案分支**：对 22 SM、24 SM+有屏蔽记录、24 SM+日志不可读、24 SM+未启用开核、CUDA 失败回退 EFI、两者都失败六种情况分别测试通过。
- **界面**：用同一源码编译的测试程序启动真实主窗口并弹出两个确认框，截取了主界面（1360 宽、全开状态显示 24 SM/ReBAR 8 GiB/Gen3 x16/双屏 4K160）、开核检测警告、显示接口警告和可取消选项界面；两个确认框默认焦点均为“否(N)”；界面日志记录了检测结果、“已确认开核前风险警告”和“已确认显示输出接口清洁警告”。测试未点击继续安装。
- **安装日志**：最终 `--install-silent` 安装的 `install.log` 记录了开核检测结果、开核风险警告、显示接口清洁警告和全开部署完成。
- **最终冷启动**：v1.4.1 安装后完全关机再开机，CUDA **24 SM**、BAR1 **8192 MiB**、30HX 显示 **3840×2160@160Hz**（与核显双屏）、Gen3 **x16**；计划任务只有 `CMP30HX-ChainBootNext` 与 `CMP30HX-Gen3Speed`（均为 Ready/SYSTEM），没有 `TEMP-*` 临时任务；ESP 的 `FEATURES.CFG` 为 `TPC=1 MEDIA=1 DISPLAY=1`，四个旧 marker 均为 1；最新显示日志 `L0000019.LOG` 为 `tpc=true media=true display=true`、`sms=24`、`FUSE_DISPLAY_V2 READY`，`loader.log` 为 `TPC-UNLOCK POST` 与 `CMP30HX-GEN3: SUCCESS`。
- 未做实际硬件损坏试验；检测为只读软件查询（CUDA 当前 SM 数 + EFI 日志），不是对物理熔丝的直接测量；警告为咨询性安全提示。`--install-silent` 不显示交互确认。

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
3. 已安装可用的 CMP 30HX 驱动；**不检查/限制驱动版本**。默认 NVAPI 来源要求驱动提供 `NvAPI_GPU_GetVbiosImage` 接口（本机 621.72 验证）；选择 GPU-Z 导出的 VBIOS 文件时，构建不再依赖该接口读取 VBIOS，但设备检测、驱动状态和系统部署/U 盘制作的其他步骤仍需可用驱动。本工具不安装或修改驱动。
4. **不要求固定的 VBIOS 版本**。默认来源读取当前运行中的 VBIOS 镜像，v1.6.0 起也可使用 GPU-Z 导出的 VBIOS 文件；输入需符合本补丁的 30HX TU116 布局（0x4E000–0x4FE00 B 的运行镜像链，缺失的末尾 0xFF 填充会自动补齐为 327,168 B；或 327,168 B Option ROM；或 1,047,040 B 完整 dump；或任意 512 B 对齐位置包含有效 327,168 B 30HX Option ROM 的芯片 dump），通过三段校验和验证，FWSEC 需为 40,432 B 且元数据与显示 EFI 兼容。当前仅 ASUS CMP 30HX `90.16.58.00.21` 经过实机验证；其他 30HX VBIOS 版本属于实验性支持，布局/FWSEC 不匹配时会在写入系统前中止。
5. **建议先接 Intel 核显/第二显示输出**作为救援显示。
6. 当前仅验证了单张 ASUS CMP 30HX + 单 DP 输出 + Intel 副屏；DVI 输出和双 30HX 未在本项目完整验证。
7. U 盘启动模式额外要求一个可被 Windows 识别为 `Removable` 的 U 盘（会被格式化为 FAT32），并关闭 Secure Boot；纯 U 盘模式只写 U 盘，不需要也不应依赖本机系统部署。若本机已安装系统部署，需先“卸载 / 清理”并重启才能真正做到拔盘恢复默认。

> 如果想在 30HX 上使用官方驱动安装，可参考 [dartraiden/NVIDIA-patcher](https://github.com/dartraiden/NVIDIA-patcher)。本项目不包含驱动安装包。

## VBIOS 提取方案（v1.6.0）

本项目**不刷写显卡 VBIOS/SPI**，也不写 OTP。VBIOS 只作为构建显示覆盖和显示 EFI 的输入，不会写回显卡。

主界面“VBIOS 提取方案”提供两种来源：

1. **自动读取（NVAPI 当前运行镜像）**（默认）：安装或构建 U 盘时调用 `NvAPI_GPU_GetVbiosImage`，读取显卡当前正在运行的 VBIOS 镜像。该接口返回驱动当前使用的镜像；如果卡上已加载过别的 `vbios` 注册表覆盖，读到的就是覆盖，而不是 SPI 里的原厂 VBIOS。
2. **使用 GPU-Z 导出的 VBIOS 文件**：运行内置 GPU-Z，由用户在 GPU-Z 中保存 `.rom/.bin`，回到本工具点击“选择 .rom 文件...”，校验通过后用于系统部署或 U 盘构建。

### 用内置 GPU-Z 导出

1. 在主界面“VBIOS 提取方案”点击 **运行内置 GPU-Z 提取...**。程序从内嵌资源把未修改的 GPU-Z 2.69.0 释放到 `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe` 并启动；即使本机尚未执行系统部署也可以用。GPU-Z 可能在该临时目录写入自己的配置文件。
2. 在 GPU-Z 的显卡下拉框中选择 **NVIDIA CMP 30HX**（不要误选核显或其他 NVIDIA 显卡），等待 VBIOS 信息读取完成。
3. 点击 GPU-Z 的相机图标/“Save BIOS”保存 `.rom/.bin` 文件，然后关闭 GPU-Z。
4. 回到本工具，确认已选中“使用 GPU-Z 导出的 VBIOS 文件”，点击 **选择 .rom 文件...**，选择刚保存的文件。校验成功后标签显示“已校验: 文件名 (字节数)”，日志和底部状态栏显示文件校验结果；校验失败不会切换到文件来源。
5. 按需选择系统模式或 U 盘模式后执行部署。确认对话框会显示“VBIOS 来源：GPU-Z 导出文件”。

> GPU-Z 2.69 没有可用的自动保存 BIOS 命令行：实测 `/save`、`-savebios`、`/savebios`、`-save` 均不生成文件，只有 `-log` 有效。因此本工具不会自动点击 GPU-Z 界面；导出的最后一步需要用户在 GPU-Z 中手动完成。工具也不会自动选择显卡或校验 GPU-Z 界面显示的是哪张卡，请自行确认。

### 文件校验与处理

“选择 .rom 文件...”会调用与部署相同的 `VbiosTools.NormalizeOptionRom`、FWSEC 提取和显示覆盖重建逻辑；验证在切换来源之前完成：

- **长度/布局**：接受 327,168 B 的 30HX Option ROM、1,047,040 B 的完整 dump（两份 327,168 B Option ROM 必须一致），以及 0x4E000–0x4FE00 B 的运行镜像链（末尾缺失的 0xFF 填充自动补齐到 327,168 B）。v1.7.0 起，其他长度的文件会按 512 B 对齐逐段检查；若包含一个通过 PCI ID 与三段校验和验证的 327,168 B 30HX Option ROM，会提取该段并报告其偏移。
- **三段校验和**：对 0x0–0xF200、0x20200–0x2B800、0x2B800–0x4E000 三个区域做 sum8 校验；v1.6.0 及更早版本不会对输入先做这一段检查，v1.7.0 起损坏或跳字节的镜像会在此处失败。
- **PCI ID**：Option ROM 头/PCIR 必须为 NVIDIA `10DE:2189`（CMP 30HX TU116）。
- **显示补丁结构**：PADCTL 站点总数（25 个）及站点布局需符合校准补丁；支持原厂或已覆盖的镜像，并按幂等方式重建。
- **FWSEC**：必须能提取 40,432 B 的 `FWSEC_PROD`，且描述符元数据与显示 EFI 的加载常量兼容；通过后生成并校核 327,168 B 显示覆盖。
- 校验结果日志包含来源文件路径、原始长度/SHA-256、归一化说明、FWSEC 详情和输出覆盖 SHA-256。文件只是输入；仍可随时切回“自动读取（NVAPI）”。

两种来源最终都走相同的构建流程：

1. 把输入归一化为 327,168 B Option ROM；
2. 按仓库内嵌的 30HX 显示补丁（GPL-2.0 来源）重建 327,168 B 显示覆盖 ROM；
3. 从同一镜像提取 40,432 B FWSEC，替换显示 EFI 模板中的基准 FWSEC。

显示覆盖在显示输出开启时写入 GPU 类键的 `vbios` 值，显示 EFI 写入 ESP；U 盘模式只把生成结果写入 U 盘。两者都是可删除/可重写的配置，不改变显卡 SPI 内容。FWSEC 元数据不匹配时会中止并保留备份/日志；其他 30HX VBIOS 版本属于实验性支持。

### 运行镜像与文件来源的语义

- NVAPI 返回和 GPU-Z 保存的都是“当前运行的 VBIOS 镜像”，不是对 SPI 的读取。如果卡上已有显示覆盖，二者得到的通常都是覆盖镜像；工具会幂等重建。若希望从原厂镜像重新开始，请先移除现有 `vbios` 覆盖并重启。
- 文件来源只改变 VBIOS 输入，不改变 FWSEC 校验、显示覆盖算法、生成 EFI 资产、部署链或 U 盘布局；默认 NVAPI 行为保持不变。
- 仍要求已安装可用驱动以识别 CMP 30HX 和部署/构建；只是文件来源构建不再调用 `NvAPI_GPU_GetVbiosImage` 来读取 VBIOS。Secure Boot 仍需关闭。
- 文件来源的构建产物：系统部署备份用 `vbios-gpuz-image.bin`（NVAPI 仍为 `vbios-nvapi-image.bin`），`config.ini` 写 `vbios_source=gpuz-file` 和 `vbios_source_file=<路径>`；U 盘 `rescue-build-info.txt` 写 `source=gpuz-file`、`source file=<路径>` 与 `source image bytes=... sha256=...`。

高级命令行（管理员）：

```powershell
CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file C:\path\cmp30hx-vbios.rom
CMP30HX-Unlocker-AllInOne.exe --install-silent --vbios-file=C:\path\cmp30hx-vbios.rom
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E --vbios-file C:\path\cmp30hx-vbios.rom
```

`--install-silent` 和 `--usb-build-silent` 都接受 `--vbios-file <路径>` 或 `--vbios-file=<路径>`；未提供时使用默认 NVAPI 来源。U 盘静默构建的盘符和功能参数写法不变，选项顺序可调。GUI 文件选择器过滤 `.rom` 和 `.bin`；CLI 可按路径传入相同布局的其他文件名，但仍需通过相同的长度、PCI ID、PADCTL 和 FWSEC 校验。GUI 文件来源仅以管理员身份运行时可用；所有写入仍需通过开核/显示接口安全确认。

## 快速开始

1. 从 [GitHub Releases](https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/releases) 下载 `CMP30HX-Unlocker-AllInOne.exe`。
2. 右键 → 以管理员身份运行。
3. 可先点击右上角“环境自检”；如果主要目的是点亮显示输出，建议先点击“稳定预设（不开核）”，再按需调整复选框。稳定预设保留显示、Gen3、ReBAR，关闭 24 SM 开核和视频编解码。五项默认全开；关闭显示输出将无法在 30HX 上显示画面，需使用核显或第二显卡；纯 U 盘模式不会在 Windows 内启用显示/Gen3。
4. 在“VBIOS 提取方案”选择默认的 **自动读取（NVAPI 当前运行镜像）**，或点击“运行内置 GPU-Z 提取...”导出 BIOS，再选择“使用 GPU-Z 导出的 VBIOS 文件”并点击“选择 .rom 文件...”完成校验。使用 GPU-Z 时需自行在 GPU-Z 中选择 CMP 30HX 并手动保存；详见下文。
5. 系统模式点击“一键解锁并安装 / 重新部署”，U 盘模式点击“一键写入 U 盘启动”。程序会先做环境自检；失败会停止并显示原因。随后在勾选开核或显示输出时弹出对应的检测/安全警告确认框（默认“否”）；确认后系统模式写入 ESP/注册表/任务，U 盘模式只格式化并写入 U 盘；完成后系统模式重启生效。
6. 系统模式重启后可再次打开软件核对状态，或点击“打开 GPU-Z”人工检查 24 SM / 视频功能；U 盘模式在主板启动菜单选择该 U 盘启动，纯 U 盘启动的 Windows 内显示/Gen3 预期不生效，22/24 SM 和 BAR1 可用 CUDA/`nvidia-smi` 核对。
7. 安装后的首次重启会启动自动保护：若没有完成显示 EFI→Windows 握手，程序会自动恢复安装前显示注册表、停止解锁启动链并切回 Windows。若看到“自动回滚保护已执行”通知，请先查看 `install.log`/`boot-task.log`，再决定重新部署或“卸载 / 清理”。环境自检、稳定预设和回滚细节见上文 v1.7.0 章节。

## U 盘启动模式（v1.5.0；原 U 盘救援盘）

主界面“部署方式”选择 **U 盘启动（只写 U 盘，不改本机系统）** 后，主按钮变为“一键写入 U 盘启动”。插入可移动 U 盘并点击主按钮（或点击“U 盘救援”快捷按钮），选择 U 盘、确认格式化，然后通过开核/显示接口安全确认即可制作。制作会**只写入 U 盘**：

v1.6.0 起 U 盘构建同样支持两种 VBIOS 来源：可在“VBIOS 提取方案”选择已校验的 GPU-Z 导出文件，确认框会显示该来源；不选择时仍使用默认 NVAPI。显示 EFI、显示覆盖和 FWSEC 的校验/重建逻辑与系统部署相同；U 盘仍是零系统改动，只把重建结果和工具副本写入 U 盘。

v1.7.0 起，U 盘模式在选定目标盘后会执行一次**只读**环境自检（管理员、UEFI、Secure Boot、CMP 30HX、BitLocker 提醒、旧调速任务提醒）；不进行 ESP 写入测试，也不写注册表、任务、BootOrder/BootNext 或本机安装目录。静默 `--usb-build-silent` 同样先做只读自检。

![U 盘模式下的“VBIOS 提取方案”：使用已校验的 GPU-Z 导出文件（v1.6.0 界面，本机已有系统部署的红色警告仍显示）](docs/images/usb-gpuz.png)

- 不写内部 ESP，不修改 GPU 注册表 profile/`vbios`，不注册计划任务，不新增/删除固件启动项，不修改 BootOrder/BootNext；
- 不创建 `C:\ProgramData\CMP30HX-Unlocker`，也不写本机 `install.log`；构建日志和安全提示只写入 U 盘 `Tools\usb-build.log`；
- 制作前会先在系统临时目录完成 VBIOS/FWSEC 读取（NVAPI 或选中的文件）、显示 EFI 重建和暂存链校验，临时目录随后删除；如果失败发生在格式化前，不会触碰 U 盘。

启动链：

```text
主板 UEFI 启动菜单选择 U 盘（或由固件枚举 U 盘启动项）
  └─ \EFI\Boot\BOOTX64.EFI                        旧版解锁 EFI（Gen3 / ReBAR / 可选 24SM / 可选 NVDEC/NVENC）
        └─ chain-target.txt → \EFI\CMP30HX-USB\BOOTX64.EFI   按当前 VBIOS 重建的显示 EFI（独占路径）
              └─ \EFI\Microsoft\Boot\bootmgfw.efi     U 盘上的 Windows Boot Manager
                    └─ 本机 C:\Windows                 BCD 指向的系统分区
```

> **为什么显示 EFI 用独占路径？** 旧版解锁 EFI 的 `chain-target.txt` 会在启动时对**所有卷**尝试目标路径。若 U 盘也使用内部的 `\EFI\30HX\BOOTX64.EFI`，插入的 U 盘会被内部旧 EFI 误选中，导致启动链改用 U 盘的显示 EFI/Windows Boot Manager，并进一步改写固件启动项。v1.5.0 让 U 盘只写 `\EFI\CMP30HX-USB\BOOTX64.EFI`，内部链只认 `\EFI\30HX\BOOTX64.EFI`，两者互不干扰；已实测 U 盘插入时内部部署仍从内部 ESP 启动。

### 纯 U 盘启动后实际能解锁什么

在**本机没有安装系统部署**的原厂状态（Secure Boot 关闭）下，实测从 U 盘启动：

- **24 SM 开核**：Windows 内 CUDA 报告 **24 SM**（原厂 22 SM）；
- **8 GiB ReBAR**：BAR1 **8192 MiB**；
- **显示输出**：`Display Active/Attached = Disabled/No`，Windows 内 30HX 不点亮显示器；
- **PCIe Gen3**：`Gen3Set --status` 为 `cur=Gen1 x16 max=Gen2 x16 cap=Gen2`，请求 Gen3 返回 `0x56`，Windows 内不生效；
- 旧 EFI/显示 EFI 日志仍会记录已执行 Gen3/24SM/NVDEC/NVENC/显示阶段，但 Windows 驱动需要的显示 VBIOS 覆盖、显示/RM profile 和 Gen3 启动任务没有写入系统，因此不会在 Windows 内保持。

如果你需要 **Windows 内的显示输出或 Gen3**，请使用“安装到本机系统”部署；纯 U 盘模式定位为“只改启动阶段、拔盘恢复默认”。NVDEC/NVENC 仅验证了启动阶段 fuse 日志，未做实际播放器编码/解码负载测试。

### 拔掉 U 盘恢复默认的条件

- **本机未安装系统部署**：U 盘只提供启动时解锁，不写系统；不选择 U 盘启动（或拔掉 U 盘）时，正常启动就是原厂默认。实测普通重启后恢复 **22 SM / 64 MiB ReBAR / 显示关闭**，U 盘日志不再更新。
- **本机已安装系统部署**：U 盘模式不会移除它；拔掉 U 盘后仍会按现有系统部署生效。主界面会显示红色警告；要真正恢复默认，请先点击“卸载 / 清理”并重启，再使用 U 盘模式。
- 卸载/清理会删除任务、ESP 项目文件、GPU 注册表 profile/`vbios` 和 BCD 固件条目（包括用 `bcdedit` 清理被固件在重启后恢复的条目）。

### 制作步骤

1. 关闭 Secure Boot，保持当前 CMP 30HX 驱动可用。
2. 插入可移动 U 盘，在“部署方式”选择“U 盘启动”，点击“一键写入 U 盘启动”（或点击“U 盘救援”按钮，它会自动切换到 U 盘模式）。
3. 选择 U 盘并确认格式化；如勾选了 24 SM/显示输出，先完成开核/接口清洁安全确认（默认“否”）。
4. 确认“格式化并制作”。程序按要求写入解锁 EFI、独占路径显示 EFI、功能开关、Windows Boot Manager/BCD 和工具副本，最后校验关键文件。
5. 需要解锁时重启，在主板启动菜单选择 `UEFI: <U 盘>`；不需要时正常启动即可。
6. 如内部 ESP 启动链损坏，可在进入 Windows 后运行 U 盘 `Tools\CMP30HX-Unlocker-AllInOne.exe` 或已安装工具，使用“安装到本机系统”重新部署修复。

U 盘根目录大致内容：

```text
\EFI\Boot\BOOTX64.EFI                 旧版解锁 EFI（默认 UEFI 回退路径）
\EFI\CMP30HX\CMP30HX.EFI              旧版解锁 EFI（规范路径）
\EFI\CMP30HX-USB\BOOTX64.EFI          按当前 VBIOS 重建的显示 EFI（U 盘独占路径）
\EFI\30HX\FEATURES.CFG                本盘的功能开关（24SM/视频/显示）
\EFI\Microsoft\Boot\...               bcdboot 生成的 Windows Boot Manager / BCD / 字体与语言文件
\booter_load_tu11x.bin ...            旧版 EFI 载荷
\tx.ini, \chain-target.txt, \tu116-*.txt
\USB_RESCUE_README.txt                操作说明
\Tools\CMP30HX-Unlocker-AllInOne.exe  工具副本（系统部署/修复用）
\Tools\usb-build.log                  本次构建日志与安全提示
\Tools\licenses\...                   第三方许可证/声明
```

需要特别注意：

- 制作会**快速格式化**所选 U 盘为 FAT32，清空其中全部数据；操作不可撤销。
- 仅列出 `DriveType.Removable` 且已分配盘符的可移动磁盘；某些 USB SSD/移动硬盘或多分区盘不会出现在列表中。
- FAT32 单文件上限为 4 GB；旧版 Windows 的 `Format-Volume` 可能还有 32 GB 卷大小限制，若格式化失败请换用 Windows 11 较新版本或较小容量 U 盘（本机 Windows 11 26300 上 512 MB 临时 VHD 测试通过；实体 16 GB U 盘也通过）。
- 启动 U 盘链需要 Secure Boot 关闭；BitLocker 系统从 U 盘启动时可能要求恢复密钥（未测试）。
- 主板 BIOS 需允许从 USB/可移动设备进行 UEFI 启动；若启动菜单看不到 U 盘，请检查 USB Boot/UEFI Only 设置和 U 盘文件系统。
- **U 盘构建器本身不新增/删除固件启动项，不改写内部 ESP、注册表或任务**；U 盘启动由主板启动菜单选择。固件可能在插入可启动 U 盘后自动枚举一个 U 盘启动项；这不是本工具写入的 BootXXXX。
- U 盘插入时不会劫持内部系统部署的启动链（v1.5.0 独占路径已实机验证）；旧版 v1.2–v1.4 制作的 U 盘应重新制作。
- 不修复 Windows 系统分区本身；如果 Windows 也无法启动，本 U 盘不能替代 Windows 修复介质。
- 纯 U 盘模式不支持 Windows 内显示输出和 Gen3（需系统 profile）；如果内部安装已损坏或需要系统级解锁，进入 Windows 后使用“安装到本机系统”重新部署。
- 本 U 盘与当前显卡 VBIOS、当前机器和当前 Windows 绑定；更换显卡、刷写 VBIOS 或重装 Windows 后需重新制作。
- 已在本机实体 16 GB U 盘上完成一次 UEFI 启动（原厂状态）：**实体 U 盘启动已实测**；其他 U 盘、主板固件和 BitLocker 场景仍需自行确认。

命令行（高级用户）：

```powershell
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E gen3=1,rebar=1,sm=0,media=1,display=0
CMP30HX-Unlocker-AllInOne.exe --usb-build-silent E --vbios-file C:\path\cmp30hx-vbios.rom
```

`--usb-build-silent` 只接受可移动 U 盘盘符，**无交互确认**，会格式化 U 盘；v1.7.0 起在构建前执行只读环境自检。开核检测结果和两条安全警告写入 U 盘 `Tools\usb-build.log`，请仅在已确认风险后使用。若静默构建在格式化前失败，命令行额外在 `%TEMP%\CMP30HX-usb-build-error.txt` 追加一条错误诊断（临时目录文件，不写安装目录）；GUI 构建失败只在界面日志/对话框显示。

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
  检查最新显示 EFI 日志、`HANDOFF_READY`、`chain-target.txt`、旧/显示 EFI 文件；通过则把 `BootNext` 指回旧解锁 EFI，失败则回退 Windows Boot Manager，避免启动循环。v1.7.0 起首次启动还要求日志在安装后写入：成功时清除 `guard_pending`；失败时执行首次启动自动回滚（恢复显示注册表、过滤 BootOrder、切回 Windows、禁用 Gen3 任务并写通知），并设置 `boot_rollback=1`，以后不再重新挂载解锁链。
- `CMP30HX-Gen3Speed`（SYSTEM）运行内嵌 `Gen3Set.exe --gen 3 --wait 30`，在驱动就绪后通过 RM 设置 Gen3。
- 安装时在 GPU 类键写入显示/RM profile 和运行时生成的 VBIOS 覆盖；显示输出关闭时移除显示 VBIOS/显示专用 profile，只保留 CPU-RM/GSP-off 与 Gen3 相关设置。旧 EFI 的启动项如果存在则复用，否则从 Windows Boot Manager 的 HD 设备路径新建。
- `\EFI\30HX\FEATURES.CFG` 的 `TPC`、`MEDIA`、`DISPLAY` 三个位由显示 EFI 在每次启动时读取；文件缺失时按历史行为全部启用。显示 EFI 在 ESP 日志中记录 `CMPUNLOCKER-FEATURES` 和 `FUSE_FEATURES`。
- 不修改 BIOS，不刷写 SPI/VBIOS，不写 OTP。详细架构见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。
- **U 盘启动模式（v1.5.0）**：U 盘使用自己的旧 EFI、独占路径显示 EFI（`\EFI\CMP30HX-USB\BOOTX64.EFI`）和 `bcdboot /s` 生成的 Windows Boot Manager/BCD，不注册 Windows 任务、不写 ESP/注册表；因此启动阶段的 Gen3/ReBAR/24SM/视频/显示 fuse 解锁中，实测只有 24 SM 与 8 GiB ReBAR 能在 Windows 内保持，显示输出和 Gen3 需要系统部署的 profile/任务。

## 安装内容与文件位置

程序安装到：

```text
C:\ProgramData\CMP30HX-Unlocker\
```

包括：主程序、`Gen3Set.exe`、`GPU-Z.exe`、`config.ini`、`install.log`、`boot-task.log`、许可证，以及每次安装前的备份（含本次提取/重建的 VBIOS 镜像、显示覆盖、FWSEC 和显示 EFI；v1.7.0 起还包含旧 `config.ini` 和旧已安装程序副本，供安装失败回滚）；首次启动失败时可能出现 `auto-rollback-notice.txt`。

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
- `config.ini` 记录 VBIOS 来源（`vbios_source=nvapi` 或 `vbios_source=gpuz-file`；文件来源另有 `vbios_source_file=...`）、基础镜像和生成覆盖的 SHA-256，以及 `gen3/rebar/sm/media/display` 五项开关。v1.7.0 起还记录 `boot_rollback`、`guard_pending`、`guard_backup`、`guard_install_utc_ticks`、`guard_old_slot`、`guard_old_slot_created`、`guard_last_confirm`、`guard_rollback_time`/`guard_rollback_reason`。
- 每次安装的备份目录中包括 VBIOS 原始镜像（NVAPI 来源为 `vbios-nvapi-image.bin`，GPU-Z 文件来源为 `vbios-gpuz-image.bin`）、`vbios-option-rom.bin`、`display-override-built.rom`、`fwsec-prod.bin`、`display-efi-original.efi`、`display-efi-patched.efi` 和 `vbios-build-info.txt`；`vbios-build-info.txt` 记录 `source=` 及文件来源路径。v1.7.0 起备份还包括 `config.ini`、`tool\CMP30HX-Unlocker.exe`、`gpu-class.reg`、ESP 管理文件、任务 XML、`BootOrder.bin`/`BootNext.bin`。为保证新备份完整性，每次系统安装会多复制约 29 MB 的旧程序副本。
- 自动回滚证据：`boot-task.log` 中的 `BOOT-GUARD CONFIRMED`（首次启动成功）或 `BOOT-GUARD ROLLBACK` / `自动回滚` 记录、`auto-rollback-notice.txt`、`install.log` 中的“部署失败，正在按安装前快照自动回滚”。`boot_rollback=1` 时 `ChainBootNext` 只维持 Windows 回退，直到重新部署或卸载。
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

- U 盘启动盘/救援盘制作日志：只写入 U 盘 `Tools\usb-build.log`（v1.5.0 起不再写本机 `install.log`）；安全提示与开核检测同样在 U 盘日志中。
- 制作完成后，U 盘上的 `Tools\rescue-build-info.txt` 记录本次 VBIOS 来源（`source=nvapi` 或 `source=gpuz-file`，文件来源含路径）、FWSEC、显示 EFI 和生成选项；`USB_RESCUE_README.txt` 为使用说明。可在管理员命令行核对 U 盘 BCD：

```powershell
bcdedit /store X:\EFI\Microsoft\Boot\BCD /enum
```

## 卸载 / 备份

软件内“卸载 / 清理”按钮在当前版本（v1.7.0）中会**清除本项目的安装目录和全部系统改动**，包括：

- `C:\ProgramData\CMP30HX-Unlocker\` 整个安装目录：主程序、`Gen3Set.exe`、`GPU-Z.exe`、`config.ini`、日志、工具、许可证、每次安装的备份，以及 `conflict-backup\`；
- 本项目计划任务 `CMP30HX-ChainBootNext`、`CMP30HX-Gen3Speed`，以及旧版集成组件任务 `CMP30HX-DisplayBootNext`、`CMP30HX-PCIe-Speed`（按“清除”处理，不恢复）；
- 所有描述含 `CMP30HX` 的固件启动项（包括旧显示启动项）及 `BootOrder` 引用；v1.5.0 起还用 `bcdedit` 删除 BCD 中的对应固件应用条目，防止重启后固件重新生成这些项；下次启动回退 Windows Boot Manager；
- ESP 的 `\EFI\CMP30HX\`、`\EFI\30HX\` 整个项目目录（含其中的旧 `.bak` 备份），以及根目录载荷、marker、`tx.ini`、`chain-target.txt`、`loader.log` 和共享显示日志 `\EFI\40HX\LOGS\L*.LOG`；
- GPU 显示/RM 注册表 profile 值与 `vbios` 覆盖；
- 旧版显示安装器目录 `C:\ProgramData\cmp-display`（安装后的 `Gen3Set.exe --status` 可能在正常使用期间重新生成该目录，卸载时在任务删除后会再次清除）；
- 程序退出后的安装目录自删除；UI 会自动关闭，不再询问是否保留日志/备份。

不自动删除的内容：

- 桌面、下载目录、构建目录中的 `CMP30HX-Unlocker-AllInOne.exe`/`CMP30HX-Unlocker.exe` 副本；
- 已制作好的外置 U 盘启动盘/救援盘及其 `Tools\` 副本；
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
- v1.7.0 的环境自检是咨询性检查，不替代人工确认；BitLocker 状态仅查询并提醒，工具不会自动暂停 BitLocker/设备加密。本机未启用 BitLocker，已开启 BitLocker 的真实恢复流程未实机验证。系统模式自检会临时写入并删除一个 ESP 测试文件；U 盘模式只读检查，不写内部 ESP。
- 旧 40HX/P104 调速任务只被检测并提示，v1.7.0 不会自动暂停或删除第三方任务；请先在“冲突检测”中处理。参考工具的“自动暂停冲突任务”功能未在本版实现。
- v1.7.0 的自动回滚只覆盖**安装后的首次 Windows 握手失败**以及**安装进程内失败**。首次启动已进入 Windows 之后的 Code 43、花屏、掉卡、驱动故障或后续某次启动失败不会被这套逻辑自动修复；它不是完整系统备份，也不备份/恢复用户文件。启动回滚本身是 best-effort：若注册表导入、任务删除或启动变量恢复失败，会记录在 `boot-task.log`，可能需要“卸载 / 清理”或人工排查。
- 安装失败事务回滚不会删除安装目录内的日志、VBIOS 构建产物和备份；若回滚过程再次遇到权限/安全软件/磁盘错误，会保留失败记录并提示手工清理。回滚不保证还原第三方程序在安装期间同时做出的并发修改。
- v1.7.0 起所有 VBIOS 输入都会先验证三段校验和，因此 v1.6.0 及更早版本可能接受的损坏/跳字节镜像会被拒绝；任意大小芯片 dump 的自动扫描要求 30HX Option ROM 位于 512 B 对齐位置并通过 PCI ID 与三段校验和。该路径仅在已知 `.21/.2e` 镜像上验证，其他布局仍属实验性支持。
- 不再限制 VBIOS 版本号，但显示补丁针对 30HX TU116 Option ROM 布局；目前仅 `90.16.58.00.21` 经实机验证。其他版本/板型可能因 PADCTL/表偏移/FWSEC 元数据不匹配而中止。
- 原厂 NVAPI 运行镜像链长度可能短于 327,168 B（本机为 326,656 B）；v1.1.1 会自动补齐末尾 0xFF 填充，但仍要求镜像至少覆盖补丁和校验块（≥0x4E000 B）。
- 默认 NVAPI 来源要求驱动提供 `NvAPI_GPU_GetVbiosImage`；缺少该接口的旧驱动无法自动读取 VBIOS，可改用 GPU-Z 文件来源。文件来源仍需要可用驱动来识别显卡和完成其他部署步骤。
- 自动读取的是“正在运行”的 VBIOS 镜像；若卡上已有覆盖，读到的是覆盖而不是原厂 SPI 镜像。
- GPU-Z 2.69 没有可用的自动保存 BIOS 命令行，v1.6.0 起只能启动 GPU-Z 并由用户手动点击 Save BIOS；工具不会自动点击界面、自动选择显卡，也不会验证保存的文件确实来自 CMP 30HX（仅校验文件内容结构）。校验失败不会切换来源，但结构合法的其他卡镜像可能在后续元数据检查中被拒绝。
- “运行内置 GPU-Z 提取...”把内嵌 GPU-Z 释放到 `%TEMP%\CMP30HX-Unlocker-GPUZ\`，不会自动删除该目录；GPU-Z 自身可能在该目录写入设置文件。若临时目录受权限/安全策略限制而无法创建或写入，启动会报错；请以管理员身份运行并检查 `%TEMP%`。
- GPU-Z 导出的文件与 NVAPI 一样是当前运行镜像；本版没有实现从 SPI 读取原厂 VBIOS，也没有自动保存/自动刷写功能。GPU-Z 的界面、许可条款和其自身行为不受本项目控制。
- DVI 输出、双 30HX、其他主板/BIOS 组合未完整验证。
- `nvidia-smi` 在部分驱动/本卡上对 PCIe 当前代显示不准确；请以 RM 状态/日志和 EFI 日志为准。
- 显示 EFI 的 FWSEC 元数据/长度不兼容时无法自动重建为可用的新 FWSEC 映像。
- 显示 EFI 的功能开关依赖 `\EFI\30HX\FEATURES.CFG`；旧版 v1.3.0 及更早的显示 EFI 不识别该文件，需重新部署 v1.4.0 才能使用可选开关。
- 本版对 24SM/视频开关的验证使用实机重启、CUDA SM 数、NVIDIA fuse 寄存器读取和旧 EFI/显示 EFI 日志；未进行实体播放器中的 NVDEC/NVENC 编解码负载测试。
- U 盘启动模式只支持有盘符的可移动磁盘；已在本机一个实体 16 GB U 盘上完成 UEFI 启动，其他 U 盘/主板固件、BitLocker 场景仍需自行验证。使用前请先在同一台机器的 BIOS 启动菜单确认能选择该 U 盘。
- 纯 U 盘模式只提供启动阶段解锁：Windows 内实测 24 SM 与 8 GiB ReBAR 可保持，但**显示输出与 Gen3 不生效**（需要系统部署写入的显示 VBIOS/显示/RM profile 与 Gen3 任务）；NVDEC/NVENC 仅验证启动阶段 fuse 日志，未做实际编解码负载。
- U 盘启动模式不会移除本机已有的系统部署，因此本机已安装时拔掉 U 盘不会恢复默认；需要恢复默认时先执行“卸载 / 清理”并重启。U 盘显示 EFI 使用独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`；旧版 v1.2–v1.4 制作的 U 盘请用 v1.5.0 重新制作，避免与内部链冲突。
- U 盘启动盘使用 `bcdboot /s` 写入 Windows Boot Manager/BCD，不添加固件启动项；它不会修复损坏的 Windows 系统分区，也不会自动重写内部 ESP 或注册表中的显示覆盖。
- 冲突检测只覆盖已知/常见位置和命名（见上文表格），不是完整的系统取证扫描；任意自定义目录、改名的工具、其他 P104/40HX 变体或纯注册表策略可能不会被发现。程序目录只会在常见用户/Program Files/ProgramData 路径及有限深度内按已知标记文件搜索。
- 40HX 清除不会自动清理其显卡级显示注册表 profile、Windows 快速启动/ASPM 设置或其他 OEM/第三方调整；需要彻底移除 40HX 解锁时仍应参考原工具。P104Unlock 的 `.state` 文件注明用于恢复，清除前请确认无需保留人工恢复数据。
- 冲突组件清除为整组件操作，不提供逐文件选择；清除程序目录/状态目录会先备份但会删除原目录，运行中的程序需要先关闭。还原服务只恢复注册表登记，不会自动启动服务；还原可能覆盖清理后新建的同名项，仅当前机器有效。
- 卸载不会自动删除桌面、下载/构建目录或外置 U 盘的副本；也不会恢复本项目安装前被覆盖的第三方旧配置（例如旧版显示安装器自己的状态）。旧版 `CMP30HX` 任务按清除处理。需要保留 40HX/P104/旧版显示工具自身数据时，请在卸载前备份。
- 卸载自删除依赖一个离线的 PowerShell 辅助进程在程序退出后删除安装目录；如果辅助进程无法启动，程序会报错并避免继续自删除；如果进程已启动但随后因安全软件/组策略无法完成删除，安装目录可能残留。
- v1.4.1 的开核前检测是只读软件检查：优先读取 CUDA 报告的当前 SM 数，并辅以最近 EFI 日志中的 `sms=`/`tpc=`/`TPC-UNLOCK` 记录；它**不是**对芯片物理熔丝的直接测量，也无法在所有情况下证明“该卡从未有屏蔽核心”。日志不可读、从未运行过本工具或已被其他工具开核时，检测结论会明确标注不确定性。
- 开核损毁警告和接口清洁警告是**咨询性安全提示**，不能替代供电/散热检查、断电清洁和硬件自检；本版没有进行真实的硬件损坏试验。命令行 `--install-silent` 只把检测和警告写入日志，不弹出交互确认，使用者必须自行确认风险。
- 本机测试期间，4K160 显示输出在部分**热重启**后曾出现短暂画面异常，冷启动和最终全开状态正常；该问题未纳入 v1.4.1/v1.5.0/v1.6.0/v1.7.0 的修复范围。若遇到显示异常，请先完全关机断电并检查接口后再开机，必要时使用核显或第二显卡。
- v1.6.0 与 v1.7.0 的 GPU-Z 文件来源系统部署和 VHD U 盘构建已验证，但测试时实体 U 盘已拔除，未重新进行 v1.6.0/v1.7.0 的实体 U 盘构建/启动验证；此前 v1.5.0 的实体 16 GB U 盘启动验证仍然有效。文件来源 U 盘的实体启动仍受 v1.5.0 相同限制（纯 U 盘只保持 24 SM/8 GiB ReBAR，显示与 Gen3 需系统部署）。
- 卸载时 `bcdedit` 清理只匹配描述中含 `CMP30HX` 的项目条目；如果固件/其他工具自行创建了不同名称的条目或重新枚举 U 盘启动项，本工具不会删除它们。U 盘插入时固件可能自动生成一个 `UEFI: Generic STORAGE DEVICE ...` 启动项，不属于本项目写入。

## 从源码构建

仓库自带构建所需资源。要求 Windows 10/11 x64、.NET Framework 4.x（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）和 Windows PowerShell。

```powershell
git clone https://github.com/ioifly/CMP30HX-AllInOne-Unlocker.git
cd CMP30HX-AllInOne-Unlocker
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

构建输出为 x64 单文件：`dist\CMP30HX-Unlocker-AllInOne.exe`。构建脚本会把 `assets\` 打包成 `CMP30HX.assets.zip` 并嵌入 exe；固定的 `display-override.rom` 已移除，显示覆盖在安装时或 U 盘构建时由当前显卡的 VBIOS（NVAPI 或选中的 GPU-Z 导出文件）生成。v1.4.0 的带功能开关显示 EFI 由 `third_party/cmp30hx-display-unlock/efi/` 中的两个源码补丁重建；v1.5.0 的 U 盘模式不新增二进制资产，只是把 U 盘显示 EFI 写到独占路径 `\EFI\CMP30HX-USB\BOOTX64.EFI`（`AppPaths.UsbDisplayEfiPath`），并新增 `--usb-build-silent`。v1.6.0 也不新增二进制资产：`src/GpuZTool.cs` 从已内嵌的 `assets/tools/GPU-Z.exe` 释放到临时目录，`src/VbiosSource.cs` 统一 NVAPI/文件输入；新增 `--vbios-file`。v1.7.0 仍不新增二进制资产：新增 `src/EnvCheck.cs`、`src/EnvCheckDialog.cs`、`src/BootGuardState.cs`、`src/RollbackTools.cs`，并加入环境自检、预设、安装失败事务回滚和首次启动失败保护；没有复制参考工具的 C# 源码或 `efi_dp_gen3.efi`/`efi_flr.efi`/`efi_guard.efi`/`stock_2e.rom`。重建步骤、Rust 版本和功能开关协议见 [docs/BUILDING.md](docs/BUILDING.md) 与 [显示 EFI 构建说明](https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/third_party/cmp30hx-display-unlock/efi/README.md)。

详细构建说明见 [docs/BUILDING.md](docs/BUILDING.md)。

## 仓库结构

```text
src/                         C# WinForms 源码（含 NvApi.cs / VbiosSource.cs / GpuZTool.cs / EnvCheck.cs / EnvCheckDialog.cs / BootGuardState.cs / RollbackTools.cs / SmCheck.cs / SafetyWarnings.cs / VbiosTools.cs / UsbRescue.cs / UsbRescueDialog.cs / ConflictScanner.cs / ConflictCleaner.cs / ConflictDialog.cs）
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

**v1.7.0 安全设计参考（未复制/未再分发）**：社区用户提供的 `CMP30HX-UnlockTool-v2-SafeFix.exe`（大大怪目录中显示为“30hx全面解锁软件”v2.1.0）用于对比安全流程。参考工具本身没有数字签名，也未提供随附 LICENSE/源码；本项目只借鉴其“环境自检、推荐不开核稳定模式、启动失败自动回滚、安装事务回滚”的产品思路，并用现有 GPL/第三方许可资产独立实现。没有复制其反编译 C# 代码，也没有把其 `efi_dp_gen3.efi`、`efi_flr.efi`、`efi_guard.efi`、`stock_2e.rom` 加入仓库或发布包。其新的单 EFI/FLR 解锁架构是否稳定仍需独立验证，本版刻意保留经过本机多次实机验证的既有旧 EFI + 显示 EFI 链。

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

v1.4.1 adds **pre-unlock safety checks and hardware warnings** without changing any EFI, VBIOS or firmware asset. When 24 SM is selected, the GUI first performs a read-only masked-core check through the installed CUDA driver (`System32\nvcuda.dll`, no CUDA Toolkit required) for the current SM count, plus the latest EFI logs (`sms=`, `FUSE_FEATURES ... tpc=`, and the `TPC-UNLOCK` disabled-TPC mask in `loader.log`). It reports 22 SMs as masked/unavailable cores, reports 24 SMs with a recorded mask as already unlocked, and explicitly states uncertainty when the logs are unreadable or no mask is recorded; it is not a direct physical fuse measurement. A warning dialog about potential GPU damage (power/thermal/current stress, instability, artifacts, driver issues and warranty) then requires confirmation. When DP/DVI display output is selected, a separate dialog requires confirming that the PC has been fully powered off and the monitor/30HX DP/DVI ports and both cable plugs cleaned of dust, metal debris or bent pins, because conductive debris can short pins and burn the GPU or monitor. Both dialogs default to **No** and cancel the install/USB build; the same checks run before the GUI install and USB rescue creation, and their results are written to the installer log. `--install-silent` logs the check and warnings but shows no interactive prompt. Real-hardware tests on 2026-12-31 verified the detection at 24 SMs with `GPC0 mask=0x1` (2 SMs), all six detection-message branches, the warning dialogs' default-No focus and screenshots, and a final cold boot with 24 SMs, 8 GiB BAR1, Gen3 x16 and dual-display 4K160. No physical hardware-damage test was performed. Separately, a transient post-warm-reboot 4K160 display anomaly observed on the test machine remains unresolved and is outside this release's scope.

v1.5.0 adds a **USB boot deployment mode** to the one-click deployment flow. The GUI now has a deployment-mode choice: install to the local system, or `U盘启动` (write the USB only, do not modify the system). USB mode formats a selected removable drive as FAT32 and writes the legacy/display EFI chain, the current-VBIOS-rebuilt display EFI, the feature file and a `bcdboot /s` Windows Boot Manager/BCD. It does **not** write the internal ESP, GPU registry profile/`vbios`, scheduled tasks, firmware `BootOrder`/`BootNext`, or `C:\ProgramData\CMP30HX-Unlocker`; build logs and safety warnings go to `Tools\usb-build.log` on the USB. The USB display EFI uses the exclusive path `\EFI\CMP30HX-USB\BOOTX64.EFI`, while the internal deployment keeps `\EFI\30HX\BOOTX64.EFI`, because the legacy EFI's `chain-target.txt` pin scans every volume and an inserted USB would otherwise hijack the internal boot chain. Verified on a physical 16 GB USB drive: the build leaves the system snapshot unchanged; pure USB boot enters Windows with 24 SMs and 8 GiB BAR1 while display output remains `Disabled/No` and Gen3 does not become active (both require the Windows profile/tasks); a normal reboot without selecting the USB returns to the stock 22 SMs, 64 MiB BAR1 and display-off state; and with a final all-on system deployment plus the USB inserted, the internal ESP chain still runs (USB logs unchanged, active BCD Q:, 24 SMs, display enabled, 8 GiB BAR1, Gen3 x16). The uninstaller now also removes the firmware BCD application entries via `bcdedit`, so a `CMP30HX Unlock` entry is not restored after reboot. `--usb-build-silent <drive> [gen3=1,rebar=1,sm=1,media=1,display=1]` is available for scripted USB builds. No EFI, VBIOS or firmware assets changed. The previously observed transient post-warm-reboot 4K160 display anomaly remains outside this release's scope.

v1.6.0 adds **built-in GPU-Z VBIOS export as an alternative VBIOS source**. The default remains the running image read through NVAPI. The new `VBIOS 提取方案` group can instead launch the embedded, unmodified GPU-Z 2.69.0 (extracted on demand to `%TEMP%\CMP30HX-Unlocker-GPUZ\GPU-Z.exe`, even when no system deployment exists) and use a `.rom/.bin` file the user saves manually in GPU-Z. GPU-Z 2.69 has no working automatic BIOS-save command line (`/save`, `-savebios`, `/savebios` and `-save` produced no file; only `-log` worked), so the tool does not automate the GPU-Z UI. The selected file is validated before switching sources: 327,168 B Option ROM, 1,047,040 B full dump, or a 0x4E000–0x4FE00 B running-image chain with trailing 0xFF padding; vendor/device `10DE:2189`; all 25 PADCTL sites and layout; and extractable 40,432 B FWSEC with display-EFI-compatible metadata. System installation and USB builds both consume the same `VbiosSource` abstraction and rebuild the display override/FWSEC display EFI through the unchanged pipeline. `--vbios-file <path>` (or `--vbios-file=<path>`) was added to both `--install-silent` and `--usb-build-silent`. Source-specific records: `vbios-gpuz-image.bin` in install backups, `vbios_source=gpuz-file` / `vbios_source_file=...` in `config.ini`, and `source=gpuz-file` in the USB `rescue-build-info.txt`. No new binary assets, EFI/VBIOS firmware payloads or boot-flow changes were introduced. On the test machine both the 327,168 B Option ROM and the 1,047,040 B full dump passed validation and produced the same display override (`585ecb87...`); a system deployment from the file source and a USB build on a temporary VHD both passed. The physical USB was absent for this release, so no fresh physical USB build/boot was performed; the v1.5.0 physical USB results remain valid. The final installed state was restored to the default NVAPI source with v1.6.0 all-on and re-verified after reboot (24 SMs, display enabled, 8 GiB BAR1, Gen3 x16).

v1.7.0 is a **safety-hardening release** informed by the design of a community SafeFix utility (its decompiled C# and its new EFI/ROM resources were studied for ideas only; no code or binary assets were copied into this project). The GUI gains an `环境自检` button and an automatic preflight for installs/USB builds: administrator rights, UEFI boot, Secure Boot, CMP 30HX presence, BitLocker status, enabled old 40HX/P104 tasks, and (system mode only) a real ESP write/read/delete test of a unique temporary file. USB mode performs the read-only checks and deliberately does not test/write the internal ESP. `稳定预设（不开核）` and `全功能预设（开核）` buttons switch between display+Gen3+ReBAR-only and all five features; the existing all-on default is retained. System installs are now transactional: a pre-write backup (registry export, ESP files, task XML, BootOrder/BootNext, old config and old installed exe) is used to restore the pre-install state if any later step fails; logs/backups are retained. In addition, the first boot after installation is protected by `guard_pending`: `ChainBootNext` only confirms it when the latest display-EFI log was produced after installation and contains `HANDOFF_READY`; otherwise it restores the GPU display/RM registry snapshot, removes CMP30HX entries from `BootOrder`, sets `BootNext` to Windows Boot Manager, disables the Gen3 task, sets `boot_rollback=1`, writes `boot-task.log`/`auto-rollback-notice.txt`, and the GUI shows a one-time notice and red rollback status. The VBIOS validator now checks the three sum8 blocks for every normalized input and can locate a valid 327,168 B 30HX Option ROM at any 512-byte-aligned offset in a larger chip dump; corrupt ROMs are rejected. The silent CLI paths run the same environment checks before any writes. No EFI, firmware payload, VBIOS patch algorithm or USB layout was changed. On the real 30HX the environment check (including real ESP write/delete), normal first-boot guard confirmation, simulated first-boot rollback (registry/BootOrder/BootNext/task/notice), injected mid-install failure with a before/after snapshot showing no differences, checksum/dump scan probes, the updated UI and a temporary-VHD USB build all passed; the final installed v1.7.0 was reboot-verified with guard confirmed, 24 SMs, display enabled, 8 GiB BAR1 and Gen3 x16. No physical USB was present for a v1.7.0 physical build/boot. The rollback only covers the first post-install Windows handoff and in-process install failures; it is not a general backup or a runtime Code-43 healer, and conflicting old tasks are warned about but not auto-paused.

## Changelog

- **v1.7.0** — added environment preflight (UEFI/Secure Boot/BitLocker/GPU/admin/old tasks plus real ESP write-read-delete in system mode, read-only in USB mode), stable/full feature presets, transactional install rollback (registry, ESP, tasks, BootOrder/BootNext, config, installed tool), first-boot guard with automatic registry/BootOrder boot fallback and GUI notice, and VBIOS three-block checksum validation plus 512-byte-aligned arbitrary-dump scanning. CLI preflight added. No EFI/VBIOS firmware assets changed. Verified environment check, guard success, simulated guard failure rollback, injected install failure with identical before/after snapshots, VBIOS probes, UI captures and a temporary-VHD USB build; final reboot verified v1.7.0 all-on with guard confirmed. No physical USB was available; runtime Code-43 healing and automatic conflict-task pausing were not implemented.
- **v1.6.0** — added built-in GPU-Z VBIOS export as an optional source alongside the default NVAPI running image; added the `VBIOS 提取方案` GUI group, on-demand GPU-Z extraction to `%TEMP%`, `.rom/.bin` file validation (length/layout, `10DE:2189`, PADCTL, FWSEC) and source selection for both system install and USB builds; added `--vbios-file` for the two silent modes; recorded `vbios_source=gpuz-file`/`vbios_source_file` and `vbios-gpuz-image.bin`, and `source=gpuz-file` in USB build info. GPU-Z 2.69 has no usable automatic save command, so the final export is a manual GPU-Z Save BIOS step. Verified both input formats, system deployment from a file source, a temporary-VHD USB build from a file source, and a final reboot with v1.6.0 all-on/default NVAPI. No physical USB was present for a new physical build/boot; no EFI/VBIOS firmware assets changed.
- **v1.5.0** — added the USB boot deployment mode to one-click deployment (USB-only writes with no internal ESP/registry/tasks/firmware-entry/ProgramData changes; logs only on the USB), moved the USB display EFI to the exclusive `\EFI\CMP30HX-USB\BOOTX64.EFI` path to stop USB insertion from hijacking the internal boot chain, added `--usb-build-silent`, and added `bcdedit`-based cleanup of project firmware BCD entries to uninstall. A physical 16 GB USB test verified zero system changes, pure USB boot (24 SM / 8 GiB BAR1; display/Gen3 need the system profile and do not work in pure USB mode), a normal reboot back to stock defaults, and coexistence with an all-on internal deployment. No EFI/VBIOS/firmware assets changed. The warm-reboot 4K160 display anomaly remains unresolved and outside this release.
- **v1.4.1** — added pre-unlock masked-core detection (CUDA current SM count + EFI/loader log TPC masks), a GPU damage-risk warning, and a mandatory DP/DVI connector cleaning warning about conductive debris shorting pins and burning the GPU/monitor. Both confirmations default to No, run before GUI install and USB rescue writes, and are logged; silent installs log but do not prompt. No EFI/VBIOS/firmware assets or boot tasks changed. Verified on the real 30HX: 24 SM / `GPC0 mask=0x1`, six detection text branches, UI captures, final cold boot with all features on (24 SM, 8 GiB BAR1, Gen3 x16, 4K160) and no temporary tasks. No hardware-damage experiment was performed; detection is advisory software inspection, not a physical fuse read. The observed warm-reboot 4K160 display anomaly remains outside this release's scope.
- **v1.4.0** — made 24 SM (TPC), NVDEC/NVENC and DP/DVI display output independently optional. Rebuilt the display EFI with runtime feature switches read from `\EFI\30HX\FEATURES.CFG`, synchronized with the legacy TPC/media markers; display-off skips the display stage and omits the display VBIOS/display-only RM profile while retaining CPU-RM/GSP-off and Gen3 settings. UI checkboxes now load the deployed selection; USB rescue stages include the feature file. Verified on the real 30HX with reboot tests for SM/video-off, display-off and all-on modes; final EFI/configuration is all-on. No physical USB boot or media-playback test.
- **v1.3.0** — added 40HX/P104 unlock-software residue/conflict detection and component-level backup/clear/restore; rewrote uninstall to remove all project files, tasks, CMP30HX firmware entries, ESP files/logs, GPU profile/`vbios`, and the legacy `cmp-display` directory, then self-delete the installation directory. Validated with synthetic detection fixtures, cleanup/restore tests for files/directories/registry values/tasks/services/UEFI entries/ESP/40HX boot fallback, and full uninstall/reinstall cycles, then reinstalled v1.3.0. No physical 40HX/P104 hardware was available; final install was not reboot-verified.
- **v1.2.0** — added the USB boot/rescue builder: formats a selected removable USB drive, builds the current VBIOS display EFI and legacy EFI chain, writes Windows Boot Manager/BCD with `bcdboot /s`, and includes a tool copy for repairs. No firmware boot entries are added; tested on a temporary VHD, not yet on physical USB hardware. Post-install reboot of v1.1.1 was verified.
- **v1.1.1** — fixed v1.1.0 failure on stock NVAPI VBIOS image chains shorter than 327,168 B: pads missing trailing 0xFF bytes (real stock 326,656 B → 327,168 B); verified on actual stock VBIOS selftest, install and post-install reboot.
- **v1.1.0** — removed the fixed VBIOS version check and bundled `display-override.rom`; reads the running VBIOS via `NvAPI_GPU_GetVbiosImage`, rebuilds the display override and patches the display EFI's FWSEC at install time; dynamic selftest CLI.
- **v1.0.1** — removed driver-version checks/warnings and related documentation requirements; re-tested install and SYSTEM boot tasks.
- **v1.0.0** — initial all-in-one build with the legacy unlocker EFI, display unlock EFI, Gen3 task, ReBAR/24SM/video, one-click GUI, backup/rollback and verification.
