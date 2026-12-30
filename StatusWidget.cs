using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Reflection;

[assembly: AssemblyTitle("503token 状态提示")]
[assembly: AssemblyDescription("工作站状态提示与置顶小工具")]
[assembly: AssemblyProduct("503token 状态提示")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace StatusWidget503
{
    // A button without the dotted keyboard-focus outline; the widget has no
    // text fields and uses TabStop=false everywhere, so the focus cue is noise.
    internal sealed class CleanButton : Button
    {
        protected override bool ShowFocusCues
        {
            get { return false; }
        }
    }

    // A compact, high-contrast checkbox that sits naturally on the dark header.
    internal sealed class PinCheckBox : CheckBox
    {
        private bool hovering;

        public PinCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int box = Math.Max(14, (int)(Font.Height * 0.78F));
            if (box > Height - 6) box = Math.Max(10, Height - 6);
            Rectangle boxRect = new Rectangle(2, (Height - box) / 2, box, box);
            using (GraphicsPath path = RoundedBox(boxRect, Math.Max(3, box / 5)))
            {
                if (Checked)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(96, 165, 250)))
                        e.Graphics.FillPath(fill, path);
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(30, 41, 59)))
                        e.Graphics.FillPath(fill, path);
                    Color borderColor = hovering ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
                    using (Pen pen = new Pen(borderColor, Math.Max(1.5F, box / 14F)))
                        e.Graphics.DrawPath(pen, path);
                }
            }
            if (Checked)
            {
                using (Pen tick = new Pen(Color.White, Math.Max(2.0F, box / 8F)))
                {
                    tick.StartCap = LineCap.Round;
                    tick.EndCap = LineCap.Round;
                    tick.LineJoin = LineJoin.Round;
                    Point[] pts = new Point[]
                    {
                        new Point(boxRect.X + (int)(box * 0.22F), boxRect.Y + (int)(box * 0.53F)),
                        new Point(boxRect.X + (int)(box * 0.43F), boxRect.Y + (int)(box * 0.73F)),
                        new Point(boxRect.X + (int)(box * 0.80F), boxRect.Y + (int)(box * 0.28F))
                    };
                    e.Graphics.DrawLines(tick, pts);
                }
            }
            Rectangle textRect = new Rectangle(boxRect.Right + 7, 0, Width - boxRect.Right - 9, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovering = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovering = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        private static GraphicsPath RoundedBox(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, @"Local\503TokenStatusWidget.Single", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("状态提示已经在运行中。", "503token 状态提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new StatusForm());
            }
        }
    }

    internal sealed class StatusForm : Form
    {
        private static readonly string[] StatusTexts = new string[]
        {
            "工作中 - 可用 - 但请勿关机！",
            "空闲中或可关机",
            "工作中-请勿动！勿关机！"
        };

        private static readonly string[] ButtonTexts = new string[]
        {
            "工作中 · 可用",
            "空闲 · 可关机",
            "工作中 · 勿动"
        };

        private static readonly Color[] AccentColors = new Color[]
        {
            Color.FromArgb(245, 158, 11),   // amber
            Color.FromArgb(16, 185, 129),   // emerald
            Color.FromArgb(239, 68, 68)     // red
        };

        private static readonly Color[] TextColors = new Color[]
        {
            Color.FromArgb(253, 230, 138),
            Color.FromArgb(110, 231, 183),
            Color.FromArgb(254, 202, 202)
        };

        private const int DefaultState = 1; // 空闲中或可关机
        private const string RunValueName = "503token状态提示";
        private readonly Color BackgroundColor = Color.FromArgb(15, 23, 42);
        private readonly Color MutedColor = Color.FromArgb(148, 163, 184);
        private readonly Color InactiveButtonColor = Color.FromArgb(30, 41, 59);
        private readonly Color InactiveTextColor = Color.FromArgb(203, 213, 225);

        private Label titleLabel;
        private Label statusLabel;
        private Label hintLabel;
        private Button closeButton;
        private CheckBox pinCheck;
        private CheckBox autoStartCheck;
        private Button[] stateButtons;
        private ToolTip toolTip;
        private int currentState = DefaultState;
        private bool isPinned = true;
        private bool initialPinned = true;
        private bool initialAutoStart = true;
        private float uiScale = 1F;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr minSize, IntPtr maxSize);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 2;

        public StatusForm()
        {
            LoadSettings();
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(430, 158);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = !initialPinned;
            TopMost = initialPinned;
            Text = "503token 状态提示";
            BackColor = BackgroundColor;
            ForeColor = Color.White;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 5000;
            toolTip.InitialDelay = 350;
            toolTip.ReshowDelay = 100;

            titleLabel = new Label();
            titleLabel.AutoSize = false;
            titleLabel.Location = new Point(16, 11);
            titleLabel.Size = new Size(184, 20);
            titleLabel.Text = "503TOKEN  ·  工作站状态";
            titleLabel.Font = MakeFont(9.0F, FontStyle.Bold);
            titleLabel.ForeColor = MutedColor;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.MouseDown += DragMouseDown;
            Controls.Add(titleLabel);

            closeButton = new CleanButton();
            closeButton.AutoSize = false;
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 65, 85);
            closeButton.BackColor = BackgroundColor;
            closeButton.ForeColor = MutedColor;
            closeButton.Font = MakeFont(11.0F, FontStyle.Bold);
            closeButton.Location = new Point(394, 6);
            closeButton.Size = new Size(28, 26);
            closeButton.Text = "×";
            closeButton.TabStop = false;
            closeButton.AccessibleName = "退出状态提示（会先确认）";
            closeButton.MouseEnter += delegate { closeButton.ForeColor = Color.White; };
            closeButton.MouseLeave += delegate { closeButton.ForeColor = MutedColor; };
            closeButton.Click += delegate { Close(); };
            Controls.Add(closeButton);
            toolTip.SetToolTip(closeButton, "退出（会弹出确认）");

            // 默认勾选 = 默认置顶显示。用户取消勾选后即为可被其他窗口遮挡的普通窗口。
            pinCheck = new PinCheckBox();
            pinCheck.AutoSize = false;
            pinCheck.Appearance = Appearance.Normal;
            pinCheck.ThreeState = false;
            pinCheck.FlatStyle = FlatStyle.Flat;
            pinCheck.Checked = initialPinned;
            pinCheck.Text = "置顶显示";
            pinCheck.Font = MakeFont(9.0F, FontStyle.Regular);
            pinCheck.ForeColor = Color.FromArgb(226, 232, 240);
            pinCheck.BackColor = BackgroundColor;
            pinCheck.CheckAlign = ContentAlignment.MiddleLeft;
            pinCheck.TextAlign = ContentAlignment.MiddleLeft;
            pinCheck.Location = new Point(206, 8);
            pinCheck.Size = new Size(96, 24);
            pinCheck.TabStop = false;
            pinCheck.AccessibleName = "置顶显示：勾选时窗口始终在最前，取消勾选后可被其他窗口遮挡";
            pinCheck.CheckedChanged += delegate { ApplyPinMode(); SaveSettings(); };
            Controls.Add(pinCheck);
            toolTip.SetToolTip(pinCheck, "置顶显示：勾选时窗口始终在最前；取消勾选后可像普通窗口一样被其他窗口遮挡");

            autoStartCheck = new PinCheckBox();
            autoStartCheck.AutoSize = false;
            autoStartCheck.Appearance = Appearance.Normal;
            autoStartCheck.ThreeState = false;
            autoStartCheck.FlatStyle = FlatStyle.Flat;
            autoStartCheck.Checked = initialAutoStart;
            autoStartCheck.Text = "开机自启动";
            autoStartCheck.Font = MakeFont(9.0F, FontStyle.Regular);
            autoStartCheck.ForeColor = Color.FromArgb(226, 232, 240);
            autoStartCheck.BackColor = BackgroundColor;
            autoStartCheck.CheckAlign = ContentAlignment.MiddleLeft;
            autoStartCheck.TextAlign = ContentAlignment.MiddleLeft;
            autoStartCheck.Location = new Point(276, 8);
            autoStartCheck.Size = new Size(100, 24);
            autoStartCheck.TabStop = false;
            autoStartCheck.AccessibleName = "开机自启动：勾选后登录 Windows 时自动运行本工具";
            autoStartCheck.CheckedChanged += delegate { UpdateCheckBoxColors(); ApplyAutoStart(); SaveSettings(); };
            Controls.Add(autoStartCheck);
            toolTip.SetToolTip(autoStartCheck, "开机自启动：勾选后登录 Windows 时自动运行；取消后下次登录不会自动运行");

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.Location = new Point(35, 35);
            statusLabel.Size = new Size(382, 42);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Font = MakeFont(19.0F, FontStyle.Bold);
            statusLabel.BackColor = Color.Transparent;
            statusLabel.MouseDown += DragMouseDown;
            Controls.Add(statusLabel);

            stateButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                Button b = new CleanButton();
                int idx = i;
                b.AutoSize = false;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.Location = new Point(18 + i * 134, 95);
                b.Size = new Size(126, 28);
                b.Text = ButtonTexts[i];
                b.Font = MakeFont(9.0F, FontStyle.Regular);
                b.TabStop = false;
                b.UseVisualStyleBackColor = false;
                b.Click += delegate { SetState(idx); };
                b.Region = ToRegion(RoundRect(new Rectangle(0, 0, b.Width, b.Height), 8));
                Controls.Add(b);
                stateButtons[i] = b;
                toolTip.SetToolTip(b, "切换为：" + StatusTexts[i]);
            }

            // 放在三个状态按钮下方并居中显示。
            hintLabel = new Label();
            hintLabel.AutoSize = false;
            hintLabel.Location = new Point(0, 125);
            hintLabel.Size = new Size(430, 22);
            hintLabel.TextAlign = ContentAlignment.MiddleCenter;
            hintLabel.Text = "↑ 点击上方三个按钮可切换状态";
            hintLabel.Font = MakeFont(10.0F, FontStyle.Regular);
            hintLabel.ForeColor = Color.FromArgb(125, 140, 160);
            hintLabel.BackColor = Color.Transparent;
            hintLabel.MouseDown += DragMouseDown;
            Controls.Add(hintLabel);

            MouseDown += DragMouseDown;
            FormClosing += OnWidgetClosing;
            FormClosed += OnWidgetClosed;
            Load += delegate
            {
                ApplyDpiScale();
                ApplyWindowRegion();
                RestorePosition();
                SetState(DefaultState);
                ApplyPinMode();
                ApplyAutoStart();
                SaveSettings();
                BeginInvoke(new MethodInvoker(TrimWorkingSet));
            };
            Resize += delegate { ApplyWindowRegion(); };
        }

        private static Font MakeFont(float size, FontStyle style)
        {
            try { return new Font("Microsoft YaHei UI", size, style); }
            catch
            {
                try { return new Font("Microsoft YaHei", size, style); }
                catch { return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style); }
            }
        }

        private static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (radius <= 0 || r.Width <= d || r.Height <= d)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static Region ToRegion(GraphicsPath path)
        {
            using (path)
            {
                return new Region(path);
            }
        }

        private int S(int logicalPixels)
        {
            return (int)Math.Round(logicalPixels * uiScale);
        }

        private void ApplyDpiScale()
        {
            // WinForms on .NET Framework 4.x can leave point-sized fonts at the
            // physical DPI while keeping control bounds at 96-DPI pixels.
            // Scale the layout explicitly so the widget looks identical at 100–200%.
            try { uiScale = GetDpiForWindow(Handle) / 96F; }
            catch { uiScale = 1F; }
            if (uiScale < 1F) uiScale = 1F;
            if (uiScale > 3F) uiScale = 3F;

            SuspendLayout();
            ClientSize = new Size(S(430), S(158));
            titleLabel.Bounds = new Rectangle(S(16), S(11), S(168), S(20));
            closeButton.Bounds = new Rectangle(S(394), S(6), S(28), S(26));
            pinCheck.Bounds = new Rectangle(S(188), S(8), S(86), S(24));
            autoStartCheck.Bounds = new Rectangle(S(276), S(8), S(100), S(24));
            statusLabel.Bounds = new Rectangle(S(35), S(35), S(382), S(42));
            hintLabel.Bounds = new Rectangle(S(0), S(125), S(430), S(22));
            for (int i = 0; i < stateButtons.Length; i++)
            {
                Button b = stateButtons[i];
                b.Bounds = new Rectangle(S(18 + i * 134), S(95), S(126), S(28));
                Region old = b.Region;
                b.Region = ToRegion(RoundRect(new Rectangle(0, 0, b.Width, b.Height), S(8)));
                if (old != null) old.Dispose();
            }
            ResumeLayout();
            Invalidate();
        }

        private void ApplyWindowRegion()
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            using (GraphicsPath path = RoundRect(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 13))
            {
                Region newRegion = new Region(path);
                Region old = Region;
                Region = newRegion;
                if (old != null) old.Dispose();
            }
        }

        private void RestorePosition()
        {
            int x = -1, y = -1;
            bool loaded = false;
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "503token-status-widget");
                string file = Path.Combine(dir, "position.ini");
                if (File.Exists(file))
                {
                    string[] parts = File.ReadAllText(file).Trim().Split(',');
                    if (parts.Length == 2 &&
                        int.TryParse(parts[0], out x) && int.TryParse(parts[1], out y))
                    {
                        Rectangle candidate = new Rectangle(x, y, Width, Height);
                        foreach (Screen s in Screen.AllScreens)
                        {
                            if (s.WorkingArea.Contains(candidate))
                            {
                                loaded = true;
                                break;
                            }
                        }
                    }
                }
            }
            catch { loaded = false; }

            if (!loaded)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                x = wa.Right - Width - S(22);
                y = wa.Bottom - Height - S(18);
                if (x < wa.Left) x = wa.Left;
                if (y < wa.Top) y = wa.Top;
            }
            Location = new Point(x, y);
        }

        private void SavePosition()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "503token-status-widget");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "position.ini"), Location.X + "," + Location.Y);
            }
            catch { }
        }

        private void SetState(int idx)
        {
            if (idx < 0 || idx > 2) return;
            currentState = idx;
            Color accent = AccentColors[idx];
            statusLabel.Text = StatusTexts[idx];
            statusLabel.ForeColor = TextColors[idx];
            for (int i = 0; i < stateButtons.Length; i++)
            {
                Button b = stateButtons[i];
                if (i == idx)
                {
                    b.BackColor = accent;
                    b.ForeColor = Color.FromArgb(10, 18, 28);
                    b.Font = MakeFont(9.0F, FontStyle.Bold);
                    b.FlatAppearance.MouseOverBackColor = Lighten(accent, 0.12F);
                }
                else
                {
                    b.BackColor = InactiveButtonColor;
                    b.ForeColor = InactiveTextColor;
                    b.Font = MakeFont(9.0F, FontStyle.Regular);
                    b.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 65, 85);
                }
            }
            Invalidate();
        }

        private void ApplyPinMode()
        {
            bool pinned = pinCheck.Checked;
            isPinned = pinned;
            try
            {
                TopMost = isPinned;
                // 可被遮挡（非置顶）时在任务栏显示按钮，方便被其他窗口遮挡后找回来。
                if (ShowInTaskbar == isPinned) ShowInTaskbar = !isPinned;
                if (IsHandleCreated) ApplyWindowRegion();
            }
            catch { }
            UpdateCheckBoxColors();
        }

        private void UpdateCheckBoxColors()
        {
            Color active = Color.FromArgb(226, 232, 240);
            pinCheck.ForeColor = pinCheck.Checked ? active : MutedColor;
            autoStartCheck.ForeColor = autoStartCheck.Checked ? active : MutedColor;
            pinCheck.Invalidate();
            autoStartCheck.Invalidate();
        }

        private static string SettingsFilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "503token-status-widget", "settings.ini");
            }
        }

        private void LoadSettings()
        {
            initialPinned = true;
            initialAutoStart = true;
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    foreach (string line in File.ReadAllLines(SettingsFilePath))
                    {
                        string[] parts = line.Split('=');
                        if (parts.Length != 2) continue;
                        string key = parts[0].Trim();
                        string value = parts[1].Trim();
                        if (key == "pin") initialPinned = value != "0";
                        if (key == "autostart") initialAutoStart = value != "0";
                    }
                }
            }
            catch { initialPinned = true; initialAutoStart = true; }
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath));
                File.WriteAllText(SettingsFilePath,
                    "pin=" + (pinCheck.Checked ? "1" : "0") + Environment.NewLine +
                    "autostart=" + (autoStartCheck.Checked ? "1" : "0") + Environment.NewLine);
            }
            catch { }
        }

        private void ApplyAutoStart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (key == null) return;
                    if (autoStartCheck.Checked)
                    {
                        key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch { }
        }

        private void TrimWorkingSet()
        {
            // Idle widget: release unneeded pages after the initial paint.
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
        }

        private static Color Lighten(Color c, float amount)
        {
            int r = (int)Math.Min(255, c.R + (255 - c.R) * amount);
            int g = (int)Math.Min(255, c.G + (255 - c.G) * amount);
            int b = (int)Math.Min(255, c.B + (255 - c.B) * amount);
            return Color.FromArgb(r, g, b);
        }

        private void DragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Color accent = AccentColors[currentState];
            using (SolidBrush bar = new SolidBrush(accent))
            {
                e.Graphics.FillRectangle(bar, 0, 0, ClientSize.Width, Math.Max(3, S(4)));
            }
            using (SolidBrush dot = new SolidBrush(accent))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(dot, S(19), S(51), S(9), S(9));
            }
            using (Pen border = new Pen(Color.FromArgb(110, accent), 1F))
            using (GraphicsPath path = RoundRect(new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1), S(13)))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawPath(border, path);
            }
        }

        private void OnWidgetClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult r = MessageBox.Show(this,
                    "确定要退出状态提示吗？\n\n退出后桌面将不再显示当前状态。",
                    "退出确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (r != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        private void OnWidgetClosed(object sender, FormClosedEventArgs e)
        {
            SavePosition();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }
    }
}
