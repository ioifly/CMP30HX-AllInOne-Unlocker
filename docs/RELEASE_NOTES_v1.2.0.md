# CMP 30HX All-in-One Unlocker v1.2.0

v1.2.0 新增 **U 盘启动/救援盘** 制作功能。

## 新增功能

- GUI 新增“U盘救援”按钮。
- 选择可移动 U 盘并确认后：
  - 读取当前显卡正在运行的 VBIOS，重建显示覆盖和显示 EFI 的 FWSEC；
  - 将旧版解锁 EFI、载荷、markers、`tx.ini`、`chain-target.txt`、显示 EFI 写入 U 盘；
  - 使用 Windows `bcdboot <Windows> /s <Drive>: /f UEFI` 在 U 盘上生成 Windows Boot Manager/BCD；
  - 复制工具副本、许可证、构建信息和 `USB_RESCUE_README.txt` 到 U 盘；
  - 校验关键启动文件。
- U 盘启动流程：
  - U 盘 `\EFI\Boot\BOOTX64.EFI`（旧版解锁 EFI）
  - → `\EFI\30HX\BOOTX64.EFI`（显示解锁 EFI）
  - → U 盘 `\EFI\Microsoft\Boot\bootmgfw.efi`（Windows Boot Manager）
  - → 本机 Windows（BCD `osdevice=partition=C:`）。
- 不新增或删除任何固件启动项（`BootXXXX` / `BootNext`），不修改内部 ESP。

## 使用注意

- 制作会**快速格式化**所选 U 盘为 FAT32，清空其中全部数据；需要明确确认。
- 仅列出 `DriveType.Removable` 且有盘符的可移动磁盘。
- Secure Boot 必须关闭；BitLocker 系统从 U 盘启动时可能要求恢复密钥。
- 本 U 盘只提供启动/救援链，不修复损坏的 Windows 系统分区，也不替代 Windows 修复介质。
- Windows 内的显示 VBIOS 注册表覆盖和启动任务仍在现有 Windows 安装中；通过 U 盘启动不会改写它们。内部安装损坏时，进入 Windows 后运行 U 盘 `Tools\CMP30HX-Unlocker-AllInOne.exe` 或已安装工具重新部署。
- 与当前机器、当前 Windows、当前显卡 VBIOS 绑定；更换显卡、刷写 VBIOS 或重装 Windows 后需重新制作。
- 旧版 Windows 的 FAT32 格式化可能有 32 GB 上限；格式化失败时请换用小容量 U 盘或更新版本的 Windows。

## 验证

- 暂存链构建成功：旧版 EFI、载荷、markers、`tx.ini`、`chain-target.txt`、显示 EFI、工具副本和许可证。
- 在 512 MB 临时 VHD（MBR/FAT32）上验证了完整流程：
  - `Format-Volume` FAT32；
  - `bcdboot /s` 生成 Windows Boot Manager/BCD；
  - 文件复制和校验；
  - 生成的 BCD 指向 `device=partition=C:`、`osdevice=partition=C:`、`path=\Windows\system32\winload.efi`；
  - 制作前后 `BootOrder` / `BootNext` 不变，未新增 `BootXXXX`。
- GUI 按钮与 U 盘选择对话框已在 150% DPI 下检查。
- 尚未在实体 U 盘上验证实际 UEFI 启动，也未测试 BitLocker、Windows 10 及其他主板固件。

## 文件

- `CMP30HX-Unlocker-AllInOne.exe` — SHA-256 `AB78994B2FC4B1FB057B0E0DCD5CE7ED305E5CC8BFF37BE7D4A672CA5CE0B106`
- `SHA256SUMS.txt`

## 引用项目

与之前版本相同的社区项目清单。详见：

- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/README.md>
- <https://github.com/ioifly/CMP30HX-AllInOne-Unlocker/blob/main/THIRD_PARTY_NOTICES.md>

## 重要声明

社区实验项目，与 NVIDIA、ASUS、TechPowerUp 无关联，不提供担保。请先阅读 README 和 `THIRD_PARTY_NOTICES.md`，并确保 Secure Boot 关闭、有可恢复显示环境。
