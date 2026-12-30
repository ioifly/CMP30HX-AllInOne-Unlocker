using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Cmp30HxAllInOne
{
    internal sealed class ConflictDialog : Form
    {
        private readonly Color ColBg = Color.FromArgb(20, 22, 27);
        private readonly Color ColPanel = Color.FromArgb(29, 32, 39);
        private readonly Color ColText = Color.FromArgb(228, 232, 238);
        private readonly Color ColDim = Color.FromArgb(150, 158, 170);
        private readonly Color ColAccent = Color.FromArgb(255, 145, 50);
        private readonly Color ColGreen = Color.FromArgb(70, 200, 125);
        private readonly Color ColRed = Color.FromArgb(238, 92, 82);
        private readonly Color ColOrange = Color.FromArgb(230, 172, 76);
        private readonly Color ColButton = Color.FromArgb(45, 50, 60);
        private readonly float _scale;
        private readonly Action<string> _logSink;

        private Label lblSummary;
        private ListView lv;
        private TextBox txtDetails;
        private Label lblStatus;
        private Button btnRescan;
        private Button btnClean;
        private Button btnRestore;
        private Button btnClose;
        private ConflictScanReport _report;
        private bool _busy;
        private bool _populating;

        private int S(int value) { return (int)Math.Round(value * _scale); }
        private Point Pt(int x, int y) { return new Point(S(x), S(y)); }
        private Size Sz(int w, int h) { return new Size(S(w), S(h)); }

        public ConflictDialog(Action<string> logSink)
        {
            _logSink = logSink;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) _scale = g.DpiX / 96f;
            Text = "40HX / P104 解锁软件冲突检测";
            ClientSize = Sz(860, 650);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = ColBg;
            ForeColor = ColText;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Panel accent = new Panel();
            accent.BackColor = ColAccent;
            accent.Location = new Point(0, 0);
            accent.Size = Sz(860, 4);
            Controls.Add(accent);

            Label title = new Label();
            title.Text = "40HX / P104 解锁软件冲突检测";
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold);
            title.ForeColor = ColAccent;
            title.AutoSize = true;
            title.Location = Pt(20, 12);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "检测启动项、ESP 文件、计划任务、服务、程序目录和状态数据；清除前自动备份，可随时还原。";
            sub.Font = new Font("Microsoft YaHei UI", 9.5f);
            sub.ForeColor = ColDim;
            sub.AutoSize = true;
            sub.Location = Pt(22, 48);
            Controls.Add(sub);

            lblSummary = new Label();
            lblSummary.AutoSize = false;
            lblSummary.AutoEllipsis = true;
            lblSummary.Font = new Font("Microsoft YaHei UI", 9.5f);
            lblSummary.ForeColor = ColDim;
            lblSummary.BackColor = ColBg;
            lblSummary.Location = Pt(22, 76);
            lblSummary.Size = Sz(816, 44);
            lblSummary.Text = "等待检测...";
            Controls.Add(lblSummary);

            lv = new ListView();
            lv.View = View.Details;
            lv.CheckBoxes = true;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.MultiSelect = false;
            lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lv.BackColor = ColPanel;
            lv.ForeColor = ColText;
            lv.BorderStyle = BorderStyle.FixedSingle;
            lv.Font = new Font("Microsoft YaHei UI", 9.5f);
            lv.Location = Pt(22, 126);
            lv.Size = Sz(816, 212);
            lv.ShowItemToolTips = true;
            lv.Columns.Add("组件", S(220));
            lv.Columns.Add("系列", S(60));
            lv.Columns.Add("与本项目冲突", S(112));
            lv.Columns.Add("残留 / 状态", S(395));
            lv.ItemChecked += OnItemChecked;
            lv.SelectedIndexChanged += OnSelectionChanged;
            Controls.Add(lv);

            txtDetails = new TextBox();
            txtDetails.Multiline = true;
            txtDetails.ReadOnly = true;
            txtDetails.ScrollBars = ScrollBars.Vertical;
            txtDetails.WordWrap = true;
            txtDetails.BorderStyle = BorderStyle.FixedSingle;
            txtDetails.BackColor = Color.FromArgb(12, 14, 18);
            txtDetails.ForeColor = Color.FromArgb(215, 220, 228);
            txtDetails.Font = new Font("Microsoft YaHei UI", 9f);
            txtDetails.Location = Pt(22, 346);
            txtDetails.Size = Sz(816, 210);
            Controls.Add(txtDetails);

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.AutoEllipsis = true;
            lblStatus.Font = new Font("Microsoft YaHei UI", 9f);
            lblStatus.ForeColor = ColDim;
            lblStatus.BackColor = ColBg;
            lblStatus.Location = Pt(22, 562);
            lblStatus.Size = Sz(816, 22);
            lblStatus.Text = "正在准备...";
            Controls.Add(lblStatus);

            btnRescan = MakeButton("重新检测", 22, 592, 110, 38, ColButton, ColText, false);
            btnClean = MakeButton("清除选中", 138, 592, 150, 38, ColAccent, Color.White, true);
            btnRestore = MakeButton("还原上次清理", 294, 592, 150, 38, ColButton, ColText, false);
            btnClose = MakeButton("关闭", 748, 592, 90, 38, ColButton, ColText, false);
            btnRescan.Click += delegate { StartScan(); };
            btnClean.Click += delegate { OnClean(); };
            btnRestore.Click += delegate { OnRestore(); };
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnRescan);
            Controls.Add(btnClean);
            Controls.Add(btnRestore);
            Controls.Add(btnClose);
            CancelButton = btnClose;
            FormClosing += OnFormClosing;
            Shown += delegate { StartScan(); };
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
            b.Font = new Font("Microsoft YaHei UI", bold ? 10f : 9.5f, bold ? FontStyle.Bold : FontStyle.Regular);
            b.UseVisualStyleBackColor = false;
            return b;
        }

        private void StartScan()
        {
            if (_busy) return;
            _busy = true;
            _report = null;
            lv.Items.Clear();
            txtDetails.Text = "";
            lblSummary.Text = "正在扫描计划任务、服务、UEFI 启动项、ESP 文件与程序目录...";
            lblStatus.ForeColor = ColAccent;
            lblStatus.Text = "正在检测，请稍候...";
            UpdateButtons();
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try { e.Result = ConflictScanner.Scan(); }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    lblStatus.ForeColor = ColRed;
                    lblStatus.Text = "检测失败: " + ex.Message;
                    txtDetails.Text = "检测失败：\r\n" + ex + "\r\n\r\n可以点击“重新检测”重试。";
                    UpdateButtons();
                    return;
                }
                _report = e.Result as ConflictScanReport;
                PopulateReport();
                UpdateButtons();
            };
            bw.RunWorkerAsync();
        }

        private void PopulateReport()
        {
            _populating = true;
            lv.BeginUpdate();
            try
            {
                lv.Items.Clear();
                if (_report == null) return;
                if (_report.Components.Count == 0)
                {
                    ListViewItem none = new ListViewItem("未发现 40HX / P104 解锁软件残留");
                    none.SubItems.Add("");
                    none.SubItems.Add("无");
                    none.SubItems.Add("未检测到启动项、ESP 文件、任务、服务、程序目录或状态数据");
                    none.ForeColor = ColDim;
                    none.Tag = null;
                    lv.Items.Add(none);
                }
                else
                {
                    foreach (ConflictComponent c in _report.Components)
                    {
                        ListViewItem it = new ListViewItem(c.Title);
                        it.SubItems.Add(c.Family);
                        it.SubItems.Add(c.ConflictText);
                        it.SubItems.Add(c.PresenceText + " · " + c.Artifacts.Count.ToString() + " 项" +
                            (c.CleanSupported ? "" : " · 仅检测"));
                        it.Tag = c;
                        if (c.ConflictLevel == "direct") it.ForeColor = ColRed;
                        else if (c.ConflictLevel == "potential") it.ForeColor = ColOrange;
                        else it.ForeColor = ColDim;
                        it.Checked = c.SelectedByDefault && c.CleanSupported;
                        lv.Items.Add(it);
                    }
                }
            }
            finally
            {
                lv.EndUpdate();
                _populating = false;
            }

            StringBuilder sb = new StringBuilder();
            if (_report != null)
            {
                sb.Append(_report.HardwareSummary);
                sb.Append("\r\n本项目配置: ");
                sb.Append(_report.ProjectInstalled ? "检测到已部署配置" : "未检测到部署配置");
                sb.Append("  |  发现组件 ");
                sb.Append(_report.Components.Count);
                sb.Append(" 个  |  直接冲突 ");
                sb.Append(CountLevel("direct"));
                sb.Append(" / 潜在冲突 ");
                sb.Append(CountLevel("potential"));
                sb.Append(" / 无直接冲突 ");
                sb.Append(CountLevel("none"));
                sb.Append("。默认只勾选直接冲突组件，其他残留可手动勾选。");
            }
            lblSummary.Text = sb.ToString();

            if (_report != null && _report.Components.Count == 0)
            {
                lblStatus.ForeColor = ColGreen;
                lblStatus.Text = "检测完成：未发现 40HX/P104 解锁软件残留。";
                txtDetails.Text = "本机未检测到 40HX 或 P104/P102/P106 系列解锁软件的启动项、ESP 文件、计划任务、服务、程序目录或状态数据。\r\n\r\n" +
                    _report.HardwareSummary + "\r\n\r\n" +
                    "如果仍怀疑有残留，可检查“程序目录”是否在未扫描到的自定义位置。";
            }
            else
            {
                lblStatus.ForeColor = ColDim;
                lblStatus.Text = "检测完成。勾选需要清除的组件，或使用“还原上次清理”。备份目录: " + ConflictCleaner.ConflictBackupRoot;
                if (lv.Items.Count > 0)
                {
                    lv.Items[0].Selected = true;
                    lv.Items[0].Focused = true;
                }
            }
        }

        private int CountLevel(string level)
        {
            if (_report == null) return 0;
            int n = 0;
            foreach (ConflictComponent c in _report.Components) if (c.ConflictLevel == level) n++;
            return n;
        }

        private void OnItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_populating) return;
            UpdateButtons();
        }

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            if (_populating) return;
            ListViewItem it = lv.FocusedItem;
            if (it == null && lv.SelectedItems.Count > 0) it = lv.SelectedItems[0];
            ConflictComponent c = it == null ? null : it.Tag as ConflictComponent;
            if (c == null)
            {
                if (_report != null && _report.Components.Count == 0)
                    txtDetails.Text = "未发现 40HX / P104 解锁软件残留。\r\n\r\n" + _report.HardwareSummary;
                else
                    txtDetails.Text = "请选择一个组件查看详情。";
                return;
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(c.Title + "  [" + c.Family + "]");
            sb.AppendLine("与本项目: " + c.ConflictText);
            sb.AppendLine("原因: " + c.ConflictReason);
            sb.AppendLine("可自动清除: " + (c.CleanSupported ? "是（整项备份后清除）" : "否（仅检测）"));
            sb.AppendLine();
            sb.AppendLine("发现项 (" + c.Artifacts.Count + "):");
            foreach (ConflictArtifact a in c.Artifacts)
            {
                sb.Append("  • [").Append(a.KindLabel).Append("] ").Append(a.Description);
                if (!string.IsNullOrEmpty(a.Location) && !string.Equals(a.Description, a.Location, StringComparison.Ordinal))
                    sb.Append("  @ ").Append(a.Location);
                if (a.Ops.Count > 0) sb.Append("  [可清除]");
                sb.AppendLine();
                if (!string.IsNullOrEmpty(a.ConflictNote))
                    sb.AppendLine("      " + a.ConflictNote);
                foreach (ConflictCleanupOp op in a.Ops)
                {
                    if (op.Kind == ConflictOpKind.Boot)
                        sb.AppendLine("      将删除固件启动项 Boot" + int.Parse(op.Target).ToString("X4") + "，并更新 BootOrder/BootNext。");
                    else if (op.Kind == ConflictOpKind.Task)
                        sb.AppendLine("      将停止并删除计划任务: " + op.Target2 + op.Target + "。");
                    else if (op.Kind == ConflictOpKind.Service)
                        sb.AppendLine("      将停止并删除服务: " + op.Target + "。");
                    else if (op.Kind == ConflictOpKind.Dir)
                        sb.AppendLine("      将备份并删除目录: " + op.Target + "。");
                    else if (op.Kind == ConflictOpKind.File)
                        sb.AppendLine("      将备份并删除文件: " + op.Target + "。");
                    else if (op.Kind == ConflictOpKind.BootFallback)
                        sb.AppendLine("      将校验 40HX 的 bootx64.efi.40hx.bak 关系，并恢复/清理默认回退文件。");
                    else if (op.Kind == ConflictOpKind.RegKey)
                        sb.AppendLine("      将备份并删除注册表键: " + op.Target + "。");
                    else if (op.Kind == ConflictOpKind.RegValue)
                        sb.AppendLine("      将备份并删除注册表值: " + op.Hive + "\\" + op.Target + "\\" + op.Target2 + "。");
                }
            }
            if (c.Warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("注意:");
                foreach (string w in c.Warnings) sb.AppendLine("  " + w);
            }
            txtDetails.Text = sb.ToString();
        }

        private void OnClean()
        {
            if (_busy) return;
            List<ConflictComponent> selected = new List<ConflictComponent>();
            foreach (ListViewItem it in lv.Items)
            {
                ConflictComponent c = it.Tag as ConflictComponent;
                if (it.Checked && c != null && c.CleanSupported) selected.Add(c);
            }
            if (selected.Count == 0)
            {
                MessageBox.Show(this, "请先勾选至少一个可清除的组件。", "冲突检测",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!Installer.IsAdministrator())
            {
                MessageBox.Show(this, "需要以管理员身份运行本程序才能清除冲突组件。", "冲突检测",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            StringBuilder msg = new StringBuilder();
            msg.AppendLine("将清除以下组件的已知残留：");
            foreach (ConflictComponent c in selected)
                msg.AppendLine("  • " + c.Title + "（" + c.ConflictText + "，" + c.Artifacts.Count + " 项）");
            msg.AppendLine();
            msg.AppendLine("涉及的项目可能包括 UEFI 启动项、ESP 文件、共享日志、计划任务、服务/驱动、注册表键、程序目录和状态目录。");
            msg.AppendLine("40HX 的默认启动回退（.40hx.bak）会按校验结果还原；进程会被停止，相关程序请先关闭。");
            msg.AppendLine("清除前会把删除项备份到：");
            msg.AppendLine(ConflictCleaner.ConflictBackupRoot);
            msg.AppendLine("清除后可在本窗口使用“还原上次清理”撤销；卸载本工具时这些备份会一并删除。");
            msg.AppendLine();
            msg.AppendLine("部分服务/启动项变更可能需要重启。是否继续？");
            if (MessageBox.Show(this, msg.ToString(), "确认清除冲突组件", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            _busy = true;
            lblStatus.ForeColor = ColAccent;
            lblStatus.Text = "正在清除选中组件，请稍候...";
            UpdateButtons();
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try
                {
                    e.Result = ConflictCleaner.Clean(selected, MakeWorkerLogger());
                }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    lblStatus.ForeColor = ColRed;
                    lblStatus.Text = "清除失败: " + ex.Message;
                    MessageBox.Show(this, "清除失败：\n\n" + ex.Message, "冲突检测", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    UpdateButtons();
                    return;
                }
                ConflictCleanupResult result = e.Result as ConflictCleanupResult;
                if (result != null)
                {
                    StringBuilder done = new StringBuilder();
                    done.AppendLine(result.Success ? "冲突组件清除完成。" : "冲突组件清除完成，但有项目失败。");
                    done.AppendLine();
                    done.AppendLine(result.Summary);
                    done.AppendLine("备份目录: " + result.BackupDir);
                    int shown = 0;
                    foreach (string m in result.Messages)
                    {
                        if (shown >= 12) { done.AppendLine("...其他消息见 install.log。"); break; }
                        done.AppendLine("• " + m);
                        shown++;
                    }
                    done.AppendLine();
                    done.AppendLine("如需恢复，可点击“还原上次清理”。");
                    lblStatus.Text = result.Summary;
                    MessageBox.Show(this, done.ToString(), "冲突检测", MessageBoxButtons.OK,
                        result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
                UpdateButtons();
                StartScan();
            };
            bw.RunWorkerAsync();
        }

        private void OnRestore()
        {
            if (_busy) return;
            ConflictBackupInfo latest = ConflictCleaner.GetLatestBackup();
            if (latest == null)
            {
                MessageBox.Show(this, "没有找到可以还原的冲突清理备份。", "冲突检测",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string created = string.IsNullOrEmpty(latest.Created) ? latest.Directory : latest.Created;
            string msg = "将还原最近一次冲突清理：\n\n" +
                         "时间: " + created + "\n" +
                         "组件: " + string.Join("、", latest.Components.ToArray()) + "\n" +
                         "备份目录: " + latest.Directory + "\n\n" +
                         "会还原备份中的文件、目录、计划任务、服务/注册表键、启动注册表值和 UEFI 启动项，可能覆盖当前同名项。\n" +
                         "还原服务后可能需要重启才能恢复运行。\n\n是否继续？";
            if (MessageBox.Show(this, msg, "确认还原上次清理", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _busy = true;
            lblStatus.ForeColor = ColAccent;
            lblStatus.Text = "正在还原上次冲突清理...";
            UpdateButtons();
            BackgroundWorker bw = new BackgroundWorker();
            bw.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                try { e.Result = ConflictCleaner.RestoreLatest(MakeWorkerLogger()); }
                catch (Exception ex) { e.Result = ex; }
            };
            bw.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                _busy = false;
                Exception ex = e.Result as Exception;
                if (ex != null)
                {
                    lblStatus.ForeColor = ColRed;
                    lblStatus.Text = "还原失败: " + ex.Message;
                    MessageBox.Show(this, "还原失败：\n\n" + ex.Message, "冲突检测", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    UpdateButtons();
                    return;
                }
                ConflictCleanupResult result = e.Result as ConflictCleanupResult;
                if (result != null)
                {
                    MessageBox.Show(this, (result.Success ? "还原完成。" : "还原完成，但有项目失败。") + "\n\n" + result.Summary,
                        "冲突检测", MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                    lblStatus.Text = result.Summary;
                }
                UpdateButtons();
                StartScan();
            };
            bw.RunWorkerAsync();
        }

        private Action<string> MakeWorkerLogger()
        {
            return delegate(string message)
            {
                if (_logSink != null) _logSink(message);
                try
                {
                    if (IsHandleCreated && !IsDisposed)
                    {
                        BeginInvoke(new Action(delegate
                        {
                            if (!IsDisposed && lblStatus != null) lblStatus.Text = message;
                        }));
                    }
                }
                catch { }
            };
        }

        private void UpdateButtons()
        {
            if (btnRescan == null) return;
            bool anyChecked = false;
            foreach (ListViewItem it in lv.Items)
            {
                ConflictComponent c = it.Tag as ConflictComponent;
                if (it.Checked && c != null && c.CleanSupported) { anyChecked = true; break; }
            }
            btnRescan.Enabled = !_busy;
            bool cleanEnabled = !_busy && anyChecked;
            btnClean.Enabled = cleanEnabled;
            btnClean.BackColor = cleanEnabled ? ColAccent : Color.FromArgb(55, 58, 65);
            btnClean.ForeColor = cleanEnabled ? Color.White : ColDim;
            btnRestore.Enabled = !_busy && ConflictCleaner.HasBackup();
            btnClose.Enabled = !_busy;
            lv.Enabled = !_busy;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                MessageBox.Show(this, "正在检测或清除，请等待当前操作完成。", "冲突检测",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
            }
        }
    }
}
