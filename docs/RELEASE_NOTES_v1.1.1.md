# CMP 30HX All-in-One Unlocker v1.1.1

修复 v1.1.0 在原厂 VBIOS 运行镜像链为 **326,656 B** 时中止的问题。

## 修复内容

- v1.1.0 在干净原厂状态下读取到 NVAPI 运行镜像链 326,656 B，因长度检查只接受 327,168 B / 1,047,040 B 而报错中止。
- v1.1.1 现在接受 **0x4E000–0x4FE00 B** 的 30HX Option ROM 运行镜像链，并自动补齐缺失的末尾 **0xFF** 填充到 327,168 B。
- 本机真实原厂镜像验证：
  - NVAPI 镜像链：326,656 B，SHA-256 `3ac7eb34db58a62daf90cfc95ee7f92133852828f3671a7923582fcd92131272`；
  - 补齐 512 B 0xFF 后：327,168 B，SHA-256 `107fab88d5c6f51a345bf0fe9ce7b3941631b43ed4ef80b7a7c5ba3e4b3a6d46`（与已知原厂 Option ROM 一致）；
  - 重建显示覆盖：SHA-256 `585ecb871016a4f02d64bb7e16bd32ce2f260115bb197c89af4fdc93ecba24cd`；
  - FWSEC：40,432 B，SHA-256 `f63a4c7bc41b197962b92855d871a1a1723ef37410582e5579504ed1df00727b`（元数据匹配）。
- v1.1.1 自检成功，`--install-silent` 成功；`config.ini` 记录 `vbios_base_sha256=107fab88…`、`vbios_override_sha256=585ecb87…`。
- 计划任务、显示/RM 注册表 profile 和一次性 `BootNext` 已重新写入；需要重启一次以加载新覆盖。
- 后续重启验证（2026-12-30 23:19）：系统重启后 `boot-task.log` 记录 `ARM old Boot0001 (guard=true)`；显示 Enabled/Attached，BAR1 8192 MiB，PCIe Gen3 x16。

## 限制

- 目前只在 ASUS CMP 30HX `90.16.58.00.21` 上完成实机验证。
- 仍保留布局/FWSEC 结构检查；FWSEC 需为 40,432 B 且元数据与显示 EFI 兼容。
- 驱动必须提供 `NvAPI_GPU_GetVbiosImage`；仍不限制驱动版本。
- 不刷写 SPI/VBIOS，不写 OTP。
- 其他 30HX VBIOS 版本尚未实机验证。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — SHA-256 `F181FB31E215A7BF4590111EEC71869593F06F605009655127BCDC3E128D2332`
- `SHA256SUMS.txt`

## 引用项目

与 v1.1.0 相同的社区项目清单（旧版 CMP30HXUnlocker、cmp40hx-display-unlock、cmpunlocker、nv-uefi-unlocker、cat3399、chenxluo、pw066750、NVIDIA NVAPI、Panchovix、BreakZD、dartraiden/NVIDIA-patcher、RainCandyTech、TechPowerUp GPU-Z 等）。详见：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
