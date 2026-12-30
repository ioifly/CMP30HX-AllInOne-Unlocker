# CMP 30HX All-in-One Unlocker v1.4.0

v1.4.0 将 **24 SM 开核（TPC 动态）**、**NVDEC/NVENC 视频编解码** 和 **DP/DVI 显示输出解锁** 改为可独立取消。五项功能（连同 Gen3/ReBAR）现在都可以在 GUI 中勾选，不再由显示 EFI 强制开启。

## 新增与改动

### 三个功能开关

- 主界面“解锁功能”区现在有五个普通复选框：PCIe Gen3、8 GiB ReBAR、24 SM 开核、NVDEC/NVENC、DP/DVI 显示输出；默认全部勾选。
- 启动时从 `C:\ProgramData\CMP30HX-Unlocker\config.ini` 读取上次部署的勾选状态；取消勾选后需要点击“重新部署 / 修复”并重启才生效。
- 关闭“显示输出解锁”时，安装器会：
  - 让显示 EFI 跳过 TU116 显示阶段；
  - 跳过写入 `vbios` 覆盖；
  - 清除显示专用 RM 注册表键值；
  - 保留 `EnableGpuFirmware=0`、`RmDisableGspLoad=1`、`RMPcieLinkSpeed=5`（按 Gen3 开关）及其它解锁功能需要的驱动模式。
- 关闭显示输出后，30HX 不再点亮显示器；必须使用核显或第二张显卡。安装和 U 盘救援前界面都会警告。
- 关闭 24 SM 后旧 EFI 不再写 TPC marker，显示 EFI 也跳过 TPC 解锁，GPU 恢复原厂 SM 数（本机 22 SM）。
- 关闭视频编解码后旧 EFI 不再写 media marker，显示 EFI 不解除 NVDEC/NVENC 融合寄存器屏蔽。
- 显示 EFI 增加运行时功能开关，从 `\EFI\30HX\FEATURES.CFG` 读取 `TPC`、`MEDIA`、`DISPLAY`：

```text
CMP30HX_FEATURES_V1
TPC=1
MEDIA=1
DISPLAY=1
```

  - 文件缺失时三项全部启用，兼容旧启动链；
  - 该文件由安装器和 U 盘救援盘构建器写入；
  - 旧 EFI 的 `tu116-tpc-unlock.txt`/`tu116-media.txt` 与开关保持同步。

### 显示 EFI 与安装细节

- 显示 EFI 从源码重建（Rust 1.101.0 + `cmpunlocker-30hx-display.patch` + 新增的 `cmpunlocker-30hx-features.patch`），发布包中的显示 EFI 为 549,376 B，SHA-256 `9C40756DC0F438AD2BD52553C3A5A80C0B272546D48C758BFC63EDACC20923E3`。
- 显示 EFI 的基准 FWSEC 现在按前缀 + SHA-256 动态定位（本构建位于 `0x6B2F0`），不再依赖 `0x68B40` 固定偏移。
- GUI 显示输出关闭提示、U 盘救援确认和 `USB_RESCUE_README.txt` 都说明需要核显/第二显卡。
- 冲突检测、清除/还原、完整卸载和旧版显示安装器清理逻辑保持 v1.3.0 行为。

## 验证摘要

在 ASUS CMP 30HX（VBIOS `90.16.58.00.21`，驱动 621.72，Secure Boot 关闭，Intel 核显副屏）上完成：

- **显示开、24 SM/视频关**：重启后显示 `Enabled / Attached`，CUDA 报告 **22 SM**；EFI 日志为 `CMPUNLOCKER-FEATURES: tpc=false media=false display=true`、`tpc_unlk=0 sms=22`、`ndec_opt=00000007 nvenc_opt=00000003 video_opt=0000000a`、`FUSE_DISPLAY_V2 READY ... sms=22`。
- **显示关、24 SM/视频开**：重启后 `Display Active=Disabled`、`Display Attached=No`，Windows 由核显显示；CUDA 报告 **24 SM**；EFI 日志 `tpc=true media=true display=false`、`ndec_opt=0 nvenc_opt=0 video_opt=0`，没有显示阶段；注册表保留 CPU-RM/GSP-off 与 Gen3 设置；Gen3 任务重试后达到 Gen3 x16，ReBAR 保持 8 GiB。
- **最终全开**：重启后双屏正常，CUDA **24 SM**，EFI 日志三项均 `true`、`ndec_opt=0`、`FUSE_DISPLAY_V2 READY devid=2189 sms=24`，Gen3 x16、BAR1 8192 MiB；两个启动任务 Ready。
- `--vbios-selftest` 在原厂 326,656 B 运行镜像路径上通过：补齐 327,168 B、生成 `585ecb87...` 显示覆盖，FWSEC 元数据匹配，显示 EFI FWSEC 动态定位/补丁通过。
- U 盘救援盘暂存测试：以 Gen3/ReBAR 开、24 SM 关、视频开、显示关构建成功，生成 `\EFI\30HX\FEATURES.CFG` 和对应说明；未使用实体 U 盘。
- 未实测：实体 U 盘的 UEFI 启动、实际播放器 NVDEC/NVENC 编解码负载、DVI、双 30HX、其他 VBIOS/主板。测试详情见仓库 `docs/VERIFICATION.md`。

最终 EFI/配置以全开模式完成重启验证。之后安装副本更新为最终发布 UI 构建（`B7CAE...`，相对已验证引导仅界面提示文字变化），未再重启。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — 29,242,368 B
- SHA-256 `B7CAE7B19B910D3939CDB4D504DB4C70EF7828ADC43C6AF81C53A4093C7D10D7`
- `SHA256SUMS.txt`
- 截图：`screenshot.png`（全开）、`options.png`（三个功能未勾选示例）、`conflict.png`

## 注意事项

- 关闭显示输出后必须改用核显或第二显卡；需要时可重新勾选“DP / DVI 显示输出解锁”并重新部署。
- 旧版 v1.3.0 或更早的显示 EFI 不识别 `FEATURES.CFG`，必须通过 v1.4.0 重新部署显示 EFI 才能使用可选开关。
- 旧 EFI marker 与显示 EFI 开关由安装器同步；手动编辑 `FEATURES.CFG` 后请确保 marker 一致。
- 本工具不刷写 VBIOS/SPI、不写 OTP；显示覆盖和注册表配置都是可删除的启动/驱动配置。
- 详细限制见 README 与 `docs/VERIFICATION.md`。

## 引用项目

显示 EFI 的改造基于 [Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) 和 [wen111222333/cmp30hx-display-unlock](https://github.com/wen111222333/cmp30hx-display-unlock) 的公开源码/补丁；完整项目清单和许可见：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
