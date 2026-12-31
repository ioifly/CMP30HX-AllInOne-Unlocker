# CMP 30HX All-in-One Unlocker v1.4.1

v1.4.1 为 **24 SM 开核** 和 **DP/DVI 显示输出解锁** 增加了解锁前安全检测与警告：

- 开核前只读检测当前核心是否被屏蔽（CUDA SM 数 + EFI 屏蔽掩码日志），并弹出显卡损毁风险警告；
- 显示输出解锁前弹出接口清洁警告：显示器与 30HX 的 DP/DVI 接口及线缆中的灰尘、金属碎屑、弯针等导电异物可能导致引脚短路，烧毁显卡或显示器。

本版**未改动任何 EFI、固件载荷、VBIOS 覆盖逻辑或启动任务**；只改动主程序 C# 源码、界面、构建版本号和文档。原 v1.4.0 的五项功能开关和其他功能保持不变。

## 新增与改动

### 1. 开核前核心屏蔽检测

勾选“24 SM 开核”后，在 GUI 安装部署或制作 U 盘救援盘之前，程序执行以下只读检测：

1. 通过 Windows 自带的 NVIDIA CUDA 驱动接口（`C:\Windows\System32\nvcuda.dll`，无需安装 CUDA Toolkit、不需要 Python）读取当前可用 SM 数；目标为 24 SM，读到 22 SM 表示有 2 个 SM 被屏蔽/不可用。
2. 读取最近显示 EFI 日志（`\EFI\40HX\LOGS\L*.LOG`）中的 `sms=`、`FUSE_FEATURES ... tpc=`，以及 ESP 根目录 `loader.log` 中的 `TPC-UNLOCK` 屏蔽掩码记录。
3. 在对话框中显示“当前 CUDA 可用 SM 数 / 检测结论 / 最近 EFI 屏蔽记录”，并把同一结果写入安装日志。

检测结论覆盖以下情况：

- **不足 24 SM（如 22 SM）**：报告检测到被屏蔽/不可用的 SM 数量；开核由 EFI 按实际屏蔽情况执行。
- **24 SM 且日志有屏蔽掩码**：说明该卡存在屏蔽核心，当前处于开核状态；显示掩码，例如本机为 `GPC0 mask=0x1（1 个 TPC，2 个 SM）`。
- **24 SM 但日志不可读/没有开核记录**：明确提示无法确认原本是否还有可解锁核心，不给出“没有屏蔽核心”的错误结论。
- **CUDA 查询失败**：回退到 EFI 日志中的 `sms=`；两者都失败时报告检测失败。

![开核前核心屏蔽检测与显卡损毁风险警告](images/sm-warning.png)

> 检测是只读软件检查，不是对芯片物理熔丝的直接测量；它依赖当前驱动、CUDA 和 ESP 日志的可用性。

### 2. 开核显卡损毁风险警告

检测结果下方显示强警告：开核会让原本屏蔽的核心参与工作，可能增加供电/电流与散热压力，导致不稳定、花屏、驱动异常，甚至损坏显卡；同时提示保修风险。只有确认“是”才会继续安装/制作。

### 3. 显示输出解锁前接口清洁警告

勾选“DP / DVI 显示输出解锁”时，在写入系统或格式化 U 盘前弹出独立确认：

- 先**完全关机、拔掉电源**，清洁显示器与 30HX 显卡的 DP/DVI 接口，以及线缆两端的插头；
- 灰尘、金属碎屑、弯针、氧化碎屑等导电异物可能造成引脚短路，**烧毁显卡或显示器**；
- 只能使用干燥压缩空气或无绒布清洁，禁止用金属工具伸入接口；接口弯针、破损或异物无法清除时不要启用显示输出解锁。

![显示输出解锁前接口清洁警告](images/display-warning.png)

安装完成提示和 U 盘制作完成提示都会提醒：在下次开机/使用该 U 盘前先关机断电清洁并检查接口。

### 4. 界面与行为

