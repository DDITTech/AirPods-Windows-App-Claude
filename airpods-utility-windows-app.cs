// AirPods Utility Windows App v0.2.0 - local only, no network code. Written for the C# 5 compiler built into Windows.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Foundation;
using Windows.Storage.Streams;

class Reading { public int Level = -1; public bool Charging; public DateTime Seen = DateTime.MinValue; }

class Sample { public DateTime T; public int Model; public int[] V; }

class Popup : Form
{
    public Action<Graphics> Draw;
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);
    public Popup() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; StartPosition = FormStartPosition.Manual; }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4); }
    protected override void OnPaint(PaintEventArgs e) { if (Draw != null) Draw(e.Graphics); }
}

class App : ApplicationContext
{
    static readonly Dictionary<int, string[]> Models = new Dictionary<int, string[]> {
        {0x2002, new[]{"AirPods (1st gen)", "A1523 / A1722"}},
        {0x200F, new[]{"AirPods (2nd gen)", "A2031 / A2032"}},
        {0x2013, new[]{"AirPods (3rd gen)", "A2564 / A2565"}},
        {0x2019, new[]{"AirPods 4", "A3050 / A3053 / A3054"}},
        {0x201B, new[]{"AirPods 4 (ANC)", "A3055 / A3056 / A3057"}},
        {0x200E, new[]{"AirPods Pro", "A2083 / A2084"}},
        {0x2014, new[]{"AirPods Pro 2", "A2698 / A2699 / A2931"}},
        {0x2024, new[]{"AirPods Pro 2 (USB-C)", "A3047 / A3048 / A3049"}},
        {0x2027, new[]{"AirPods Pro 3", "A3063 / A3064 / A3065"}},
        {0x200A, new[]{"AirPods Max", "A2096"}},
        {0x201F, new[]{"AirPods Max (USB-C)", "A3184"}} };
    static readonly string[] Names = { "Left", "Right", "Case" };
    readonly Reading[] r = { new Reading(), new Reading(), new Reading() };
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Popup popup = new Popup();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly BluetoothLEAdvertisementWatcher watcher = new BluetoothLEAdvertisementWatcher();
    readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
    readonly MenuItem logItem = new MenuItem("Write diagnostic log");
    readonly List<Sample> history = new List<Sample>();
    readonly string[] styles = { "Bars", "Percentage", "AirPods shape" };
    int style, tab;
    float scale = 1;
    int model, connectedPid, bestRssi = -999;
    bool connected, busy;
    DateTime bestSeen, hiddenAt;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        bool first;
        using (new Mutex(true, "AirPodsBatteryTray", out first))
        {
            if (!first) return;
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new App());
        }
    }

    App()
    {
        Load();
        LoadHistory();
        IntPtr handle = popup.Handle; // lets background events post to the UI thread
        popup.Draw = Paint;
        popup.Deactivate += delegate { popup.Hide(); hiddenAt = DateTime.Now; };
        logItem.Click += delegate { logItem.Checked = !logItem.Checked; };
        popup.MouseClick += delegate(object s, MouseEventArgs e) {
            float x = e.X / scale, y = e.Y / scale;
            if (y >= 62 && y <= 90 && x < 196) { tab = x < 100 ? 0 : 1; popup.Invalidate(); } };
        var styleMenu = new MenuItem("Tray icon style");
        for (int i = 0; i < styles.Length; i++)
        {
            int n = i;
            var item = new MenuItem(styles[i]);
            item.RadioCheck = true; item.Checked = style == i;
            item.Click += delegate {
                style = n;
                foreach (MenuItem m in styleMenu.MenuItems) m.Checked = m.Index == n;
                Save(); Refresh(); };
            styleMenu.MenuItems.Add(item);
        }
        tray.ContextMenu = new ContextMenu(new[] {
            new MenuItem("Open", delegate { ShowPopup(); }), styleMenu, logItem,
            new MenuItem("Exit", delegate { tray.Visible = false; watcher.Stop(); ExitThread(); }) });
        tray.MouseUp += delegate(object s, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left && (DateTime.Now - hiddenAt).TotalMilliseconds > 300) ShowPopup(); };
        watcher.ScanningMode = BluetoothLEScanningMode.Active;
        watcher.Received += OnReceived;
        timer.Interval = 5000;
        timer.Tick += delegate { Poll(); };
        timer.Start();
        Refresh();
        tray.Visible = true;
        Poll();
    }

    void Log(string line)
    {
        if (!logItem.Checked) return;
        try
        {
            string path = Path.Combine(dir, "airpods-log.txt");
            if (File.Exists(path) && new FileInfo(path).Length > 1000000) return;
            File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss ") + line + "\r\n");
        }
        catch (Exception) { }
    }

    // Awaits a Windows operation without the helper library that needs the Windows SDK.
    static Task<T> Wait<T>(IAsyncOperation<T> op)
    {
        var done = new TaskCompletionSource<T>();
        op.Completed = (o, status) =>
        {
            if (status == AsyncStatus.Completed) done.TrySetResult(o.GetResults());
            else done.TrySetException(new Exception("Bluetooth query " + status));
        };
        return done.Task;
    }

    async void Poll()
    {
        if (busy) return;
        busy = true;
        try
        {
            if (watcher.Status != BluetoothLEAdvertisementWatcherStatus.Started) watcher.Start();
            int pid = 0; bool found = false;
            string query = BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected);
            foreach (DeviceInformation info in await Wait(DeviceInformation.FindAllAsync(query)))
            {
                using (BluetoothDevice d = await Wait(BluetoothDevice.FromIdAsync(info.Id)))
                {
                    if (d == null) continue;
                    string key = @"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices\" + d.BluetoothAddress.ToString("x12");
                    int vid = 0, p = 0;
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(key))
                        if (k != null) { vid = Convert.ToInt32(k.GetValue("VID", 0)); p = Convert.ToInt32(k.GetValue("PID", 0)); }
                    Log("connected: " + d.Name + " VID=" + vid.ToString("X4") + " PID=" + p.ToString("X4"));
                    bool apple = vid == 0x004C && Models.ContainsKey(p);
                    if (apple || d.Name.IndexOf("AirPods", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = true;
                        if (apple) pid = p;
                    }
                }
            }
            connected = found; connectedPid = pid;
            if (pid != 0) SetModel(pid);
        }
        catch (Exception ex) { Log("error: " + ex.Message); }
        busy = false;
        Refresh();
    }

    void SetModel(int m)
    {
        if (m == model) return;
        model = m;
        for (int i = 0; i < 3; i++) r[i] = new Reading();
        bestRssi = -999;
    }

    void OnReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs e)
    {
        foreach (BluetoothLEManufacturerData md in e.Advertisement.ManufacturerData)
        {
            if (md.CompanyId != 0x004C || md.Data.Length < 9) continue;
            byte[] b = new byte[md.Data.Length];
            using (DataReader reader = DataReader.FromBuffer(md.Data)) reader.ReadBytes(b);
            if (b[0] != 0x07) continue;
            int rssi = e.RawSignalStrengthInDBm;
            popup.BeginInvoke((Action)delegate { Decode(b, rssi); });
        }
    }

    void Decode(byte[] b, int rssi)
    {
        int m = b[3] | (b[4] << 8);
        Log("rssi " + rssi + " model " + m.ToString("X4") + " " + BitConverter.ToString(b));
        if (!connected || rssi < -80 || (connectedPid != 0 && m != connectedPid)) return;
        // prefer the strongest nearby source, so another pair is less likely to take over
        if ((DateTime.Now - bestSeen).TotalSeconds < 20 && rssi < bestRssi - 8) return;
        bestRssi = rssi; bestSeen = DateTime.Now;
        SetModel(m);
        bool flip = (b[5] & 0x20) == 0;
        int hi = b[6] >> 4, lo = b[6] & 15, flags = b[7] >> 4;
        Set(0, flip ? hi : lo, (flags & (flip ? 2 : 1)) != 0);
        Set(1, flip ? lo : hi, (flags & (flip ? 1 : 2)) != 0);
        Set(2, b[7] & 15, (flags & 4) != 0);
        Save();
        Record();
        Refresh();
    }

    void Set(int i, int raw, bool charging)
    {
        if (raw > 10) return; // unknown: keep the last value, which ages to grey
        r[i].Level = raw * 10; r[i].Charging = charging; r[i].Seen = DateTime.Now;
    }

    bool Max { get { return model == 0x200A || model == 0x201F; } }
    bool Fresh(Reading x) { return connected && (DateTime.Now - x.Seen).TotalMinutes < 2; }
    Reading[] Rows() { return Max ? new[] { r[0].Seen >= r[1].Seen ? r[0] : r[1] } : r; }
    string Label(int i) { return Max ? "Battery" : Names[i]; }
    static string Pct(Reading x) { return x.Level < 0 ? "--" : x.Level + "%"; }
    static Color Fill(bool fresh, int level) { return !fresh ? Color.Gray : level <= 20 ? Color.OrangeRed : Color.LimeGreen; }

    bool Low(Reading x) { return Fresh(x) && !x.Charging && x.Level >= 0 && x.Level <= 20; }

    static void Round(Graphics g, Brush br, float x, float y, float w, float h)
    {
        if (w <= 0 || h <= 0) return;
        float d = Math.Min(w, h);
        using (var p = new GraphicsPath())
        {
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure(); g.FillPath(br, p);
        }
    }

    // Glyphs are drawn on a 30 x 30 grid. kind: 0 left bud, 1 right bud, 2 case, 3 headphones
    static void Glyph(Graphics g, Color colour, int kind, float x, float y, float k)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(x, y); g.ScaleTransform(k, k);
        using (var br = new SolidBrush(colour))
        using (var pen = new Pen(colour, 3))
        {
            if (kind < 2)
            {
                g.FillEllipse(br, kind == 0 ? 6 : 8, 1, 16, 16);
                Round(g, br, kind == 0 ? 15 : 8, 8, 7, 21);
            }
            else if (kind == 2)
            {
                Round(g, br, 2, 4, 26, 9); Round(g, br, 2, 15, 26, 12);
            }
            else
            {
                g.DrawArc(pen, 5, 3, 20, 26, 180, 180);
                Round(g, br, 1, 14, 9, 15); Round(g, br, 20, 14, 9, 15);
            }
        }
        g.Restore(state);
    }

    void Refresh()
    {
        Reading[] rows = Rows();
        string tip = "";
        for (int i = 0; i < rows.Length; i++) tip += Label(i) + " " + Pct(rows[i]) + "  ";
        int size = SystemInformation.SmallIconSize.Width;
        using (Bitmap bmp = new Bitmap(size, size))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool low = false;
                foreach (Reading x in rows) low |= Low(x);
                if (style == 1)
                {
                    Reading least = rows[0];
                    if (!Max && r[1].Level >= 0 && (least.Level < 0 || r[1].Level < least.Level)) least = r[1];
                    string text = least.Level < 0 ? "--" : least.Level.ToString();
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    using (var font = new Font("Segoe UI", size * (text.Length > 2 ? 0.55f : 0.8f), FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var br = new SolidBrush(Fill(Fresh(least), least.Level)))
                    using (var centre = new StringFormat(StringFormat.GenericTypographic))
                    {
                        centre.Alignment = centre.LineAlignment = StringAlignment.Center;
                        g.DrawString(text, font, br, new RectangleF(0, 0, size, size), centre);
                    }
                }
                else if (style == 2)
                {
                    if (Max) Glyph(g, Fill(Fresh(rows[0]), rows[0].Level), 3, 0, 0, size / 30f);
                    else for (int i = 0; i < 2; i++)
                        Glyph(g, Fill(Fresh(r[i]), r[i].Level), i, i * size / 2f - size * 0.08f, size * 0.12f, size / 45f);
                }
                else
                {
                    float w = (float)size / rows.Length;
                    for (int i = 0; i < rows.Length; i++)
                    {
                        float h = Math.Max(0, rows[i].Level) * size / 100f;
                        Round(g, Brushes.DimGray, i * w, 0, w - 1.5f, size);
                        using (var br = new SolidBrush(Fill(Fresh(rows[i]), rows[i].Level))) Round(g, br, i * w, size - h, w - 1.5f, h);
                    }
                }
                if (low) g.FillEllipse(Brushes.Red, size * 0.6f, 0, size * 0.4f, size * 0.4f);
            }
            IntPtr hIcon = bmp.GetHicon();
            Icon old = tray.Icon;
            tray.Icon = (Icon)Icon.FromHandle(hIcon).Clone();
            DestroyIcon(hIcon);
            if (old != null) old.Dispose();
        }
        tip += connected ? "" : "(not connected)";
        tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        popup.Invalidate();
    }

    void ShowPopup()
    {
        using (Graphics g = popup.CreateGraphics()) scale = g.DpiX / 96f;
        popup.Size = new Size((int)(340 * scale), (int)(284 * scale));
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        popup.Location = new Point(area.Right - popup.Width - 12, area.Bottom - popup.Height - 12);
        popup.Show();
        popup.Activate();
    }

    string Status(Reading x)
    {
        if (x.Level < 0) return "Not seen yet";
        if (Fresh(x)) return x.Charging ? "Charging" : Low(x) ? "Low battery" : "Seen just now";
        double min = (DateTime.Now - x.Seen).TotalMinutes;
        return "Last seen " + (min < 1 ? "under 1 min" : min < 60 ? (int)min + " min" : min < 1440 ? (int)(min / 60) + " h" : (int)(min / 1440) + " d") + " ago";
    }

    void Paint(Graphics g)
    {
        object light = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
        bool isLight = light == null || Convert.ToInt32(light) != 0;
        popup.BackColor = isLight ? Color.FromArgb(243, 243, 243) : Color.FromArgb(32, 32, 32);
        g.Clear(popup.BackColor);
        g.ScaleTransform(g.DpiX / 96f, g.DpiY / 96f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Brush ink = isLight ? Brushes.Black : Brushes.White;
        string[] info;
        if (!Models.TryGetValue(model, out info))
            info = new[] { model == 0 ? "AirPods" : "Unknown model " + model.ToString("X4"), "not known yet" };
        using (Font title = new Font("Segoe UI Semibold", 12f))
        using (Font f = new Font("Segoe UI", 9f))
        {
            g.DrawString(info[0], title, ink, 16, 12);
            g.DrawString((connected ? "\u25CF Connected" : "\u25CB Not connected") + " \u00B7 " + info[1], f, ink, 16, 38);
            g.DrawString("Battery", f, ink, 30, 66);
            g.DrawString("History", f, ink, 130, 66);
            Round(g, Brushes.DodgerBlue, tab == 0 ? 30 : 130, 86, 44, 3);
            if (tab == 1) { Chart(g, f, ink); return; }
            Reading[] rows = Rows();
            for (int i = 0; i < rows.Length; i++)
            {
                Reading x = rows[i];
                int y = 102 + i * 56;
                Glyph(g, Fresh(x) ? (isLight ? Color.DimGray : Color.WhiteSmoke) : Color.Gray, Max ? 3 : i, 14, y, 1.2f);
                g.DrawString(Label(i), f, ink, 60, y);
                Round(g, Brushes.DarkGray, 62, y + 22, 200, 10);
                using (var br = new SolidBrush(Fill(Fresh(x), x.Level))) Round(g, br, 62, y + 22, Math.Max(0, x.Level) * 2f, 10);
                g.DrawString(Status(x), f, Brushes.Gray, 120, y);
                g.DrawString(Pct(x), title, Fresh(x) ? ink : Brushes.Gray, 272, y + 14);
                if (Low(x))
                {
                    g.DrawRectangle(Pens.Red, 304, y + 1, 18, 10);
                    g.FillRectangle(Brushes.Red, 322, y + 4, 2, 5);
                    g.FillRectangle(Brushes.Red, 306, y + 3, 4, 7);
                }
            }
        }
    }

    // Last 24 hours for the current model
    void Chart(Graphics g, Font f, Brush ink)
    {
        const float left = 40, top = 104, width = 284, height = 130;
        for (int p = 0; p <= 100; p += 50)
        {
            float y = top + height - p * height / 100;
            g.DrawLine(Pens.Gray, left, y, left + width, y);
            g.DrawString(p + "%", f, Brushes.Gray, 4, y - 8);
        }
        g.DrawString("24 h ago", f, Brushes.Gray, left, top + height + 4);
        g.DrawString("Now", f, Brushes.Gray, left + width - 28, top + height + 4);
        Color[] colours = { Color.DodgerBlue, Color.Orange, Color.MediumOrchid };
        DateTime start = DateTime.Now.AddHours(-24);
        for (int i = 0; i < (Max ? 2 : 3); i++)
        {
            using (var pen = new Pen(colours[i], 2))
            using (var br = new SolidBrush(colours[i]))
            {
                PointF last = PointF.Empty; DateTime lastTime = DateTime.MinValue;
                foreach (Sample s in history)
                {
                    if (s.Model != model || s.T < start || s.V[i] < 0) continue;
                    var at = new PointF(left + (float)((s.T - start).TotalHours / 24) * width, top + height - s.V[i] * height / 100f);
                    if ((s.T - lastTime).TotalMinutes < 15) g.DrawLine(pen, last, at);
                    g.FillEllipse(br, at.X - 2, at.Y - 2, 4, 4);
                    last = at; lastTime = s.T;
                }
                float lx = 40 + i * 90;
                Round(g, br, lx, 264, 10, 10);
                g.DrawString(Max ? (i == 0 ? "Side 1" : "Side 2") : Names[i], f, ink, lx + 14, 260);
            }
        }
    }

    string HistoryPath { get { return Path.Combine(dir, "airpods-history.csv"); } }

    static string Line(Sample s)
    {
        return s.T.ToString("s") + "," + s.Model + "," + s.V[0] + "," + s.V[1] + "," + s.V[2];
    }

    // Adds a point when a level changes, or every 5 minutes
    void Record()
    {
        var s = new Sample { T = DateTime.Now, Model = model, V = new int[3] };
        for (int i = 0; i < 3; i++) s.V[i] = Fresh(r[i]) ? r[i].Level : -1;
        if (history.Count > 0)
        {
            Sample p = history[history.Count - 1];
            if (p.Model == s.Model && p.V[0] == s.V[0] && p.V[1] == s.V[1] && p.V[2] == s.V[2] && (s.T - p.T).TotalMinutes < 5) return;
        }
        history.Add(s);
        history.RemoveAll(x => (s.T - x.T).TotalDays > 7);
        try { File.AppendAllText(HistoryPath, Line(s) + "\r\n"); }
        catch (Exception) { }
    }

    void LoadHistory()
    {
        try
        {
            var keep = new List<string>();
            foreach (string line in File.ReadAllLines(HistoryPath))
            {
                string[] v = line.Split(',');
                var s = new Sample { T = DateTime.Parse(v[0], CultureInfo.InvariantCulture), Model = int.Parse(v[1]),
                    V = new[] { int.Parse(v[2]), int.Parse(v[3]), int.Parse(v[4]) } };
                if ((DateTime.Now - s.T).TotalDays > 7) continue;
                history.Add(s); keep.Add(line);
            }
            File.WriteAllLines(HistoryPath, keep.ToArray());
        }
        catch (Exception) { }
    }

    void Save()
    {
        try
        {
            string text = model.ToString();
            foreach (Reading x in r) text += "|" + x.Level + "," + x.Seen.Ticks;
            File.WriteAllText(Path.Combine(dir, "airpods-state.txt"), text + "|" + style);
        }
        catch (Exception) { }
    }

    void Load()
    {
        try
        {
            string[] parts = File.ReadAllText(Path.Combine(dir, "airpods-state.txt")).Split('|');
            model = int.Parse(parts[0]);
            if (parts.Length > 4) style = Math.Max(0, Math.Min(2, int.Parse(parts[4])));
            for (int i = 0; i < 3; i++)
            {
                string[] v = parts[i + 1].Split(',');
                r[i].Level = int.Parse(v[0]); r[i].Seen = new DateTime(long.Parse(v[1]));
            }
        }
        catch (Exception) { }
    }
}
