using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Cmp30HxAllInOne
{
    internal sealed class UsbRescueDialog : Form
    {
        private readonly Color ColBg = Color.FromArgb(29, 32, 39);
        private readonly Color ColText = Color.FromArgb(228, 232, 238);
        private readonly Color ColDim = Color.FromArgb(150, 158, 170);
        private readonly Color ColAccent = Color.FromArgb(255, 145, 50);
        private readonly Color ColRed = Color.FromArgb(238, 92, 82);
        private readonly Color ColButton = Color.FromArgb(45, 50, 60);
        private readonly float _scale;

        private ComboBox cboDrives;
        private CheckBox chkConfirm;
        private Button btnOk;
        private Button btnCancel;

        public RemovableDriveInfo SelectedDrive
        {
            get { return cboDrives == null ? null : cboDrives.SelectedItem as RemovableDriveInfo; }
        }

        public UsbRescueDialog(IList<RemovableDriveInfo> drives)
            : this(drives, false)
        {
        }

        public UsbRescueDialog(IList<RemovableDriveInfo> drives, bool systemInstalled)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }
            Text = "制作 U 盘启动 / 救援盘";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = Sz(600, 452);
            BackColor = ColBg;
            ForeColor = ColText;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;

            Label title = new Label();
            title.Text = "制作 U 盘启动 / 救援盘";
            title.Location = Pt(24, 18);
            title.Size = Sz(552, 30);
            title.Font = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold);
            title.ForeColor = ColAccent;
            title.BackColor = Color.Transparent;
            Controls.Add(title);

            Label desc = new Label();
            desc.Text = "只写入所选 U 盘：解锁 EFI 链、显示 EFI、功能开关和 Windows Boot Manager 副本。\r\n" +
                        "不写内部 ESP、GPU 注册表 profile/vbios、计划任务或固件启动项（含 BootOrder/BootNext）。\r\n" +
                        "启动顺序：旧版解锁 EFI → 显示解锁 EFI → 本机 Windows。\r\n" +
                        (systemInstalled
                            ? "注意：本机已安装系统解锁；本模式不会移除它，拔盘后仍按现有安装生效。恢复默认需先“卸载 / 清理”并重启。\r\n" +
                              "本机已有 profile/任务会继续生效。"
                            : "本机未安装系统解锁；拔盘正常启动即默认。\r\n" +
                              "纯 U 盘模式在 Windows 内不启用显示输出与 Gen3（需系统 profile）；24 SM/8 GiB ReBAR 实测可保持。");
            desc.Location = Pt(24, 56);
            desc.Size = Sz(552, 112);
            desc.Font = new Font("Microsoft YaHei UI", 8.5f);
            desc.ForeColor = systemInstalled ? ColRed : ColDim;
            desc.BackColor = Color.Transparent;
            Controls.Add(desc);

            Label driveLabel = new Label();
            driveLabel.Text = "目标 U 盘（仅列出可移动磁盘）";
            driveLabel.Location = Pt(24, 176);
            driveLabel.Size = Sz(552, 20);
            driveLabel.ForeColor = ColText;
            driveLabel.BackColor = Color.Transparent;
            Controls.Add(driveLabel);

            cboDrives = new ComboBox();
            cboDrives.Location = Pt(24, 200);
            cboDrives.Size = Sz(552, 28);
            cboDrives.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDrives.FlatStyle = FlatStyle.Flat;
            cboDrives.BackColor = ColButton;
            cboDrives.ForeColor = ColText;
            if (drives != null)
            {
                foreach (RemovableDriveInfo d in drives) cboDrives.Items.Add(d);
            }
            if (cboDrives.Items.Count == 1) cboDrives.SelectedIndex = 0;
            Controls.Add(cboDrives);

            Label warning = new Label();
            warning.Text = "警告：格式化将清空所选 U 盘的全部数据，请先备份。";
            warning.Location = Pt(24, 240);
            warning.Size = Sz(552, 24);
            warning.Font = new Font("Microsoft YaHei UI", 9f);
            warning.ForeColor = ColRed;
            warning.BackColor = Color.Transparent;
            Controls.Add(warning);

            chkConfirm = new CheckBox();
            chkConfirm.Text = "我已备份数据，并确认将所选 U 盘格式化为 FAT32。";
            chkConfirm.Location = Pt(24, 274);
            chkConfirm.Size = Sz(552, 26);
            chkConfirm.ForeColor = ColText;
            chkConfirm.BackColor = ColBg;
            Controls.Add(chkConfirm);

            Label foot = new Label();
            foot.Text = "启动前请关闭 Secure Boot。BitLocker 系统从 U 盘启动时可能要求输入恢复密钥。\r\n" +
                        "FAT32 单文件上限 4 GB；仅使用当前显卡 VBIOS 构建，更换 VBIOS 后需重新制作。";
            foot.Location = Pt(24, 306);
            foot.Size = Sz(552, 74);
            foot.Font = new Font("Microsoft YaHei UI", 8.5f);
            foot.ForeColor = ColDim;
            foot.BackColor = Color.Transparent;
            Controls.Add(foot);

            btnCancel = MakeButton("取消", 326, 404, 90, 36, ColButton, ColText, false);
            btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(btnCancel);

            btnOk = MakeButton("格式化并制作", 426, 404, 150, 36, ColAccent, Color.White, true);
            btnOk.Enabled = false;
            Controls.Add(btnOk);

            CancelButton = btnCancel;
            AcceptButton = btnOk;

            cboDrives.SelectedIndexChanged += delegate { UpdateOk(); };
            chkConfirm.CheckedChanged += delegate { UpdateOk(); };
            btnOk.Click += delegate
            {
                if (cboDrives.SelectedItem == null || !chkConfirm.Checked) return;
                DialogResult = DialogResult.OK;
                Close();
            };
            UpdateOk();
        }

        private Point Pt(int x, int y)
        {
            return new Point((int)Math.Round(x * _scale), (int)Math.Round(y * _scale));
        }

        private Size Sz(int w, int h)
        {
            return new Size((int)Math.Round(w * _scale), (int)Math.Round(h * _scale));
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
            b.Font = new Font("Microsoft YaHei UI", bold ? 9.5f : 9f, bold ? FontStyle.Bold : FontStyle.Regular);
            b.UseVisualStyleBackColor = false;
            return b;
        }

        private void UpdateOk()
        {
            bool enable = chkConfirm.Checked && cboDrives.SelectedItem != null;
            btnOk.Enabled = enable;
            btnOk.BackColor = enable ? ColAccent : ColButton;
            btnOk.ForeColor = enable ? Color.White : ColDim;
        }
    }
}
