// PowerToggle - Lightweight Windows power mode tray switcher
// https://github.com/nicekwell/PowerToggle
// MIT License - Copyright (c) 2026
//
// A single-click system tray tool to switch between High Performance and
// Power Saver modes on Windows 10/11. Auto-creates power plans, auto-detects
// Lenovo ITS conflicts, and forces screen brightness via WMI.
//
// Compile: csc /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /out:PowerToggle.exe PowerToggle.cs
// Requires: .NET Framework 4.0+, Windows 10 1709+ (overlay API)

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PowerToggle
{
    class Program
    {
        // ========================================================================
        // Win32 API Imports
        // ========================================================================

        [DllImport("powrprof.dll", SetLastError = true)]
        static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

        [DllImport("powrprof.dll", SetLastError = true)]
        static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

        // Overlay API (Windows 10 1709+) - may not exist on older systems
        [DllImport("powrprof.dll", SetLastError = true)]
        static extern uint PowerSetActiveOverlayScheme(ref Guid OverlayGuid);

        [DllImport("powrprof.dll", SetLastError = true)]
        static extern uint PowerGetActualOverlayScheme(out Guid ActualOverlayGuid);

        [StructLayout(LayoutKind.Sequential)]
        struct SYSTEM_POWER_STATUS
        {
            public byte ACLineStatus;       // 0=battery, 1=AC, 255=unknown
            public byte BatteryFlag;
            public byte BatteryLifePercent; // 0-100
            public byte SystemStatusFlag;   // 0=energy saver off, 1=on
            public uint BatteryLifeTime;
            public uint BatteryFullLifeTime;
        }
        [DllImport("kernel32.dll")]
        static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

        // ========================================================================
        // Constants
        // ========================================================================

        // Windows built-in scheme GUIDs (exist on all Win10/11)
        static readonly Guid BuiltinHighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        static readonly Guid BuiltinPowerSaver = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");

        // Overlay GUIDs
        static readonly Guid OverlayMaxPerf = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");
        static readonly Guid OverlayBetterBattery = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");

        // ========================================================================
        // Runtime State (loaded from config or auto-initialized)
        // ========================================================================

        static Guid schemeHighPerf = Guid.Empty;
        static Guid schemePowerSaver = Guid.Empty;
        static byte brightnessHigh = 100;
        static byte brightnessSaver = 40;
        static bool isLenovo = false;
        static bool overlaySupported = true;

        static NotifyIcon notifyIcon;
        static ToolStripMenuItem statusItem;
        static bool isHighPerf = true;

        // ========================================================================
        // Entry Point
        // ========================================================================

        [STAThread]
        static void Main()
        {
            // Single instance check
            bool createdNew;
            using (var mtx = new System.Threading.Mutex(true, "Global\\PowerToggleApp", out createdNew))
            {
                if (!createdNew) return;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // Detect hardware brand
                isLenovo = DetectLenovo();

                // Load or initialize config
                if (!LoadConfig())
                {
                    if (!InitializeSchemes())
                    {
                        MessageBox.Show(
                            "Failed to initialize power schemes.\n" +
                            "Please run this program as Administrator.",
                            "PowerToggle - Initialization Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                // Test overlay API availability
                try
                {
                    Guid test;
                    PowerGetActualOverlayScheme(out test);
                }
                catch (EntryPointNotFoundException)
                {
                    overlaySupported = false;
                }

                // Setup tray icon
                SetupTray();

                // Register power event handler
                Microsoft.Win32.SystemEvents.PowerModeChanged += OnPowerModeChanged;

                // Kill Lenovo ITS if applicable
                if (isLenovo) KillLenovoITS();

                // Start polling timer
                var timer = new System.Windows.Forms.Timer();
                timer.Interval = 3000;
                timer.Tick += (s, e) =>
                {
                    if (isLenovo) KillLenovoITS();
                    PollStatus();
                };
                timer.Start();

                // Sync initial state
                SyncCurrentState();
                RefreshStatus();

                Application.Run();
            }
        }

        // ========================================================================
        // Config: Load / Save / Initialize
        // ========================================================================

        static string ConfigPath
        {
            get { return Path.Combine(AppDir, "PowerToggle.ini"); }
        }

        static string AppDir
        {
            get { return Path.GetDirectoryName(Application.ExecutablePath); }
        }

        static bool LoadConfig()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return false;

                foreach (string line in File.ReadAllLines(ConfigPath))
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("#") || trimmed.StartsWith("[") || trimmed == "") continue;

                    int eq = trimmed.IndexOf('=');
                    if (eq < 0) continue;

                    string key = trimmed.Substring(0, eq).Trim();
                    string val = trimmed.Substring(eq + 1).Trim();

                    switch (key)
                    {
                        case "HighPerfScheme":
                            Guid.TryParse(val, out schemeHighPerf);
                            break;
                        case "PowerSaverScheme":
                            Guid.TryParse(val, out schemePowerSaver);
                            break;
                        case "HighBrightness":
                            byte.TryParse(val, out brightnessHigh);
                            break;
                        case "SaverBrightness":
                            byte.TryParse(val, out brightnessSaver);
                            break;
                    }
                }

                // Validate: schemes must exist on this system
                if (schemeHighPerf == Guid.Empty || !SchemeExists(schemeHighPerf)) return false;
                if (schemePowerSaver == Guid.Empty || !SchemeExists(schemePowerSaver)) return false;

                return true;
            }
            catch { return false; }
        }

        static void SaveConfig()
        {
            try
            {
                string content = "# PowerToggle Configuration\r\n" +
                    "# Auto-generated - you can edit brightness values\r\n\r\n" +
                    "[Schemes]\r\n" +
                    "HighPerfScheme=" + schemeHighPerf.ToString() + "\r\n" +
                    "PowerSaverScheme=" + schemePowerSaver.ToString() + "\r\n\r\n" +
                    "[Settings]\r\n" +
                    "# Screen brightness percentage (0-100)\r\n" +
                    "HighBrightness=" + brightnessHigh + "\r\n" +
                    "SaverBrightness=" + brightnessSaver + "\r\n";
                File.WriteAllText(ConfigPath, content);
            }
            catch { }
        }

        /// <summary>
        /// First-run initialization: duplicate built-in schemes and configure them.
        /// </summary>
        static bool InitializeSchemes()
        {
            try
            {
                // Duplicate High Performance scheme
                schemeHighPerf = DuplicateScheme(BuiltinHighPerf);
                if (schemeHighPerf == Guid.Empty) return false;

                // Configure High Performance
                ConfigureScheme(schemeHighPerf,
                    brightnessAc: brightnessHigh,
                    brightnessDc: (byte)Math.Min((int)brightnessHigh, 80),
                    cpuMinAc: 100, cpuMinDc: 50,
                    sleepAc: 0, sleepDc: 1800,    // AC: never, DC: 30min
                    displayOffAc: 0, displayOffDc: 300);

                // Duplicate Power Saver scheme
                schemePowerSaver = DuplicateScheme(BuiltinPowerSaver);
                if (schemePowerSaver == Guid.Empty) return false;

                // Configure Power Saver
                ConfigureScheme(schemePowerSaver,
                    brightnessAc: brightnessSaver,
                    brightnessDc: brightnessSaver,
                    cpuMinAc: 5, cpuMinDc: 5,
                    sleepAc: 1800, sleepDc: 900,  // AC: 30min, DC: 15min
                    displayOffAc: 300, displayOffDc: 120);

                // Set Energy Saver threshold: High=0(off), Saver=100(always on when battery)
                SetSchemeSetting(schemeHighPerf, "SUB_ENERGYSAVER", "ESBATTTHRESHOLD", 0, 0);
                SetSchemeSetting(schemePowerSaver, "SUB_ENERGYSAVER", "ESBATTTHRESHOLD", 100, 100);

                SaveConfig();

                // Activate High Performance by default
                Guid g = schemeHighPerf;
                PowerSetActiveScheme(IntPtr.Zero, ref g);

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Init error: " + ex.Message);
                return false;
            }
        }

        // ========================================================================
        // Power Scheme Helpers (via powercfg.exe)
        // ========================================================================

        static Guid DuplicateScheme(Guid sourceGuid)
        {
            try
            {
                var psi = new ProcessStartInfo("powercfg", "/duplicatescheme " + sourceGuid.ToString("B"))
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                string output = p.StandardOutput.ReadToEnd();
                string error = p.StandardError.ReadToEnd();
                p.WaitForExit(5000);

                // If duplicate already exists, powercfg returns the existing GUID in error
                string combined = output + error;
                int idx = combined.IndexOf("GUID: ");
                if (idx >= 0)
                {
                    int start = idx + 6;
                    int end = combined.IndexOf(" ", start);
                    if (end < 0) end = combined.IndexOf("\n", start);
                    if (end < 0) end = combined.IndexOf("\r", start);
                    if (end > start)
                    {
                        string guidStr = combined.Substring(start, end - start).Trim();
                        Guid result;
                        if (Guid.TryParse(guidStr, out result)) return result;
                    }
                }
                return Guid.Empty;
            }
            catch { return Guid.Empty; }
        }

        static void ConfigureScheme(Guid scheme,
            byte brightnessAc, byte brightnessDc,
            int cpuMinAc, int cpuMinDc,
            int sleepAc, int sleepDc,
            int displayOffAc, int displayOffDc)
        {
            string g = scheme.ToString();
            // Display brightness
            SetSchemeSettingRaw(g, "SUB_VIDEO", "VIDEONORMALLEVEL", brightnessAc, brightnessDc);
            // Display dim (same as brightness to avoid dimming)
            SetSchemeSettingRaw(g, "SUB_VIDEO", "f1fbfde2-a960-4165-9f88-50667911ce96", brightnessAc, brightnessDc);
            // CPU min state
            SetSchemeSettingRaw(g, "SUB_PROCESSOR", "PROCTHROTTLEMIN", cpuMinAc, cpuMinDc);
            // Sleep timeout
            SetSchemeSettingRaw(g, "SUB_SLEEP", "STANDBYIDLE", sleepAc, sleepDc);
            // Display off timeout
            SetSchemeSettingRaw(g, "SUB_VIDEO", "VIDEOIDLE", displayOffAc, displayOffDc);
            // Disable adaptive brightness
            SetSchemeSettingRaw(g, "SUB_VIDEO", "ADAPTBRIGHT", 0, 0);
        }

        static void SetSchemeSetting(Guid scheme, string subgroup, string setting, int acValue, int dcValue)
        {
            SetSchemeSettingRaw(scheme.ToString(), subgroup, setting, acValue, dcValue);
        }

        static void SetSchemeSettingRaw(string schemeGuid, string subgroup, string setting, int acValue, int dcValue)
        {
            try
            {
                RunPowerCfg("/setacvalueindex " + schemeGuid + " " + subgroup + " " + setting + " " + acValue);
                RunPowerCfg("/setdcvalueindex " + schemeGuid + " " + subgroup + " " + setting + " " + dcValue);
            }
            catch { }
        }

        static void RunPowerCfg(string args)
        {
            try
            {
                var psi = new ProcessStartInfo("powercfg", args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                p.WaitForExit(5000);
            }
            catch { }
        }

        static bool SchemeExists(Guid guid)
        {
            try
            {
                var psi = new ProcessStartInfo("powercfg", "/query " + guid.ToString())
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                var p = Process.Start(psi);
                string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit(3000);
                return !output.Contains("not exist") && !output.Contains("not found") && output.Contains("GUID");
            }
            catch { return false; }
        }

        // ========================================================================
        // Hardware Detection
        // ========================================================================

        static bool DetectLenovo()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT Manufacturer FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string manufacturer = Convert.ToString(obj["Manufacturer"]).ToUpperInvariant();
                        if (manufacturer.Contains("LENOVO")) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        static void KillLenovoITS()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("ITSPowerMode"))
                {
                    try { p.Kill(); p.WaitForExit(1000); } catch { }
                }
            }
            catch { }
        }

        // ========================================================================
        // Brightness Control (WMI)
        // ========================================================================

        static void SetBrightness(byte brightness)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM WmiMonitorBrightnessMethods"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        obj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, brightness });
                    }
                }
            }
            catch { }
        }

        // ========================================================================
        // Switch Logic
        // ========================================================================

        static void SwitchToHighPerf()
        {
            try
            {
                // 1. Set active power scheme
                Guid g = schemeHighPerf;
                PowerSetActiveScheme(IntPtr.Zero, ref g);
                System.Threading.Thread.Sleep(200);

                // 2. Set overlay (power mode slider)
                if (overlaySupported)
                {
                    try { Guid ov = OverlayMaxPerf; PowerSetActiveOverlayScheme(ref ov); } catch { }
                    System.Threading.Thread.Sleep(200);
                }

                // 3. Force screen brightness via WMI
                SetBrightness(brightnessHigh);

                isHighPerf = true;
                RefreshStatus();
            }
            catch (Exception ex)
            {
                notifyIcon.ShowBalloonTip(2000, "Error", ex.Message, ToolTipIcon.Error);
            }
        }

        static void SwitchToPowerSaver()
        {
            try
            {
                // 1. Set active power scheme
                Guid g = schemePowerSaver;
                PowerSetActiveScheme(IntPtr.Zero, ref g);
                System.Threading.Thread.Sleep(200);

                // 2. Set overlay (power mode slider)
                if (overlaySupported)
                {
                    try { Guid ov = OverlayBetterBattery; PowerSetActiveOverlayScheme(ref ov); } catch { }
                    System.Threading.Thread.Sleep(200);
                }

                // 3. Force screen brightness via WMI
                SetBrightness(brightnessSaver);

                isHighPerf = false;
                RefreshStatus();
            }
            catch (Exception ex)
            {
                notifyIcon.ShowBalloonTip(2000, "Error", ex.Message, ToolTipIcon.Error);
            }
        }

        static void ToggleMode()
        {
            if (isLenovo) KillLenovoITS();

            if (isHighPerf)
                SwitchToPowerSaver();
            else
                SwitchToHighPerf();

            // Verify actual state after switch
            System.Threading.Thread.Sleep(300);
            SyncCurrentState();
            RefreshStatus();

            // Show detailed status balloon
            notifyIcon.ShowBalloonTip(2500,
                isHighPerf ? "High Performance" : "Power Saver",
                GetStatusString(), ToolTipIcon.Info);
        }

        // ========================================================================
        // Status Tracking
        // ========================================================================

        static void SyncCurrentState()
        {
            try
            {
                Guid current = GetActiveScheme();
                isHighPerf = current == schemeHighPerf;
            }
            catch { }
        }

        static void PollStatus()
        {
            try
            {
                Guid current = GetActiveScheme();
                bool newIsHigh = current == schemeHighPerf;
                if (newIsHigh != isHighPerf)
                {
                    isHighPerf = newIsHigh;
                    RefreshStatus();
                }
            }
            catch { }
        }

        static string GetStatusString()
        {
            try
            {
                SYSTEM_POWER_STATUS ps;
                GetSystemPowerStatus(out ps);

                string ac = ps.ACLineStatus == 1 ? "AC Power" : "Battery";
                string es = ps.SystemStatusFlag == 1 ? "ON" : "OFF";
                int brightness = -1;
                try
                {
                    using (var searcher = new ManagementObjectSearcher("root\\WMI", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                            brightness = Convert.ToInt32(obj["CurrentBrightness"]);
                    }
                }
                catch { }

                string overlayStr = "";
                if (overlaySupported)
                {
                    try
                    {
                        Guid ov;
                        PowerGetActualOverlayScheme(out ov);
                        if (ov == OverlayMaxPerf) overlayStr = "Best Performance";
                        else if (ov == OverlayBetterBattery) overlayStr = "Best Power Efficiency";
                        else overlayStr = "Balanced";
                    }
                    catch { }
                }

                return string.Format("Brightness: {0}%\nPower Mode: {1}\nEnergy Saver: {2}\nSource: {3}, Battery: {4}%",
                    brightness >= 0 ? brightness.ToString() : "?",
                    overlayStr, es, ac, ps.BatteryLifePercent);
            }
            catch { return ""; }
        }

        static Guid GetActiveScheme()
        {
            IntPtr ptr;
            uint ret = PowerGetActiveScheme(IntPtr.Zero, out ptr);
            if (ret != 0) return Guid.Empty;
            try
            {
                byte[] bytes = new byte[16];
                Marshal.Copy(ptr, bytes, 0, 16);
                return new Guid(bytes);
            }
            finally { Marshal.FreeHGlobal(ptr); }
        }

        // ========================================================================
        // System Events
        // ========================================================================

        static void OnPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            if (e.Mode == Microsoft.Win32.PowerModes.Resume)
            {
                System.Threading.Thread.Sleep(2000);
                if (isLenovo) KillLenovoITS();
                SwitchToHighPerf();
                notifyIcon.ShowBalloonTip(3000, "System Resumed",
                    "Switched to High Performance mode", ToolTipIcon.Info);
            }
        }

        // ========================================================================
        // Tray Icon Setup
        // ========================================================================

        static void SetupTray()
        {
            notifyIcon = new NotifyIcon();
            notifyIcon.Text = "PowerToggle";
            notifyIcon.Visible = true;

            var menu = new ContextMenuStrip();

            statusItem = new ToolStripMenuItem("Loading...");
            statusItem.Enabled = false;
            menu.Items.Add(statusItem);

            menu.Items.Add(new ToolStripSeparator());

            var switchItem = new ToolStripMenuItem("Switch Mode");
            switchItem.Click += (s, e) => ToggleMode();
            menu.Items.Add(switchItem);

            menu.Items.Add(new ToolStripSeparator());

            // Brightness settings submenu
            var settingsItem = new ToolStripMenuItem("Brightness Settings");
            var highLabel = new ToolStripMenuItem("High Perf Brightness: " + brightnessHigh + "%");
            highLabel.Click += (s, e) => EditBrightness(true);
            var saverLabel = new ToolStripMenuItem("Power Saver Brightness: " + brightnessSaver + "%");
            saverLabel.Click += (s, e) => EditBrightness(false);
            settingsItem.DropDownItems.Add(highLabel);
            settingsItem.DropDownItems.Add(saverLabel);
            menu.Items.Add(settingsItem);

            if (isLenovo)
            {
                var lenovoItem = new ToolStripMenuItem("Lenovo ITS Guard: Active");
                lenovoItem.Enabled = false;
                menu.Items.Add(lenovoItem);
            }

            menu.Items.Add(new ToolStripSeparator());

            var aboutItem = new ToolStripMenuItem("About PowerToggle");
            aboutItem.Click += (s, e) => ShowAbout();
            menu.Items.Add(aboutItem);

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) => ExitApp();
            menu.Items.Add(exitItem);

            notifyIcon.ContextMenuStrip = menu;

            notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) ToggleMode();
            };
        }

        static void EditBrightness(bool isHigh)
        {
            string title = isHigh ? "High Performance Brightness" : "Power Saver Brightness";
            int current = isHigh ? brightnessHigh : brightnessSaver;

            string input = ShowInputDialog(title, "Enter brightness (0-100):", current.ToString());
            if (string.IsNullOrEmpty(input)) return;

            int value;
            if (int.TryParse(input.Trim(), out value) && value >= 0 && value <= 100)
            {
                if (isHigh) brightnessHigh = (byte)value;
                else brightnessSaver = (byte)value;
                SaveConfig();

                // Apply if currently in this mode
                if (isHighPerf == isHigh) SetBrightness((byte)value);

                // Refresh menu
                notifyIcon.ContextMenuStrip.Dispose();
                SetupTray();
                SyncCurrentState();
                RefreshStatus();

                notifyIcon.ShowBalloonTip(1500, "Saved", title + " set to " + value + "%", ToolTipIcon.Info);
            }
            else
            {
                MessageBox.Show("Please enter a number between 0 and 100.", "Invalid Input",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        static string ShowInputDialog(string title, string prompt, string defaultValue)
        {
            Form form = new Form();
            form.Text = title;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.Width = 300;
            form.Height = 150;

            Label label = new Label();
            label.Text = prompt;
            label.Left = 15;
            label.Top = 15;
            label.Width = 260;
            form.Controls.Add(label);

            TextBox textBox = new TextBox();
            textBox.Text = defaultValue;
            textBox.Left = 15;
            textBox.Top = 40;
            textBox.Width = 260;
            form.Controls.Add(textBox);

            Button okBtn = new Button();
            okBtn.Text = "OK";
            okBtn.Left = 150;
            okBtn.Top = 75;
            okBtn.Width = 55;
            okBtn.DialogResult = DialogResult.OK;
            form.Controls.Add(okBtn);

            Button cancelBtn = new Button();
            cancelBtn.Text = "Cancel";
            cancelBtn.Left = 210;
            cancelBtn.Top = 75;
            cancelBtn.Width = 65;
            cancelBtn.DialogResult = DialogResult.Cancel;
            form.Controls.Add(cancelBtn);

            form.AcceptButton = okBtn;
            form.CancelButton = cancelBtn;

            return form.ShowDialog() == DialogResult.OK ? textBox.Text : null;
        }

        static void ShowAbout()
        {
            string msg = "PowerToggle v1.0\n\n" +
                "One-click power mode switcher for Windows 10/11\n\n" +
                "Features:\n" +
                "  - Switch between High Performance / Power Saver\n" +
                "  - Force screen brightness via WMI\n" +
                "  - Power mode overlay sync\n" +
                (isLenovo ? "  - Lenovo ITS conflict guard\n" : "") +
                "  - Auto resume to High Performance\n" +
                "  - Configurable brightness\n\n" +
                "https://github.com/nicekwell/PowerToggle\n" +
                "MIT License";
            MessageBox.Show(msg, "About PowerToggle", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        static void RefreshStatus()
        {
            try
            {
                string name = isHighPerf ? "High Performance" : "Power Saver";
                statusItem.Text = "Current: " + name;
                notifyIcon.Text = "PowerToggle - " + name;

                notifyIcon.Icon = isHighPerf ? CreateHighPerfIcon() : CreatePowerSaverIcon();
            }
            catch { }
        }

        // ========================================================================
        // Icon Generation (code-drawn, no external files needed)
        // ========================================================================

        static Icon CreateHighPerfIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Orange/gold circle background
                using (var brush = new LinearGradientBrush(
                    new Rectangle(2, 2, 28, 28), Color.FromArgb(255, 170, 50), Color.FromArgb(230, 120, 20), 45f))
                {
                    g.FillEllipse(brush, 2, 2, 28, 28);
                }

                // Lightning bolt
                PointF[] bolt = new PointF[]
                {
                    new PointF(19, 5), new PointF(11, 18),
                    new PointF(16, 18), new PointF(12, 27),
                    new PointF(22, 13), new PointF(17, 13),
                    new PointF(20, 5)
                };
                g.FillPolygon(Brushes.White, bolt);
                g.DrawPolygon(new Pen(Color.FromArgb(80, 50, 0), 0.5f), bolt);

                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        static Icon CreatePowerSaverIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Green circle background
                using (var brush = new LinearGradientBrush(
                    new Rectangle(2, 2, 28, 28), Color.FromArgb(80, 200, 80), Color.FromArgb(40, 160, 40), 45f))
                {
                    g.FillEllipse(brush, 2, 2, 28, 28);
                }

                // Leaf shape
                g.FillEllipse(Brushes.White, 9, 9, 14, 14);
                using (var brush = new SolidBrush(Color.FromArgb(40, 160, 40)))
                {
                    g.FillEllipse(brush, 11, 7, 12, 12);
                }
                // Stem
                using (var pen = new Pen(Color.White, 2f))
                {
                    g.DrawLine(pen, 16, 20, 16, 27);
                }

                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        // ========================================================================
        // Exit
        // ========================================================================

        static void ExitApp()
        {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
            Application.Exit();
        }
    }
}