- 主界面“解锁功能”旁新增常驻红色警告：“警告：开核可能损毁显卡；显示解锁前必须断电清洁接口，异物短路可能烧毁显卡。”
- 两个确认框均为“是/否”，**默认按钮是“否(N)”**；选择“否”或关闭对话框会取消本次安装/U 盘制作，不写入任何文件。
- 确认与取消都会写入界面日志；检测结果、风险警告也会写入 `C:\ProgramData\CMP30HX-Unlocker\install.log`。
- `--install-silent` 仍执行检测并把检测结果、两条警告写入安装日志，但不会显示交互确认框，使用者需自行确认风险。
- 重新部署和 U 盘救援共用同一套检测/确认逻辑；不会在确认之前开始格式化 U 盘或写入系统。

### 5. 版本

- `AppVersion` / `AssemblyVersion` / `FileVersion` / 清单版本更新为 `1.4.1` / `1.4.1.0`；`config.ini` 记录 `version=1.4.1`。
- 新增源文件：`src/SmCheck.cs`（只读 SM/TPC 检测）、`src/SafetyWarnings.cs`（检测结果与两类警告文案）。

## 验证摘要

在 ASUS CMP 30HX（VBIOS `90.16.58.00.21`，驱动 621.72，Secure Boot 关闭，Intel 核显副屏）上完成：

- **真实检测（管理员）**：CUDA SM=24、EFI 日志 SM=24、`tpcUnlockActive=true`、屏蔽掩码 `GPC0 mask=0x1`（1 个 TPC，2 个 SM）。
- **非管理员回退**：CUDA 仍读到 24 SM；ESP 日志不可读时结论明确提示“无法确认是否已启用 TPC 开核”，不会误报无屏蔽核心。
- **结论文案分支**：22 SM 被屏蔽、24 SM 已开核、24 SM 日志不可读、24 SM 未启用开核、CUDA 失败回退 EFI、两者都失败共 6 种情况测试通过。
- **界面**：使用同一源码编译的测试程序启动真实主窗口，截取全开主界面、两个警告框和可取消选项界面；确认两个确认框默认焦点为“否(N)”，界面日志记录了检测结果和两次确认结果。测试未点击继续安装。
- **安装日志**：最终 `--install-silent` 安装的 `install.log` 记录了开核检测结果、开核风险警告、显示接口清洁警告与全开部署完成。
- **最终冷启动**：v1.4.1 安装后完全关机再开机，CUDA **24 SM**、BAR1 **8192 MiB**、30HX **3840×2160@160Hz**（与核显双屏）、Gen3 **x16**；计划任务只有 `CMP30HX-ChainBootNext` 和 `CMP30HX-Gen3Speed`（Ready/SYSTEM），没有 `TEMP-*` 临时任务；`FEATURES.CFG` 为 `TPC=1 MEDIA=1 DISPLAY=1`，四个旧 marker 全为 1，最新 EFI 日志为 `sms=24`、`tpc=true media=true display=true`、`FUSE_DISPLAY_V2 READY`。
- 未做真实硬件损坏试验；警告为咨询性安全提示。
- **已知问题**：测试机 4K160 显示输出在部分热重启后曾出现短暂画面异常，冷启动正常；该问题未纳入本版修复范围。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,253,632 B，`FileVersion 1.4.1.0`
- SHA-256 `F24A7A7C399EE0AA48141BC9D3B8CCAD12E3E7920E95E2ADD0206767D61D22A0`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`（全开主界面）、`options.png`（可取消选项示例）、`sm-warning.png`（开核检测/损毁警告）、`display-warning.png`（接口清洁警告）、`conflict.png`（冲突检测）
- 显示 EFI 与 v1.4.0 相同：549,376 B，SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`，未随本版改动。

## 注意事项

- 开核前检测依赖 NVIDIA 驱动提供的 `nvcuda.dll` 和可读的 ESP 日志；无法读取时会明确提示不确定性，不会阻止你自行决定是否继续。
- 显示输出解锁在下次启动时生效；请先完全关机、断开电源并检查清洁接口后再开机。若接口有弯针、破损或无法清除的异物，请勿启用显示输出解锁。
- 命令行静默安装不会弹出确认框，只会记录警告；请仅在已阅读并接受风险时使用。
- 本工具不刷写 VBIOS/SPI、不写 OTP；显示覆盖和注册表配置都是可删除的启动/驱动配置。
- 详细限制见 README、`docs/VERIFICATION.md` 和 `docs/ARCHITECTURE.md`。

## 引用项目

完整项目清单和许可见：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
