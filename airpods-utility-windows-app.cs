// AirPods Utility Windows App v0.1.1 - local only, no network code. Written for the C# 5 compiler built into Windows.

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
        IntPtr handle = popup.Handle; // lets background events post to the UI thread
        popup.Draw = Paint;
        popup.Deactivate += delegate { popup.Hide(); hiddenAt = DateTime.Now; };
        logItem.Click += delegate { logItem.Checked = !logItem.Checked; };
        tray.ContextMenu = new ContextMenu(new[] {
            new MenuItem("Open", delegate { ShowPopup(); }), logItem,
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

    void Refresh()
    {
        Reading[] rows = Rows();
        string tip = "";
        int size = SystemInformation.SmallIconSize.Width;
        using (Bitmap bmp = new Bitmap(size, size))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                int w = size / rows.Length;
                for (int i = 0; i < rows.Length; i++)
                {
                    int h = Math.Max(0, rows[i].Level) * size / 100;
                    g.FillRectangle(Brushes.DimGray, i * w, 0, w - 1, size);
                    using (Brush br = new SolidBrush(Fill(Fresh(rows[i]), rows[i].Level))) g.FillRectangle(br, i * w, size - h, w - 1, h);
                    tip += Label(i) + " " + Pct(rows[i]) + "  ";
                }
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
        float s;
        using (Graphics g = popup.CreateGraphics()) s = g.DpiX / 96f;
        popup.Size = new Size((int)(300 * s), (int)((Max ? 150 : 210) * s));
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        popup.Location = new Point(area.Right - popup.Width - 12, area.Bottom - popup.Height - 12);
        popup.Show();
        popup.Activate();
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
            Reading[] rows = Rows();
            DateTime last = DateTime.MinValue;
            for (int i = 0; i < rows.Length; i++)
            {
                Reading x = rows[i];
                int y = 70 + i * 30;
                if (x.Seen > last) last = x.Seen;
                g.DrawString(Label(i), f, ink, 16, y);
                g.FillRectangle(Brushes.DarkGray, 76, y + 4, 140, 10);
                using (Brush br = new SolidBrush(Fill(Fresh(x), x.Level))) g.FillRectangle(br, 76, y + 4, Math.Max(0, x.Level) * 1.4f, 10);
                g.DrawString(Pct(x) + (x.Charging && Fresh(x) ? " \u26A1" : ""), f, Fresh(x) ? ink : Brushes.Gray, 226, y);
            }
            string age = last == DateTime.MinValue ? "No reading yet. Open the case near the PC."
                : "Last update " + last.ToString("g", CultureInfo.CurrentCulture);
            g.DrawString(age, f, Brushes.Gray, 16, 72 + rows.Length * 30);
        }
    }

    void Save()
    {
        try
        {
            string text = model.ToString();
            foreach (Reading x in r) text += "|" + x.Level + "," + x.Seen.Ticks;
            File.WriteAllText(Path.Combine(dir, "airpods-state.txt"), text);
        }
        catch (Exception) { }
    }

    void Load()
    {
        try
        {
            string[] parts = File.ReadAllText(Path.Combine(dir, "airpods-state.txt")).Split('|');
            model = int.Parse(parts[0]);
            for (int i = 0; i < 3; i++)
            {
                string[] v = parts[i + 1].Split(',');
                r[i].Level = int.Parse(v[0]); r[i].Seen = new DateTime(long.Parse(v[1]));
            }
        }
        catch (Exception) { }
    }
}

