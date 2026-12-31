using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Cmp30HxAllInOne
{
    internal sealed class MainForm : Form
    {
        private readonly Color ColBg = Color.FromArgb(20, 22, 27);
        private readonly Color ColPanel = Color.FromArgb(29, 32, 39);
        private readonly Color ColText = Color.FromArgb(228, 232, 238);
        private readonly Color ColDim = Color.FromArgb(150, 158, 170);
        private readonly Color ColAccent = Color.FromArgb(255, 145, 50);
        private readonly Color ColGreen = Color.FromArgb(70, 200, 125);
        private readonly Color ColRed = Color.FromArgb(238, 92, 82);
        private readonly Color ColButton = Color.FromArgb(45, 50, 60);
        private readonly float _scale;

        private Label lblDevice;
        private Label lblDriver;
        private Label lblState;
        private Label lblEfi;
        private Label lblAction;
        private Label lblNote;
        private CheckBox chkGen3;
        private CheckBox chkRebar;
        private CheckBox chkSm;
        private CheckBox chkMedia;
        private CheckBox chkDisplay;
        private Button btnPresetStable;
        private Button btnPresetFull;
        private Button btnEnvCheck;
        private RadioButton rdoSystem;
        private RadioButton rdoUsb;
        private Label lblMode;
        private RadioButton rdoVbiosNvapi;
        private RadioButton rdoVbiosFile;
        private Button btnVbiosGpuZ;
        private Button btnVbiosPick;
        private Label lblVbiosPath;
        private Button btnInstall;
        private Button btnRefresh;
        private Button btnGpuZ;
        private Button btnUsbRescue;
        private Button btnConflict;
        private Button btnUninstall;
        private Button btnReboot;
        private Button btnOpenLog;
        private TextBox logBox;
        private ToolTip toolTip;

        private bool _busy;
        private bool _statusBusy;
        private bool _installAllowed;
        private SystemStatus _lastStatus;
        private string _vbiosFilePath = "";
        private VbiosFileCheck _vbiosFileCheck;
        private EnvReport _lastEnvReport;
        private bool _bootRollback;

        private int S(int value)
        {
            return (int)Math.Round(value * _scale);
        }

        private Point Pt(int x, int y)
        {
            return new Point(S(x), S(y));
        }

        private Size Sz(int w, int h)
        {
            return new Size(S(w), S(h));
        }

        public MainForm()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }
            Text = "CMP 30HX 全功能一键解锁 v" + AppPaths.AppVersion;
            ClientSize = Sz(900, 844);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = ColBg;
            ForeColor = ColText;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel accent = new Panel();
            accent.BackColor = ColAccent;
            accent.Location = new Point(0, 0);
            accent.Size = Sz(900, 4);
            Controls.Add(accent);

            Label title = new Label();
            title.Text = "CMP 30HX 全功能一键解锁";
            title.Font = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold);
            title.AutoSize = true;
            title.ForeColor = ColAccent;
            title.Location = Pt(24, 14);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "TU116 · 10DE:2189 · VBIOS: NVAPI / 内置 GPU-Z · Gen3 / 8 GiB ReBAR / 24 SM / NVDEC+NVENC / DP+DVI";
            sub.AutoSize = true;
            sub.ForeColor = ColDim;
            sub.Location = Pt(26, 50);
            Controls.Add(sub);

            btnEnvCheck = MakeButton("环境自检", 754, 16, 122, 32, ColButton, ColText, false);
            Controls.Add(btnEnvCheck);

            GroupBox statusGroup = new GroupBox();
            statusGroup.Text = "设备与状态";
            statusGroup.ForeColor = ColText;
            statusGroup.BackColor = ColPanel;
            statusGroup.Location = Pt(24, 86);
            statusGroup.Size = Sz(852, 126);
            Controls.Add(statusGroup);

            lblDevice = MakeStatusLabel(16, 24, 820, 20);
            lblDriver = MakeStatusLabel(16, 46, 820, 20);
            lblState = MakeStatusLabel(16, 68, 820, 20);
            lblEfi = MakeStatusLabel(16, 90, 820, 20);
            statusGroup.Controls.Add(lblDevice);
            statusGroup.Controls.Add(lblDriver);
            statusGroup.Controls.Add(lblState);
            statusGroup.Controls.Add(lblEfi);

            GroupBox modeGroup = new GroupBox();
            modeGroup.Text = "部署方式";
            modeGroup.ForeColor = ColText;
            modeGroup.BackColor = ColPanel;
            modeGroup.Location = Pt(24, 222);
            modeGroup.Size = Sz(852, 72);
            Controls.Add(modeGroup);

            rdoSystem = MakeRadioButton("安装到本机系统（写 ESP / 注册表 / 任务）", 16, 24);
            rdoUsb = MakeRadioButton("U 盘启动（只写 U 盘，不改本机系统）", 390, 24);
            rdoSystem.Checked = true;
            modeGroup.Controls.Add(rdoSystem);
            modeGroup.Controls.Add(rdoUsb);

            lblMode = new Label();
            lblMode.AutoSize = false;
            lblMode.AutoEllipsis = true;
            lblMode.Location = Pt(16, 47);
            lblMode.Size = Sz(820, 18);
            lblMode.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblMode.ForeColor = ColDim;
            lblMode.BackColor = ColPanel;
            modeGroup.Controls.Add(lblMode);

            GroupBox featureGroup = new GroupBox();
            featureGroup.Text = "解锁功能";
            featureGroup.ForeColor = ColText;
            featureGroup.BackColor = ColPanel;
            featureGroup.Location = Pt(24, 304);
            featureGroup.Size = Sz(852, 172);
            Controls.Add(featureGroup);

            chkGen3 = MakeCheckBox("PCIe Gen3 x16 链路解锁", 22, 28);
            chkRebar = MakeCheckBox("8 GiB ReBAR", 430, 28);
            chkSm = MakeCheckBox("24 SM 开核（TPC 动态解锁）", 22, 60);
            chkMedia = MakeCheckBox("NVDEC / NVENC 视频编解码", 430, 60);
            chkDisplay = MakeCheckBox("DP / DVI 显示输出解锁", 22, 92);
            chkGen3.Checked = true;
            chkRebar.Checked = true;
            chkSm.Checked = true;
            chkMedia.Checked = true;
            chkDisplay.Checked = true;
            featureGroup.Controls.Add(chkGen3);
            featureGroup.Controls.Add(chkRebar);
            featureGroup.Controls.Add(chkSm);
            featureGroup.Controls.Add(chkMedia);
            featureGroup.Controls.Add(chkDisplay);

            Label lblSafety = new Label();
            lblSafety.Text = "警告：开核可能损毁显卡；显示解锁前必须断电清洁接口，异物短路可能烧毁显卡。";
            lblSafety.ForeColor = ColRed;
            lblSafety.BackColor = ColPanel;
            lblSafety.AutoSize = false;
            lblSafety.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblSafety.Location = Pt(430, 86);
            lblSafety.Size = Sz(402, 38);
            featureGroup.Controls.Add(lblSafety);

            lblNote = new Label();
            lblNote.Text = "五项可独立取消；开核/显示解锁前会安全确认，关闭显示后需核显/第二显卡。";
            lblNote.ForeColor = ColDim;
            lblNote.AutoSize = false;
            lblNote.Location = Pt(22, 132);
            lblNote.Size = Sz(398, 36);
            featureGroup.Controls.Add(lblNote);

            btnPresetStable = MakeButton("稳定预设（不开核）", 430, 131, 188, 28, ColButton, ColGreen, false);
            btnPresetFull = MakeButton("全功能预设（开核）", 626, 131, 188, 28, ColButton, ColText, false);
            featureGroup.Controls.Add(btnPresetStable);
            featureGroup.Controls.Add(btnPresetFull);

            GroupBox vbiosGroup = new GroupBox();
            vbiosGroup.Text = "VBIOS 提取方案";
            vbiosGroup.ForeColor = ColText;
            vbiosGroup.BackColor = ColPanel;
            vbiosGroup.Location = Pt(24, 486);
            vbiosGroup.Size = Sz(852, 84);
            Controls.Add(vbiosGroup);

            rdoVbiosNvapi = MakeRadioButton("自动读取（NVAPI 当前运行镜像）", 16, 24);
            rdoVbiosFile = MakeRadioButton("使用 GPU-Z 导出的 VBIOS 文件", 300, 24);
            rdoVbiosNvapi.Checked = true;
            vbiosGroup.Controls.Add(rdoVbiosNvapi);
            vbiosGroup.Controls.Add(rdoVbiosFile);

            btnVbiosGpuZ = MakeButton("运行内置 GPU-Z 提取...", 16, 52, 166, 26, ColButton, ColText, false);
            btnVbiosPick = MakeButton("选择 .rom 文件...", 190, 52, 150, 26, ColButton, ColText, false);
            vbiosGroup.Controls.Add(btnVbiosGpuZ);
            vbiosGroup.Controls.Add(btnVbiosPick);

            lblVbiosPath = new Label();
            lblVbiosPath.Text = "默认：NVAPI 自动读取当前运行镜像";
            lblVbiosPath.AutoSize = false;
            lblVbiosPath.AutoEllipsis = true;
            lblVbiosPath.Location = Pt(352, 57);
            lblVbiosPath.Size = Sz(486, 20);
            lblVbiosPath.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblVbiosPath.ForeColor = ColDim;
            lblVbiosPath.BackColor = ColPanel;
            vbiosGroup.Controls.Add(lblVbiosPath);

            btnInstall = MakeButton("一键解锁并安装", 24, 580, 180, 44, ColAccent, Color.White, true);
            btnConflict = MakeButton("冲突检测", 212, 583, 80, 38, ColButton, ColText, false);
            btnRefresh = MakeButton("刷新状态", 298, 583, 80, 38, ColButton, ColText, false);
            btnGpuZ = MakeButton("打开 GPU-Z", 384, 583, 95, 38, ColButton, ColText, false);
            btnUsbRescue = MakeButton("U盘救援", 485, 583, 85, 38, ColButton, ColText, false);
            btnUninstall = MakeButton("卸载 / 清理", 576, 583, 105, 38, ColButton, ColText, false);
            btnReboot = MakeButton("重启电脑", 687, 583, 85, 38, ColButton, ColText, false);
            btnOpenLog = MakeButton("打开日志", 778, 583, 80, 38, ColButton, ColText, false);
            Controls.Add(btnInstall);
            Controls.Add(btnConflict);
            Controls.Add(btnRefresh);
            Controls.Add(btnGpuZ);
            Controls.Add(btnUsbRescue);
            Controls.Add(btnUninstall);
            Controls.Add(btnReboot);
            Controls.Add(btnOpenLog);

            lblAction = new Label();
            lblAction.Text = "正在初始化...";
            lblAction.ForeColor = ColDim;
            lblAction.AutoSize = false;
            lblAction.Location = Pt(24, 632);
            lblAction.Size = Sz(852, 22);
            lblAction.AutoEllipsis = true;
            Controls.Add(lblAction);

            logBox = new TextBox();
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Both;
            logBox.WordWrap = false;
            logBox.Font = new Font("Consolas", 9f);
            logBox.BackColor = Color.FromArgb(12, 14, 18);
            logBox.ForeColor = Color.FromArgb(215, 220, 228);
            logBox.BorderStyle = BorderStyle.FixedSingle;
            logBox.Location = Pt(24, 658);
            logBox.Size = Sz(852, 154);
            Controls.Add(logBox);

            Label footer = new Label();
            footer.Text = "不刷写 SPI / VBIOS，不写 OTP。U 盘模式只写 U 盘；系统部署会写 ESP、GPU 注册表和启动任务。";
            footer.ForeColor = ColDim;
            footer.AutoSize = true;
            footer.Location = Pt(24, 818);
            Controls.Add(footer);

            toolTip = new ToolTip();
            toolTip.SetToolTip(chkGen3, "由旧版解锁 EFI 提供 Gen3 能力；关闭则不写入 Gen3 marker，也不注册 Gen3Set 任务。");
            toolTip.SetToolTip(chkRebar, "由旧版解锁 EFI 放置 8 GiB BAR1；关闭则不写入 ReBAR marker。");
            toolTip.SetToolTip(chkSm, "由旧版解锁 EFI 的 TPC marker 与显示 EFI 的 fuse 阶段共同控制；取消后不会清除 TPC 屏蔽，恢复原厂 SM 数。启用前会检测当前可用 SM 数与 EFI 屏蔽记录，并弹出显卡损毁风险警告。");
            toolTip.SetToolTip(chkMedia, "由旧版解锁 EFI 的 media marker 与显示 EFI 的 fuse 阶段共同控制；取消后不会清除 NVDEC/NVENC 屏蔽。");
            toolTip.SetToolTip(chkDisplay, "通过显示 EFI 的 TU116 显示阶段并提供 VBIOS 覆盖；取消后不点亮 30HX 显示器、不启用显示阶段或写入显示 VBIOS/专用配置。请确保有核显或第二显卡。启用前必须确认显示器与显卡的 DP/DVI 接口已清洁无异物；异物短路可能烧毁显卡。");
            toolTip.SetToolTip(rdoSystem, "写入本机 ESP 的解锁/显示 EFI、GPU 注册表 profile 和计划任务；卸载前持续生效。");
            toolTip.SetToolTip(rdoUsb, "U 盘启动模式：只格式化并写入所选可移动 U 盘，不写内部 ESP、GPU 注册表、计划任务或固件启动项。从主板启动菜单选择该 U 盘时生效；本机未安装系统解锁时，拔掉 U 盘正常启动即为默认。");
            toolTip.SetToolTip(rdoVbiosNvapi, "默认：通过 NVIDIA 驱动的 NvAPI_GPU_GetVbiosImage 读取当前运行中的 VBIOS。");
            toolTip.SetToolTip(rdoVbiosFile, "使用 GPU-Z 的 Save BIOS 导出的 .rom/.bin 文件；工具会校验 PCI ID、Option ROM 布局、PADCTL 和 FWSEC 后再构建显示覆盖和显示 EFI。");
            toolTip.SetToolTip(btnVbiosGpuZ, "从内嵌资源启动 GPU-Z 2.69：选择 CMP 30HX，点击相机/Save BIOS 保存 .rom，再回到本工具选择该文件。");
            toolTip.SetToolTip(btnVbiosPick, "选择 GPU-Z 导出的 VBIOS 文件并校验；校验通过后，系统部署和 U 盘构建都会使用该文件。");
            toolTip.SetToolTip(btnUsbRescue, "等同选择“U 盘启动”模式后制作：只写所选 U 盘，不修改本机系统。");
            toolTip.SetToolTip(btnConflict, "检测本机 40HX/P104 系列解锁软件的启动项、ESP、任务、服务、程序目录残留及其与本项目的冲突；可备份后清除或还原。");
            toolTip.SetToolTip(btnEnvCheck, "自检 UEFI 启动、Secure Boot、BitLocker、CMP 30HX、ESP 实际读写（系统模式）及常见旧调速/解锁任务。U 盘模式只读检查，不写内部 ESP。");
            toolTip.SetToolTip(btnPresetStable, "社区更推荐的低风险方案：保留 DP/DVI 显示输出、Gen3 和 ReBAR，关闭 24 SM 开核与视频 fuse 解锁。");
            toolTip.SetToolTip(btnPresetFull, "选择全部五项功能（包含 24 SM 开核），会触发开核前核心屏蔽检测与显卡损毁风险确认。");

            btnInstall.Click += delegate { if (rdoUsb.Checked) OnUsbRescue(); else OnInstall(); };
            btnConflict.Click += delegate { OnConflictCheck(); };
            btnRefresh.Click += delegate { RefreshStatus(); };
            btnGpuZ.Click += delegate { OnOpenGpuZ(); };
            btnUsbRescue.Click += delegate { rdoUsb.Checked = true; OnUsbRescue(); };
            btnUninstall.Click += delegate { OnUninstall(); };
            btnReboot.Click += delegate { OnReboot(); };
            btnOpenLog.Click += delegate { OnOpenLog(); };
            btnVbiosGpuZ.Click += delegate { OnRunGpuZExtract(); };
            btnVbiosPick.Click += delegate { OnPickVbiosFile(); };
            btnEnvCheck.Click += delegate { OnEnvCheck(); };
            btnPresetStable.Click += delegate { ApplyStablePreset(); };
            btnPresetFull.Click += delegate { ApplyFullPreset(); };
            rdoVbiosNvapi.CheckedChanged += delegate { UpdateVbiosUi(); };
            rdoVbiosFile.CheckedChanged += delegate { UpdateVbiosUi(); };
            FormClosing += OnFormClosing;
            Shown += delegate { RefreshStatus(); CheckAutoRollbackNotice(); };

            AppendLog("CMP 30HX 全功能一键解锁 v" + AppPaths.AppVersion);
            AppendLog("参考 CMP30HXUnlocker v1.1 的单文件图形化部署方式；显示解锁部分基于 CMP 30HX display unlock。");
            AppendLog("默认通过 NVAPI 提取当前运行 VBIOS；也可在“VBIOS 提取方案”选择内置 GPU-Z 导出的 .rom 文件。");
            AppendLog("请先确认已安装可用的 CMP 30HX 驱动，并关闭 Secure Boot。");
            AppendLog("不检查 VBIOS 版本；NVAPI 模式要求驱动提供 NvAPI_GPU_GetVbiosImage，也可选择内置 GPU-Z 导出的 .rom 文件。");
            AppendLog("支持制作 U 盘启动/救援盘；制作会格式化所选 U 盘，并从主板启动菜单选择该 U 盘启动。");
            AppendLog("U 盘启动模式只写 U 盘：不修改内部 ESP、GPU 注册表、计划任务或固件启动项；正常不选该 U 盘则按原系统启动。");
            AppendLog("支持 40HX/P104 解锁软件残留与冲突检测；清除前会自动备份，可还原上次清理。");
            AppendLog("安全提示：部署前会检测开核核心屏蔽状态并弹出风险警告；显示解锁前必须确认接口清洁无异物。");
            AppendLog("环境自检：安装/U 盘构建前会检查 UEFI、Secure Boot、BitLocker、ESP 写入（仅系统模式）与旧调速/解锁任务。");
            rdoSystem.CheckedChanged += delegate { UpdateModeUi(); };
            rdoUsb.CheckedChanged += delegate { UpdateModeUi(); };
            LoadInstalledOptions();
            UpdateModeUi();
            UpdateVbiosUi();
        }

        private Label MakeStatusLabel(int x, int y, int w, int h)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.Location = Pt(x, y);
            l.Size = Sz(w, h);
            l.ForeColor = ColDim;
            l.Font = new Font("Microsoft YaHei UI", 9.5f);
            return l;
        }

        private CheckBox MakeCheckBox(string text, int x, int y)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = true;
            c.ForeColor = ColText;
            c.BackColor = ColPanel;
            c.Location = Pt(x, y);
            return c;
        }

        private RadioButton MakeRadioButton(string text, int x, int y)
        {
            RadioButton r = new RadioButton();
            r.Text = text;
            r.AutoSize = true;
            r.ForeColor = ColText;
            r.BackColor = ColPanel;
            r.Location = Pt(x, y);
            return r;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, Color back, Color fore, bool bold)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = Pt(x, y);
            b.Size = Sz(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(Math.Min(255, back.R + 25), Math.Min(255, back.G + 25), Math.Min(255, back.B + 25));
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Microsoft YaHei UI", bold ? 10.5f : 9.5f, bold ? FontStyle.Bold : FontStyle.Regular);
            b.UseVisualStyleBackColor = false;
            return b;
        }

        private void LoadInstalledOptions()
        {
            try
            {
                _bootRollback = false;
                if (!File.Exists(AppPaths.ConfigFile)) return;
                Dictionary<string, string> cfg = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string raw in File.ReadAllLines(AppPaths.ConfigFile))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int split = line.IndexOf('=');
                    if (split <= 0) continue;
                    cfg[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
                }
                string rollback;
                if (cfg.TryGetValue("boot_rollback", out rollback))
                    _bootRollback = rollback == "1";
                string installed;
                if (!cfg.TryGetValue("installed", out installed) || installed != "1") return;
                bool value;
                if (TryGetConfigBool(cfg, "gen3", out value)) chkGen3.Checked = value;
                if (TryGetConfigBool(cfg, "rebar", out value)) chkRebar.Checked = value;
                if (TryGetConfigBool(cfg, "sm", out value)) chkSm.Checked = value;
                if (TryGetConfigBool(cfg, "media", out value)) chkMedia.Checked = value;
                if (TryGetConfigBool(cfg, "display", out value)) chkDisplay.Checked = value;
                AppendLog("已读取当前部署的功能开关；可调整后重新部署。");
            }
            catch (Exception ex)
            {
                AppendLog("读取当前部署配置失败，使用默认勾选: " + ex.Message);
            }
        }

        private static bool TryGetConfigBool(Dictionary<string, string> cfg, string key, out bool value)
        {
            value = false;
            string text;
            if (!cfg.TryGetValue(key, out text)) return false;
            if (text == "1") { value = true; return true; }
            if (text == "0") { value = false; return true; }
            return false;
        }

        private static string DescribeOptions(InstallOptions opt)
        {
            List<string> parts = new List<string>();
            if (opt.Gen3) parts.Add("PCIe Gen3 x16");
            if (opt.ReBar) parts.Add("8 GiB ReBAR");
            if (opt.Sm) parts.Add("24 SM 开核");
            if (opt.Media) parts.Add("NVDEC/NVENC");
            if (opt.Display) parts.Add("DP/DVI 显示输出");
            return parts.Count == 0 ? "未选择任何解锁功能" : string.Join("、", parts.ToArray());
        }

        private void UpdateModeUi()
        {
            if (rdoUsb == null || lblMode == null || btnInstall == null) return;
            bool usb = rdoUsb.Checked;
            bool haveStatus = _lastStatus != null;
            bool installed = haveStatus && _lastStatus.ToolInstalled;
            if (!haveStatus)
            {
                lblMode.Text = "本机状态：正在检测...";
                lblMode.ForeColor = ColDim;
            }
            else if (installed)
            {
                if (_bootRollback)
                {
                    lblMode.Text = usb
                        ? "本机状态：上次系统解锁启动失败，已自动回滚并切回 Windows；U 盘模式不会恢复它，需要时可重新部署。"
                        : "本机状态：检测到上次解锁启动失败，已自动回滚显示注册表并停止解锁链；当前未启用解锁，可重新部署或卸载。";
                    lblMode.ForeColor = ColRed;
                }
                else
                {
                    lblMode.Text = usb
                        ? "本机状态：已安装系统解锁。U 盘模式不会移除它；拔掉 U 盘后仍会按现有系统安装生效，恢复默认需先“卸载 / 清理”。"
                        : "本机状态：已安装系统解锁（部署会写入 ESP、GPU 注册表和计划任务）。";
                    lblMode.ForeColor = usb ? ColRed : ColDim;
                }
            }
            else
            {
                lblMode.Text = usb
                    ? "本机状态：未安装系统解锁。只写 U 盘，拔盘正常启动即默认；注意 Windows 内显示输出与 Gen3 不生效（需系统 profile）。"
                    : "本机状态：未安装系统解锁。将写入 ESP、GPU 注册表和计划任务。";
                lblMode.ForeColor = usb ? ColAccent : ColGreen;
            }
            btnInstall.Text = usb ? "一键写入 U 盘启动" : (installed ? "重新部署 / 修复" : "一键解锁并安装");
        }

        private void UpdateVbiosUi()
        {
            if (rdoVbiosFile == null || lblVbiosPath == null) return;
            if (rdoVbiosFile.Checked)
            {
                if (string.IsNullOrEmpty(_vbiosFilePath) || !File.Exists(_vbiosFilePath))
                {
                    lblVbiosPath.Text = "尚未选择 VBIOS 文件，请点击“选择 .rom 文件...”";
                    lblVbiosPath.ForeColor = ColRed;
                }
                else
                {
                    string state = _vbiosFileCheck != null && _vbiosFileCheck.Success ? "已校验: " : "";
                    lblVbiosPath.Text = state + Path.GetFileName(_vbiosFilePath) + " (" + new FileInfo(_vbiosFilePath).Length + " B)";
                    lblVbiosPath.ForeColor = ColGreen;
                }
            }
            else
            {
                lblVbiosPath.Text = "默认：NVAPI 自动读取当前运行镜像";
                lblVbiosPath.ForeColor = ColDim;
            }
        }

        private void ApplyStablePreset()
        {
            if (_busy || _statusBusy) return;
            chkGen3.Checked = true;
            chkRebar.Checked = true;
            chkSm.Checked = false;
            chkMedia.Checked = false;
            chkDisplay.Checked = true;
            lblAction.ForeColor = ColDim;
            lblAction.Text = "已选择稳定预设：仅显示输出 + Gen3 + ReBAR，关闭开核和视频 fuse 解锁。";
            AppendLog("已选择稳定预设：关闭 24 SM 开核和 NVDEC/NVENC，保留 DP/DVI 显示、Gen3 x16 与 ReBAR。");
        }

        private void ApplyFullPreset()
        {
            if (_busy || _statusBusy) return;
            chkGen3.Checked = true;
            chkRebar.Checked = true;
            chkSm.Checked = true;
            chkMedia.Checked = true;
            chkDisplay.Checked = true;
            lblAction.ForeColor = ColAccent;
            lblAction.Text = "已选择全功能预设：五项全开；开核前将弹出核心屏蔽检测和显卡损毁风险确认。";
            AppendLog("已选择全功能预设：Gen3、ReBAR、24 SM 开核、NVDEC/NVENC、DP/DVI 显示全部开启。");
        }

        private EnvReport RunEnvironmentCheck(bool usbMode, bool showDialog)
        {
            Cursor oldCursor = Cursor;
            Cursor = Cursors.WaitCursor;
            if (btnEnvCheck != null) btnEnvCheck.Enabled = false;
            lblAction.ForeColor = ColAccent;
            lblAction.Text = usbMode ? "正在执行只读环境自检..." : "正在执行环境自检（含 ESP 实际写入测试）...";
            AppendLog("环境自检开始（" + (usbMode ? "U 盘模式：只读，不写内部 ESP" : "系统模式：包含 ESP 写入/读回/删除测试") + "）。");
            EnvReport rep = null;
            try
            {
                rep = EnvCheck.Run(!usbMode);
            }
            catch (Exception ex)
            {
                rep = new EnvReport();
                rep.Items.Add(new EnvCheckItem
                {
                    Name = "环境自检执行",
                    Level = EnvCheckLevel.Fail,
                    Summary = "自检异常：" + ex.Message,
                    Advice = "请以管理员身份运行并重试。"
                });
            }
            finally
            {
                Cursor = oldCursor;
                if (btnEnvCheck != null) btnEnvCheck.Enabled = !_busy;
            }
            _lastEnvReport = rep;
            foreach (EnvCheckItem item in rep.Items)
                AppendLog("环境自检 [" + item.Badge + "] " + item.Name + "：" + item.Summary);
            if (rep.HasFail)
            {
                AppendLog("环境自检存在未通过项，已暂停部署/构建。");
                lblAction.ForeColor = ColRed;
                lblAction.Text = "环境自检未通过，请先处理提示项。";
            }
            else if (rep.HasWarn)
            {
                lblAction.ForeColor = Color.FromArgb(255, 188, 95);
                lblAction.Text = "环境自检通过，但有提醒项。";
            }
            else
            {
                lblAction.ForeColor = ColGreen;
                lblAction.Text = "环境自检全部通过。";
            }
            if (showDialog)
            {
                using (EnvCheckDialog dlg = new EnvCheckDialog(rep))
                    dlg.ShowDialog(this);
            }
            return rep;
        }

        private void OnEnvCheck()
        {
            if (_busy || _statusBusy) return;
            RunEnvironmentCheck(rdoUsb.Checked, true);
        }

        private void CheckAutoRollbackNotice()
        {
            string notice = BootGuardState.ConsumeNotice();
            if (string.IsNullOrEmpty(notice)) return;
            AppendLog("检测到自动回滚保护通知：上次解锁启动未能进入 Windows，系统已自动恢复显示注册表并停止解锁链。");
            MessageBox.Show(this, notice, "自动回滚保护已执行", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _bootRollback = true;
            UpdateModeUi();
        }

        private string EnvironmentWarningText(EnvReport rep)
        {
            if (rep == null) return "";
            StringBuilder sb = new StringBuilder();
            foreach (EnvCheckItem item in rep.Items)
            {
                if (item.Level != EnvCheckLevel.Warn) continue;
                sb.AppendLine("  • " + item.Name + "：" + item.Summary);
                if (!string.IsNullOrEmpty(item.Advice))
                    sb.AppendLine("    " + item.Advice);
            }
            return sb.ToString();
        }

        private bool RequireVbiosFileIfSelected()
        {
            if (!rdoVbiosFile.Checked) return true;
            if (!string.IsNullOrEmpty(_vbiosFilePath) && File.Exists(_vbiosFilePath)) return true;
            MessageBox.Show(this,
                "当前选择了“使用 GPU-Z 导出的 VBIOS 文件”，但还没有选择有效的文件。\n\n" +
                "请点击“选择 .rom 文件...”选择 GPU-Z 保存的 VBIOS 文件；或切回“自动读取（NVAPI 当前运行镜像）”。",
                "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private void AppendLog(string message)
        {
            if (logBox == null || logBox.IsDisposed) return;
            try
            {
                logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + "\r\n");
                logBox.SelectionStart = logBox.TextLength;
                logBox.ScrollToCaret();
            }
            catch { }
        }

        private void LogFromWorker(string message)
        {
            try
            {
                if (IsHandleCreated && !IsDisposed)
                    BeginInvoke(new Action(delegate { AppendLog(message); }));
            }
            catch { }
        }

        private void UpdateButtons()
        {
            if (btnInstall == null) return;
            btnInstall.Enabled = _installAllowed && !_busy && !_statusBusy;
            btnUsbRescue.Enabled = _installAllowed && !_busy && !_statusBusy;
            btnConflict.Enabled = !_busy && !_statusBusy;
            btnRefresh.Enabled = !_busy && !_statusBusy;
            btnUninstall.Enabled = !_busy && !_statusBusy;
            btnGpuZ.Enabled = !_busy;
            btnReboot.Enabled = !_busy;
            chkGen3.Enabled = !_busy && !_statusBusy;
            chkRebar.Enabled = !_busy && !_statusBusy;
            chkSm.Enabled = !_busy && !_statusBusy;
            chkMedia.Enabled = !_busy && !_statusBusy;
            chkDisplay.Enabled = !_busy && !_statusBusy;
            if (rdoSystem != null) rdoSystem.Enabled = !_busy && !_statusBusy;
            if (rdoUsb != null) rdoUsb.Enabled = !_busy && !_statusBusy;
            if (rdoVbiosNvapi != null) rdoVbiosNvapi.Enabled = !_busy && !_statusBusy;
            if (rdoVbiosFile != null) rdoVbiosFile.Enabled = !_busy && !_statusBusy;
            if (btnVbiosGpuZ != null) btnVbiosGpuZ.Enabled = !_busy && !_statusBusy;
            if (btnVbiosPick != null) btnVbiosPick.Enabled = !_busy && !_statusBusy;
            if (btnEnvCheck != null) btnEnvCheck.Enabled = !_busy && !_statusBusy;
            if (btnPresetStable != null) btnPresetStable.Enabled = !_busy && !_statusBusy;
            if (btnPresetFull != null) btnPresetFull.Enabled = !_busy && !_statusBusy;
        }

        private void RefreshStatus()
        {
            if (_busy || _statusBusy) return;
            _statusBusy = true;
            _installAllowed = false;
            UpdateButtons();
            lblAction.ForeColor = ColDim;
            lblAction.Text = "正在检测设备状态...";
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e) { e.Result = GpuTools.Detect(); };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _statusBusy = false;
                if (e.Error != null)
                {
                    lblAction.ForeColor = ColRed;
                    lblAction.Text = "状态检测失败: " + e.Error.Message;
                    AppendLog("状态检测失败: " + e.Error.Message);
                }
                else
                {
                    SystemStatus st = e.Result as SystemStatus;
                    if (st != null) UpdateStatus(st);
                }
                UpdateButtons();
            };
            bw.RunWorkerAsync();
        }

        private static string Gen3Text(string status)
        {
            if (string.IsNullOrEmpty(status)) return "未知";
            Match cur = Regex.Match(status, @"cur=(Gen\d)", RegexOptions.IgnoreCase);
            Match max = Regex.Match(status, @"max=(Gen\d)", RegexOptions.IgnoreCase);
            Match cap = Regex.Match(status, @"cap=(Gen\d)", RegexOptions.IgnoreCase);
            if (cur.Success && cur.Groups[1].Value.Equals("Gen3", StringComparison.OrdinalIgnoreCase)) return "Gen3 x16";
            if (cur.Success && cur.Groups[1].Value.Equals("Gen2", StringComparison.OrdinalIgnoreCase)) return "Gen2 x16";
            bool capable = (max.Success && max.Groups[1].Value.Equals("Gen3", StringComparison.OrdinalIgnoreCase)) ||
                           (cap.Success && cap.Groups[1].Value.Equals("Gen3", StringComparison.OrdinalIgnoreCase));
            if (capable) return "已解锁，当前 Gen1";
            return "Gen1（未解锁）";
        }

        private void UpdateStatus(SystemStatus st)
        {
            _lastStatus = st;
            if (st == null) return;
            string device = string.IsNullOrEmpty(st.DriverDesc) ? "未检测到" : st.DriverDesc;
            lblDevice.Text = "设备: " + device + "  |  VBIOS: " + (string.IsNullOrEmpty(st.VbiosVersion) ? "?" : st.VbiosVersion) +
                             (st.GpuFound ? "  |  PCI 10DE:2189" : "");
            lblDevice.ForeColor = st.GpuFound ? ColText : ColRed;

            lblDriver.Text = "驱动: " + (string.IsNullOrEmpty(st.DriverVersion) ? "未检测" : st.DriverVersion) +
                             "  |  " + (string.IsNullOrEmpty(st.ProviderName) ? "?" : st.ProviderName) +
                             "  |  " + (string.IsNullOrEmpty(st.InfPath) ? "?" : st.InfPath);
            lblDriver.ForeColor = string.IsNullOrEmpty(st.DriverVersion) ? ColRed : ColText;

            string rebar = st.Bar1MiB == 8192 ? "8 GiB" : (st.Bar1MiB >= 0 ? st.Bar1MiB + " MiB" : "?");
            lblState.Text = "显示: " + (st.DisplayActive ? "Enabled" : "Disabled") +
                            "  |  显示器: " + (st.DisplayAttached ? "Yes" : "No") +
                            "  |  ReBAR: " + rebar +
                            "  |  PCIe: " + Gen3Text(st.Gen3Status);
            bool allGood = st.DisplayActive && st.DisplayAttached && st.Bar1MiB == 8192 &&
                           st.Gen3Status.IndexOf("cur=Gen3", StringComparison.OrdinalIgnoreCase) >= 0;
            lblState.ForeColor = allGood ? ColGreen : ColText;

            lblEfi.Text = "EFI: " + (string.IsNullOrEmpty(st.EfiSummary) ? "无日志 / 未部署" : st.EfiSummary) +
                          "  |  " + (st.ToolInstalled ? "解锁已部署" : "未部署");
            lblEfi.ForeColor = (st.EfiSummary.IndexOf("sms=24", StringComparison.OrdinalIgnoreCase) >= 0) ? ColGreen : ColDim;

            _installAllowed = st.GpuFound && !st.SecureBoot && !string.IsNullOrEmpty(st.ClassKey);
            UpdateModeUi();

            if (st.Error != "")
            {
                lblAction.ForeColor = ColRed;
                lblAction.Text = "检测异常: " + st.Error;
            }
            else if (!st.GpuFound)
            {
                lblAction.ForeColor = ColRed;
                lblAction.Text = "未检测到 CMP 30HX（10DE:2189）设备。";
            }
            else if (st.SecureBoot)
            {
                lblAction.ForeColor = ColRed;
                lblAction.Text = "Secure Boot 已开启：请先在 BIOS 中关闭 Secure Boot，再安装未签名解锁 EFI。";
            }
            else
            {
                lblAction.ForeColor = ColGreen;
                lblAction.Text = "已就绪：安装时提取当前 VBIOS；显示开启时重建显示覆盖（不会刷写 VBIOS / OTP）。";
            }

            AppendLog("状态: " + device + " | " + st.DriverVersion + " | VBIOS=" + st.VbiosVersion +
                      " | Display=" + st.DisplayActive + " | BAR1=" + rebar +
                      " | " + Gen3Text(st.Gen3Status) +
                      (string.IsNullOrEmpty(st.EfiSummary) ? "" : " | " + st.EfiSummary));
            UpdateButtons();
        }

        private static string OneLine(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("\r\n", " ; ").Replace("\n", " ; ").Replace("\r", " ; ");
        }

        private bool ConfirmSmUnlockSafety()
        {
            if (!chkSm.Checked) return true;
            SmCheckResult check;
            try
            {
                check = SmCheck.Detect(_lastStatus == null ? null : _lastStatus.EspRoot);
            }
            catch (Exception ex)
            {
                check = new SmCheckResult();
                check.Error = ex.Message;
                check.Summary = "当前无法读取 SM 数，检测出现错误：" + ex.Message + "\r\n" +
                                "检测结论：检测失败，无法确认核心是否被屏蔽。开核仍会由 EFI 按实际屏蔽情况执行。";
            }
            AppendLog("开核前核心屏蔽检测: " + OneLine(check.Summary));
            string body = SafetyWarnings.BuildSmConfirmation(check);
            DialogResult result = MessageBox.Show(this, body, "开核前核心屏蔽检测 / 显卡损毁警告",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes)
            {
                AppendLog("已取消：未通过开核前风险确认。");
                return false;
            }
            AppendLog("已确认开核前风险警告。");
            return true;
        }

        private bool ConfirmDisplayCleaningSafety()
        {
            return ConfirmDisplayCleaningSafety(false);
        }

        private bool ConfirmDisplayCleaningSafety(bool usbMode)
        {
            if (!chkDisplay.Checked) return true;
            string body = SafetyWarnings.BuildDisplayConfirmation(usbMode);
            DialogResult result = MessageBox.Show(this, body, "显示输出解锁前 / 接口清洁警告",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes)
            {
                AppendLog("已取消：未通过显示接口清洁警告确认。");
                return false;
            }
            AppendLog("已确认显示输出接口清洁警告。");
            return true;
        }

        private void OnInstall()
        {
            if (_busy || _statusBusy || !_installAllowed) return;
            if (!chkGen3.Checked && !chkRebar.Checked && !chkSm.Checked && !chkMedia.Checked && !chkDisplay.Checked)
            {
                MessageBox.Show(this, "请至少选择一项解锁功能。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!RequireVbiosFileIfSelected()) return;
            EnvReport env = RunEnvironmentCheck(false, false);
            if (env.HasFail)
            {
                using (EnvCheckDialog dlg = new EnvCheckDialog(env))
                    dlg.ShowDialog(this);
                AppendLog("已取消：环境自检存在未通过项，未写入系统。");
                return;
            }
            if (!ConfirmSmUnlockSafety()) return;
            if (!ConfirmDisplayCleaningSafety()) return;

            StringBuilder msg = new StringBuilder();
            msg.AppendLine("将部署以下已选功能：");
            if (chkGen3.Checked) msg.AppendLine("  • PCIe Gen3 x16 链路解锁");
            if (chkRebar.Checked) msg.AppendLine("  • 8 GiB ReBAR");
            if (chkSm.Checked) msg.AppendLine("  • 24 SM 开核（TPC 动态）");
            if (chkMedia.Checked) msg.AppendLine("  • NVDEC / NVENC 视频编解码");
            if (chkDisplay.Checked) msg.AppendLine("  • DP / DVI 显示输出解锁");
            if (!chkDisplay.Checked)
            {
                msg.AppendLine();
                msg.AppendLine("警告：显示输出解锁已取消。安装后 30HX 不会点亮显示器，也不会启用显示阶段或写入显示 VBIOS/专用配置；");
                msg.AppendLine("请确保本机有核显或第二张显卡可提供画面。");
            }
            msg.AppendLine();
            if (rdoVbiosFile.Checked)
            {
                msg.AppendLine("VBIOS 来源：GPU-Z 导出文件");
                msg.AppendLine(_vbiosFilePath);
                msg.AppendLine("将使用该文件校验/重建显示覆盖和 FWSEC，不再从驱动读取当前 VBIOS。");
            }
            else
            {
                msg.AppendLine("VBIOS 来源：NVAPI 自动读取当前运行中的 VBIOS。");
                msg.AppendLine("安装时会从当前显卡提取 VBIOS，并替换显示 EFI 中的 FWSEC。");
            }
            msg.AppendLine("显示输出开启时会同时生成并写入 VBIOS 覆盖和显示/RM profile。");
            msg.AppendLine("不刷写 SPI/VBIOS，不写 OTP。安装完成后需要重启生效。");
            if (env.HasWarn)
            {
                msg.AppendLine();
                msg.AppendLine("环境自检提醒（请确认已知悉）：");
                msg.Append(EnvironmentWarningText(env));
            }
            msg.AppendLine();
            msg.Append("是否继续？");
            MessageBoxIcon confirmIcon = chkDisplay.Checked ? MessageBoxIcon.Question : MessageBoxIcon.Warning;
            if (MessageBox.Show(this, msg.ToString(), "确认部署", MessageBoxButtons.YesNo, confirmIcon) != DialogResult.Yes)
                return;

            InstallOptions opt = new InstallOptions();
            opt.Gen3 = chkGen3.Checked;
            opt.ReBar = chkRebar.Checked;
            opt.Sm = chkSm.Checked;
            opt.Media = chkMedia.Checked;
            opt.Display = chkDisplay.Checked;
            opt.VbiosFilePath = rdoVbiosFile.Checked ? _vbiosFilePath : "";

            _busy = true;
            UpdateButtons();
            lblAction.ForeColor = ColAccent;
            lblAction.Text = "正在部署，请稍候...";
            AppendLog("========== 开始部署 ==========");
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try { Installer.Install(opt, LogFromWorker); e.Result = null; }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                UpdateButtons();
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    AppendLog("部署失败: " + ex.Message);
                    lblAction.ForeColor = ColRed;
                    lblAction.Text = "部署失败: " + ex.Message;
                    MessageBox.Show(this, "部署失败：\n\n" + ex.Message + "\n\n详细信息已写入日志。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    _bootRollback = false;
                    AppendLog("========== 部署完成，等待重启生效 ==========");
                    lblAction.ForeColor = ColGreen;
                    lblAction.Text = "部署完成，重启后生效。";
                    string complete = "部署完成，重启后生效：\n\n" + DescribeOptions(opt) + "\n\n";
                    if (!opt.Display)
                        complete += "注意：显示输出解锁已关闭，30HX 不点亮显示器；请使用核显或第二显卡。\n\n";
                    else
                        complete += "重要：显示输出解锁将在重启后生效。重启前请先完全关机、断开电源，清洁并检查显示器与 30HX 显卡的 DP/DVI 接口及线缆，确认无导电异物后再开机。\n\n";
                    if (opt.Sm)
                        complete += "提醒：开核会增加功耗和发热；如出现花屏、黑屏或不稳定，请停止使用并取消开核。\n\n";
                    complete += "启动守卫：首次重启若未完成 Windows 握手，会自动恢复显示注册表快照、移除解锁启动项并切回 Windows；详情写入 boot-task.log。\n\n";
                    complete += "现在重启吗？";
                    if (MessageBox.Show(this, complete, "CMP 30HX", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        RebootNow();
                        return;
                    }
                }
                RefreshStatus();
            };
            bw.RunWorkerAsync();
        }

        private void OnUninstall()
        {
            if (_busy || _statusBusy) return;
            string msg = "将彻底清除本项目产生的文件与系统改动：\n" +
                         "  • 删除安装目录中的全部程序、工具、配置、许可证、日志、备份及冲突清理备份\n" +
                         "  • 移除本项目的所有计划任务（含旧版 CMP30HX 显示/Gen3 任务）\n" +
                         "  • 移除所有 CMP30HX 固件启动项及 BootOrder 引用，下次启动回退 Windows\n" +
                         "  • 删除 ESP 上的解锁 EFI、显示 EFI、载荷、marker、tx.ini、chain-target、\n" +
                         "    loader.log 与共享显示日志\n" +
                         "  • 移除显示/RM 注册表 profile 与 vbios 覆盖\n" +
                         "  • 删除旧版显示安装器目录 C:\\ProgramData\\cmp-display\n" +
                         "  • 程序退出后自动删除安装目录\n\n" +
                         "注意：不保留备份和日志；卸载完成后无法再使用“还原上次清理”。\n" +
                         "桌面副本、下载目录副本和外置 U 盘救援盘不会自动删除。\n" +
                         "是否继续？";
            if (MessageBox.Show(this, msg, "确认卸载 / 清理", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            _busy = true;
            UpdateButtons();
            lblAction.ForeColor = ColAccent;
            lblAction.Text = "正在清理...";
            AppendLog("========== 开始卸载 / 清理 ==========");
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try { Installer.Uninstall(LogFromWorker); e.Result = null; }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                UpdateButtons();
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    AppendLog("清理失败: " + ex.Message);
                    lblAction.ForeColor = ColRed;
                    lblAction.Text = "清理失败: " + ex.Message;
                    MessageBox.Show(this, "清理失败：\n\n" + ex.Message, "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    AppendLog("========== 卸载 / 清理完成，程序将退出以完成自删除 ==========");
                    lblAction.ForeColor = ColGreen;
                    lblAction.Text = "卸载/清理完成，程序即将退出。";
                    bool reboot = MessageBox.Show(this,
                        "卸载/清理完成：\n\n" +
                        "• 本项目的文件、启动任务、固件启动项、ESP 文件、寄存器 profile、旧版显示目录、日志和备份已清除。\n" +
                        "• 安装目录将在程序退出后自动删除。\n" +
                        "• 桌面副本、下载目录副本和外置 U 盘救援盘未自动删除，请按需手动处理。\n" +
                        "• 服务/驱动和显示状态的恢复可能需要重启。\n\n现在重启电脑吗？（程序随后退出）",
                        "CMP 30HX", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes;
                    if (reboot) RebootNow();
                    Close();
                    return;
                }
                RefreshStatus();
            };
            bw.RunWorkerAsync();
        }

        private void OnConflictCheck()
        {
            if (_busy || _statusBusy) return;
            using (ConflictDialog dlg = new ConflictDialog(LogFromWorker))
            {
                dlg.ShowDialog(this);
            }
            RefreshStatus();
        }

        private void OnUsbRescue()
        {
            if (_busy || _statusBusy) return;
            if (!_installAllowed)
            {
                MessageBox.Show(this, "当前不能制作 U 盘启动盘。\n\n请先连接 CMP 30HX、安装可用驱动，并在 BIOS 中关闭 Secure Boot。",
                    "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!chkGen3.Checked && !chkRebar.Checked && !chkSm.Checked && !chkMedia.Checked && !chkDisplay.Checked)
            {
                MessageBox.Show(this, "请至少选择一项解锁功能后再制作 U 盘启动盘。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!RequireVbiosFileIfSelected()) return;
            bool systemInstalled = _lastStatus != null && _lastStatus.ToolInstalled;
            List<RemovableDriveInfo> drives = UsbRescue.ListRemovableDrives();
            if (drives.Count == 0)
            {
                MessageBox.Show(this, "未检测到可移动 U 盘。\n\n请插入 U 盘，确认它已在资源管理器中分配盘符，然后重试。",
                    "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            RemovableDriveInfo target = null;
            using (UsbRescueDialog dlg = new UsbRescueDialog(drives, systemInstalled))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                target = dlg.SelectedDrive;
            }
            if (target == null) return;

            EnvReport usbEnv = RunEnvironmentCheck(true, false);
            if (usbEnv.HasFail)
            {
                using (EnvCheckDialog dlg = new EnvCheckDialog(usbEnv))
                    dlg.ShowDialog(this);
                AppendLog("已取消：环境自检存在未通过项，未制作 U 盘。");
                return;
            }
            if (!ConfirmSmUnlockSafety()) return;
            if (!ConfirmDisplayCleaningSafety(true)) return;

            InstallOptions opt = new InstallOptions();
            opt.Gen3 = chkGen3.Checked;
            opt.ReBar = chkRebar.Checked;
            opt.Sm = chkSm.Checked;
            opt.Media = chkMedia.Checked;
            opt.Display = chkDisplay.Checked;
            opt.VbiosFilePath = rdoVbiosFile.Checked ? _vbiosFilePath : "";

            string confirm = "U 盘启动模式：只写入该 U 盘，不修改本机系统。\n\n" +
                             "即将格式化 " + target.Display + "。\n\n" +
                             "该 U 盘上的所有数据都会被清空，操作不可撤销。\n\n" +
                             "将写入的功能：" + DescribeOptions(opt) + "\n" +
                             "VBIOS 来源：" + (rdoVbiosFile.Checked ? "GPU-Z 导出文件 " + _vbiosFilePath : "NVAPI 自动读取") + "\n";
            if (usbEnv.HasWarn)
                confirm += "\n环境自检提醒（请确认已知悉）：\n" + EnvironmentWarningText(usbEnv) + "\n";
            if (!opt.Display)
                confirm += "\n警告：显示输出解锁已关闭。从该 U 盘启动时 30HX 不会点亮显示器，请确保有核显或第二显卡。\n";
            if (systemInstalled)
                confirm += "\n注意：本机当前已安装系统解锁，本模式不会移除它；拔掉 U 盘后仍会按现有系统安装生效。要恢复默认，请先执行“卸载 / 清理”。\n";
            else
                confirm += "\n本机当前未安装系统解锁：不会写入 ESP、注册表、计划任务或固件启动项；拔掉 U 盘并正常启动即为默认状态。\n" +
                           "注意：纯 U 盘模式不会安装 Windows 显示/Gen3 profile；进入 Windows 后显示输出和 Gen3 不生效（24 SM 与 8 GiB ReBAR 实测可保持）。\n";
            confirm += "\n确认继续制作 U 盘启动盘吗？";
            if (MessageBox.Show(this, confirm, "确认格式化 U 盘", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            _busy = true;
            UpdateButtons();
            lblAction.ForeColor = ColAccent;
            lblAction.Text = "正在写入 U 盘启动盘，请勿拔出 U 盘...";
            AppendLog("========== 开始制作 U 盘启动盘（只写 U 盘，不改本机系统） ==========");

            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try { UsbRescue.Create(target.Letter, opt, LogFromWorker); e.Result = null; }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                UpdateButtons();
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    AppendLog("U 盘启动盘制作失败: " + ex.Message);
                    lblAction.ForeColor = ColRed;
                    lblAction.Text = "U 盘启动盘制作失败: " + ex.Message;
                    MessageBox.Show(this, "制作 U 盘启动盘失败：\n\n" + ex.Message +
                        "\n\n详细信息已写入日志。\n请确认该 U 盘没有写保护，也没有被资源管理器或其他程序占用。",
                        "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    AppendLog("========== U 盘启动盘制作完成（本机系统未被修改） ==========");
                    lblAction.ForeColor = ColGreen;
                    lblAction.Text = "U 盘启动盘制作完成，本机系统未被修改。";
                    MessageBox.Show(this,
                        "U 盘启动盘制作完成。\n\n" +
                        "• 只写入了 U 盘：内部 ESP、GPU 注册表 profile/vbios、计划任务、本机安装目录和固件启动项均未被本次操作修改。\n" +
                        "• 请在关闭 Secure Boot 后，重启并从主板启动菜单选择该 U 盘的 UEFI 启动项；不选择该 U 盘则按原系统启动。\n" +
                        "• 启动链：旧版解锁 EFI → 显示解锁 EFI → 本机 Windows。\n" +
                        (systemInstalled
                            ? "• 注意：本机此前已安装系统解锁，本模式不会移除它；拔掉 U 盘后仍会按现有安装生效。要恢复默认，请先“卸载 / 清理”并重启。\n"
                            : "• 本机当前未安装系统解锁；拔掉 U 盘并正常启动即为默认状态。\n" +
                              "• 注意：纯 U 盘模式不安装 Windows 显示/Gen3 profile；进入 Windows 后显示输出和 Gen3 不生效（24 SM 与 8 GiB ReBAR 实测可保持）。\n") +
                        "• BitLocker 系统从 U 盘启动时可能要求输入恢复密钥。\n\n" +
                        "• 使用该 U 盘从 30HX 启动前，请先完全关机、断开电源，清洁并检查显示器与显卡的 DP/DVI 接口及线缆，确认无导电异物。\n" +
                        "• 构建日志与安全提示保存在 U 盘 Tools\\usb-build.log。\n\n" +
                        "可以安全弹出 U 盘。",
                        "U 盘启动盘制作完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            bw.RunWorkerAsync();
        }

        private void OnPickVbiosFile()
        {
            if (_busy || _statusBusy) return;
            string path;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 GPU-Z 导出的 VBIOS 文件";
                dlg.Filter = "GPU-Z VBIOS 导出文件 (*.rom;*.bin)|*.rom;*.bin|所有文件 (*.*)|*.*";
                dlg.CheckFileExists = true;
                dlg.Multiselect = false;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                path = dlg.FileName;
            }
            AppendLog("正在校验 VBIOS 文件: " + path);
            VbiosFileCheck check = VbiosSource.CheckFile(path);
            if (!check.Success)
            {
                AppendLog("VBIOS 文件校验失败: " + check.Error);
                MessageBox.Show(this,
                    "VBIOS 文件校验失败：\n\n" + check.Error +
                    "\n\n请确认在 GPU-Z 中选择了 NVIDIA CMP 30HX 并保存了完整的 BIOS 镜像（.rom/.bin）。",
                    "VBIOS 文件校验失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            _vbiosFilePath = path;
            _vbiosFileCheck = check;
            rdoVbiosFile.Checked = true;
            UpdateVbiosUi();
            lblAction.ForeColor = ColGreen;
            lblAction.Text = "已选择 VBIOS 文件: " + Path.GetFileName(path) + "；部署/U 盘构建将使用该文件。";
            AppendLog("VBIOS 文件校验通过: " + Path.GetFileName(path) + " (" + check.RawLength + " B), sha256=" +
                      check.RawSha256 + " ; " + check.Summary);
            MessageBox.Show(this,
                "VBIOS 文件校验通过。\n\n" +
                "文件: " + path + "\n" +
                "大小: " + check.RawLength + " B\n" +
                "原始 SHA-256: " + check.RawSha256 + "\n\n" +
                check.NormalizeDetail + "\n" +
                check.FwsecDetail + "\n" +
                "显示覆盖输出 SHA-256: " + check.OverrideSha256 + "\n\n" +
                "后续系统部署或 U 盘构建将使用该文件，不再通过 NVAPI 读取当前 VBIOS。",
                "VBIOS 文件校验通过", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnRunGpuZExtract()
        {
            if (_busy || _statusBusy) return;
            try
            {
                string gz = GpuZTool.EnsureExecutable();
                string instructions =
                    "使用内置 TechPowerUp GPU-Z 提取 VBIOS：\n\n" +
                    "1. 点击“确定”后将启动内置 GPU-Z。\n" +
                    "2. 在 GPU-Z 底部/显卡选择处确认选中 NVIDIA CMP 30HX（如有多张显卡）。\n" +
                    "3. 点击右上角相机图标（Save BIOS / 保存 BIOS 镜像）。\n" +
                    "4. 保存为 .rom/.bin 到任意目录（例如桌面），关闭 GPU-Z。\n" +
                    "5. 回到本工具点击“选择 .rom 文件...”，选中刚保存的文件。\n\n" +
                    "注意：GPU-Z 没有可用的自动保存命令行；本工具只启动它，不会自动点击其界面，也不会刷写或修改 VBIOS。\n" +
                    "GPU-Z 保存的是当前运行的 VBIOS 镜像；若本机已加载显示覆盖，导出的是覆盖镜像，工具会按幂等方式重建。";
                if (MessageBox.Show(this, instructions, "GPU-Z 提取 VBIOS",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
                    return;
                bool running = Process.GetProcessesByName("GPU-Z").Length > 0;
                if (!running)
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = gz;
                    psi.WorkingDirectory = Path.GetDirectoryName(gz);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    AppendLog("已启动内置 GPU-Z（" + gz + "）。请在 GPU-Z 中选择 CMP 30HX 并 Save BIOS 保存 .rom，然后点击“选择 .rom 文件...”。");
                }
                else
                {
                    AppendLog("检测到 GPU-Z 已在运行；请在其中选择 CMP 30HX 并 Save BIOS 保存 .rom，然后点击“选择 .rom 文件...”。");
                }
                lblAction.ForeColor = ColAccent;
                lblAction.Text = "在 GPU-Z 中保存 VBIOS 后，点击“选择 .rom 文件...”继续。";
            }
            catch (Exception ex)
            {
                AppendLog("无法启动内置 GPU-Z: " + ex.Message);
                MessageBox.Show(this, "无法启动内置 GPU-Z：" + ex.Message,
                    "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOpenGpuZ()
        {
            try
            {
                string gz = File.Exists(AppPaths.GpuZExe) ? AppPaths.GpuZExe : GpuZTool.EnsureExecutable();
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = gz;
                psi.WorkingDirectory = Path.GetDirectoryName(gz);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法启动 GPU-Z：" + ex.Message, "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOpenLog()
        {
            try
            {
                if (!File.Exists(AppPaths.InstallLog))
                {
                    MessageBox.Show(this, "还没有日志文件。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Process.Start("notepad.exe", AppPaths.InstallLog);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开日志：" + ex.Message, "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnReboot()
        {
            if (_busy) return;
            if (MessageBox.Show(this, "确定现在重启电脑吗？", "CMP 30HX", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                RebootNow();
        }

        private void RebootNow()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("shutdown.exe", "/r /t 5 /c \"CMP 30HX unlock\"");
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
                lblAction.Text = "5 秒后重启...";
                btnReboot.Enabled = false;
                btnInstall.Enabled = false;
                btnUsbRescue.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法执行重启：" + ex.Message + "\n请手动重启。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                MessageBox.Show(this, "正在执行部署/清理/U 盘制作操作，请等待完成后再关闭。", "CMP 30HX", MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
            }
        }
    }
}
