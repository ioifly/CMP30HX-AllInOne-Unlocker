using System;
using System.Drawing;
using System.Windows.Forms;

namespace Cmp30HxAllInOne
{
    internal sealed class EnvCheckDialog : Form
    {
        private readonly float _scale;

        private int S(int value) { return (int)Math.Round(value * _scale); }
        private Point Pt(int x, int y) { return new Point(S(x), S(y)); }
        private Size Sz(int w, int h) { return new Size(S(w), S(h)); }

        public EnvCheckDialog(EnvReport report)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                _scale = g.DpiX / 96f;
            }
            Text = "CMP 30HX 环境自检";
            ClientSize = Sz(760, 560);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(29, 32, 39);
            ForeColor = Color.FromArgb(228, 232, 238);
            Font = new Font("Microsoft YaHei UI", 9.5f);

            Label title = new Label();
            title.AutoSize = false;
            title.Location = Pt(18, 14);
            title.Size = Sz(724, 30);
            title.Font = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold);
            if (report != null && report.HasFail)
            {
                title.Text = "环境自检存在未通过项，请先处理";
                title.ForeColor = Color.FromArgb(255, 125, 116);
            }
            else if (report != null && report.HasWarn)
            {
                title.Text = "环境可用，但有提醒项";
                title.ForeColor = Color.FromArgb(255, 188, 95);
            }
            else
            {
                title.Text = "环境自检全部通过";
                title.ForeColor = Color.FromArgb(95, 215, 150);
            }
            Controls.Add(title);

            TextBox text = new TextBox();
            text.Multiline = true;
            text.ReadOnly = true;
            text.ScrollBars = ScrollBars.Vertical;
            text.WordWrap = true;
            text.BackColor = Color.FromArgb(20, 22, 27);
            text.ForeColor = Color.FromArgb(228, 232, 238);
            text.BorderStyle = BorderStyle.FixedSingle;
            text.Font = new Font("Microsoft YaHei UI", 9.5f);
            text.Location = Pt(18, 52);
            text.Size = Sz(724, 452);
            text.Text = report == null ? "" : report.ToDisplayText();
            Controls.Add(text);

            Button ok = new Button();
            ok.Text = "关闭";
            ok.Location = Pt(652, 516);
            ok.Size = Sz(90, 30);
            ok.FlatStyle = FlatStyle.Flat;
            ok.BackColor = Color.FromArgb(45, 50, 60);
            ok.ForeColor = Color.FromArgb(228, 232, 238);
            ok.FlatAppearance.BorderSize = 0;
            ok.DialogResult = DialogResult.OK;
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
        }
    }
}
