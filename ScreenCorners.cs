// ScreenCorners - macOS-style rounded screen corners for Windows.
// Four tiny click-through, anti-aliased overlay windows per monitor.
// Hides itself on a monitor when a fullscreen window is in the foreground.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
        IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int flags);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);

    public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;
    public const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
    public const int WS_EX_TOPMOST = 0x8, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80,
                     WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
    public const int ULW_ALPHA = 2;
    public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
}

class CornerWindow : Form
{
    public readonly Screen Screen;
    readonly bool left, top;

    public CornerWindow(Screen s, bool left, bool top, int r)
    {
        Screen = s; this.left = left; this.top = top;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(r, r);
        Rebuild(r);
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW
                        | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
            return cp;
        }
    }

    public void Rebuild(int r)
    {
        var b = Screen.Bounds;
        int x = left ? b.Left : b.Right - r;
        int y = top ? b.Top : b.Bottom - r;

        using (var bmp = new Bitmap(r, r, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingMode = CompositingMode.SourceCopy;
                // Punch out a circle (2r x 2r) whose quarter sits in this corner.
                using (var br = new SolidBrush(Color.Transparent))
                    g.FillEllipse(br, left ? 0 : -r, top ? 0 : -r, 2 * r, 2 * r);
            }
            Apply(bmp, x, y);
        }
    }

    void Apply(Bitmap bmp, int x, int y)
    {
        if (!IsHandleCreated) CreateHandle();
        IntPtr screenDc = Native.GetDC(IntPtr.Zero);
        IntPtr memDc = Native.CreateCompatibleDC(screenDc);
        IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
        IntPtr old = Native.SelectObject(memDc, hBmp);
        try
        {
            var size = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
            var src = new Native.POINT();
            var dst = new Native.POINT { x = x, y = y };
            var blend = new Native.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
            Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
        }
        finally
        {
            Native.SelectObject(memDc, old);
            Native.DeleteObject(hBmp);
            Native.DeleteDC(memDc);
            Native.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    bool visible;

    // Only touches the window when something changed. Repeated SetWindowPos/ShowWindow
    // calls make Windows refresh the mouse pointer, which un-hides it while typing.
    public void SetShown(bool show, bool reassertTopmost)
    {
        if (!IsHandleCreated) return;
        if (show && (!visible || reassertTopmost))
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        else if (!show && visible)
            Native.ShowWindow(Handle, Native.SW_HIDE);
        visible = show;
    }
}

class App : ApplicationContext
{
    const string RegKey = @"Software\ScreenCorners";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "ScreenCorners";

    readonly List<CornerWindow> corners = new List<CornerWindow>();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Timer timer = new Timer();
    readonly Dictionary<Screen, bool> shown = new Dictionary<Screen, bool>();
    int radius = 14;
    bool enabled = true;

    public App()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RegKey))
            if (k != null) { radius = (int)k.GetValue("Radius", 14); enabled = (int)k.GetValue("Enabled", 1) == 1; }

        BuildTray();
        Build();
        SystemEvents.DisplaySettingsChanged += delegate { Build(); };
        timer.Interval = 400;
        timer.Tick += delegate { Tick(); };
        timer.Start();
    }

    void Build()
    {
        foreach (var c in corners) c.Dispose();
        corners.Clear();
        shown.Clear();
        foreach (var s in Screen.AllScreens)
        {
            corners.Add(new CornerWindow(s, true, true, radius));
            corners.Add(new CornerWindow(s, false, true, radius));
            corners.Add(new CornerWindow(s, true, false, radius));
            corners.Add(new CornerWindow(s, false, false, radius));
        }
        Tick();
    }

    IntPtr lastFg;

    void Tick()
    {
        var fs = FullscreenScreen();
        // Re-assert topmost (over the taskbar) only when the foreground window changes,
        // never on a fixed timer.
        IntPtr fg = Native.GetForegroundWindow();
        bool reassert = fg != lastFg;
        lastFg = fg;
        foreach (var c in corners)
        {
            bool want = enabled && (fs == null || !c.Screen.Bounds.Equals(fs.Value));
            c.SetShown(want, reassert);
        }
    }

    // Bounds of the monitor covered by a fullscreen foreground window, or null.
    static Rectangle? FullscreenScreen()
    {
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || !Native.IsWindowVisible(fg) || Native.IsIconic(fg)) return null;

        var sb = new StringBuilder(64);
        Native.GetClassName(fg, sb, sb.Capacity);
        string cls = sb.ToString();
        if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
            return null;

        Native.RECT r;
        if (Native.DwmGetWindowAttribute(fg, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out r, 16) != 0) return null;
        var b = Screen.FromHandle(fg).Bounds;
        if (r.left <= b.Left && r.top <= b.Top && r.right >= b.Right && r.bottom >= b.Bottom) return b;
        return null;
    }

    void BuildTray()
    {
        tray.Icon = MakeIcon();
        tray.Text = "Screen Corners";
        var menu = new ContextMenuStrip();

        var on = new ToolStripMenuItem("Enabled") { Checked = enabled, CheckOnClick = true };
        on.CheckedChanged += delegate { enabled = on.Checked; Save(); Tick(); };
        menu.Items.Add(on);

        var rad = new ToolStripMenuItem("Corner radius");
        foreach (int v in new[] { 8, 10, 12, 14, 16, 20, 24, 32 })
        {
            int val = v;
            var it = new ToolStripMenuItem(v + " px") { Checked = v == radius };
            it.Click += delegate
            {
                radius = val; Save();
                foreach (ToolStripMenuItem o in rad.DropDownItems) o.Checked = o == it;
                Build();
            };
            rad.DropDownItems.Add(it);
        }
        menu.Items.Add(rad);

        var startup = new ToolStripMenuItem("Start with Windows") { Checked = IsStartup(), CheckOnClick = true };
        startup.CheckedChanged += delegate { SetStartup(startup.Checked); };
        menu.Items.Add(startup);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, delegate { Quit(); });
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
    }

    static Icon MakeIcon()
    {
        using (var bmp = new Bitmap(32, 32))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = new GraphicsPath())
                {
                    p.AddArc(2, 4, 12, 12, 180, 90); p.AddArc(18, 4, 12, 12, 270, 90);
                    p.AddArc(18, 16, 12, 12, 0, 90); p.AddArc(2, 16, 12, 12, 90, 90);
                    p.CloseFigure();
                    using (var pen = new Pen(Color.White, 3)) g.DrawPath(pen, p);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }

    void Save()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RegKey))
        { k.SetValue("Radius", radius); k.SetValue("Enabled", enabled ? 1 : 0); }
    }

    static bool IsStartup()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
            return k != null && k.GetValue(AppName) != null;
    }

    static void SetStartup(bool on)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
        {
            if (k == null) return;
            if (on) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
            else k.DeleteValue(AppName, false);
        }
    }

    void Quit()
    {
        timer.Stop();
        tray.Visible = false;
        foreach (var c in corners) c.Dispose();
        ExitThread();
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool created;
        using (new System.Threading.Mutex(true, "ScreenCorners.SingleInstance", out created))
        {
            if (!created) return;
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new App());
        }
    }
}
