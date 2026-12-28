using System;
using System.Drawing;
using System.Management;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("\u5C4F\u5E55\u4EAE\u5EA6\u8C03\u8282\u5668")]
[assembly: AssemblyDescription("WmiMonitorBrightness - adjust screen brightness via WMI")]
[assembly: AssemblyProduct("WmiMonitorBrightness")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace BrightnessHelper
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            if (args.Length > 0 && args[0] == "--selftest")
            {
                string path = args.Length > 1 ? args[1] : @"C:\Users\nmebr\AppData\Local\Temp\bright-selftest.txt";
                form.Shown += delegate { form.RunSelfTest(path); form.Close(); };
            }
            Application.Run(form);
        }
    }

    public class MainForm : Form
    {
        private const string WMI_SCOPE = @"\\.\root\wmi";
        private TrackBar bar;
        private Label valueLabel;
        private Label statusLabel;
        private bool updating;

        public MainForm()
        {
            this.Text = "屏幕亮度调节器";
            this.ClientSize = new Size(400, 312);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null) this.Icon = appIcon;
            }
            catch { }

            Label title = new Label();
            title.Text = "屏幕亮度调节器";
            title.Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(16, 14);
            this.Controls.Add(title);

            Label cur = new Label();
            cur.Text = "当前亮度：";
            cur.AutoSize = true;
            cur.Location = new Point(18, 54);
            this.Controls.Add(cur);

            valueLabel = new Label();
            valueLabel.AutoSize = false;
            valueLabel.Size = new Size(100, 22);
            valueLabel.Location = new Point(94, 52);
            valueLabel.Text = "读取中…";
            valueLabel.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            this.Controls.Add(valueLabel);

            bar = new TrackBar();
            bar.Location = new Point(18, 84);
            bar.Size = new Size(364, 40);
            bar.Minimum = 0;
            bar.Maximum = 100;
            bar.TickStyle = TickStyle.None;
            bar.ValueChanged += OnBarChanged;
            this.Controls.Add(bar);

            Button dim = MakeButton("更暗 -10", 18, 136, 86);
            dim.Click += delegate { Set(bar.Value - 10); };
            Button bright = MakeButton("更亮 +10", 110, 136, 86);
            bright.Click += delegate { Set(bar.Value + 10); };
            Button mid = MakeButton("50%", 202, 136, 86);
            mid.Click += delegate { Set(50); };
            Button full = MakeButton("100%", 296, 136, 88);
            full.Click += delegate { Set(100); };

            statusLabel = new Label();
            statusLabel.Location = new Point(18, 182);
            statusLabel.Size = new Size(366, 86);
            statusLabel.ForeColor = Color.FromArgb(90, 90, 90);
            statusLabel.Text = "";
            this.Controls.Add(statusLabel);

            Button disp = MakeButton("打开显示设置", 18, 266, 120);
            disp.Click += delegate { Open("ms-settings:display"); };
            Button nv = MakeButton("打开 NVIDIA App", 146, 266, 130);
            nv.Click += delegate { OpenNvidia(); };
            Button reread = MakeButton("重新读取", 284, 266, 98);
            reread.Click += delegate { Read(); };

            Read();
        }

        private Button MakeButton(string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 30);
            return b;
        }

        private void SetBarValue(int v)
        {
            updating = true;
            try { bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, v)); }
            finally { updating = false; }
        }

        private ManagementObject FindBrightness()
        {
            try
            {
                ManagementObjectSearcher search = new ManagementObjectSearcher(WMI_SCOPE, "SELECT * FROM WmiMonitorBrightness");
                ManagementObject fallback = null;
                foreach (ManagementObject o in search.Get())
                {
                    bool active = false;
                    try { active = Convert.ToBoolean(o["Active"]); } catch { }
                    if (active) return o;
                    if (fallback == null) fallback = o;
                }
                return fallback;
            }
            catch { return null; }
        }

        private int Read()
        {
            ManagementObject o = FindBrightness();
            if (o == null)
            {
                valueLabel.Text = "不可用";
                bar.Enabled = false;
                statusLabel.Text = "没有找到 WMI 亮度接口（WmiMonitorBrightness）。当前显示输出没有暴露亮度通道。";
                return -1;
            }
            int v = -1;
            try { v = Convert.ToInt32(o["CurrentBrightness"]); } catch { }
            valueLabel.Text = v + " %";
            SetBarValue(v);
            bar.Enabled = true;
            string inst = "";
            try { inst = Convert.ToString(o["InstanceName"]); } catch { }
            statusLabel.Text = "通道：WMI (root\\wmi) · " + inst + "\r\n" +
                              "Windows 自带滑块当前不显示，是因为活动显示器由独显直连、未暴露亮度接口。\r\n" +
                              "若拖动后屏幕无肉眼变化，说明物理背光不跟随此通道，请改用 NVIDIA App「调整视频图像」。";
            return v;
        }

        private void OnBarChanged(object sender, EventArgs e)
        {
            valueLabel.Text = bar.Value + " %";
            if (!updating) Apply(bar.Value);
        }

        private void Set(int v)
        {
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            SetBarValue(v);
            valueLabel.Text = v + " %";
            bool ok = Apply(v);
            int cur = Read();
            if (ok)
            {
                statusLabel.Text = "已发送亮度 " + v + "%（系统读回 " + cur + "%）。\r\n如果屏幕没有肉眼可见的变化，说明这条通道只改了系统记录值。";
            }
            else
            {
                statusLabel.Text = "写入失败：系统拒绝了亮度设置请求（读回 " + cur + "%）。";
            }
        }

        private bool Apply(int v)
        {
            try
            {
                ManagementObjectSearcher search = new ManagementObjectSearcher(WMI_SCOPE, "SELECT * FROM WmiMonitorBrightnessMethods");
                bool any = false;
                foreach (ManagementObject o in search.Get())
                {
                    try
                    {
                        ManagementBaseObject p = o.GetMethodParameters("WmiSetBrightness");
                        p["Timeout"] = 1U;
                        p["Brightness"] = (byte)v;
                        o.InvokeMethod("WmiSetBrightness", p, null);
                        any = true;
                    }
                    catch { }
                }
                return any;
            }
            catch { return false; }
        }

        public void RunSelfTest(string outPath)
        {
            try
            {
                int before = Read();
                bar.Value = 90;
                System.Threading.Thread.Sleep(1500);
                int after = Read();
                string raw = "";
                try { raw = Convert.ToString(FindBrightness()["CurrentBrightness"]); } catch { }
                System.IO.File.WriteAllText(outPath, "before=" + before + " sliderSet=90 after=" + after + " raw=" + raw);
                Apply(70);
                System.Threading.Thread.Sleep(800);
                System.IO.File.AppendAllText(outPath, " restored=" + Read());
            }
            catch (Exception ex)
            {
                try { System.IO.File.WriteAllText(outPath, "ERR " + ex.Message); } catch { }
            }
        }

        private void Open(string target)
        {
            try { System.Diagnostics.Process.Start(target); } catch { }
        }

        private void OpenNvidia()
        {
            string[] paths = new string[] {
                @"C:\Program Files\NVIDIA Corporation\NVIDIA App\NVIDIA App.exe",
                @"C:\Program Files\NVIDIA Corporation\NVIDIA App\NVIDIAApp.exe"
            };
            foreach (string p in paths)
            {
                if (System.IO.File.Exists(p))
                {
                    try { System.Diagnostics.Process.Start(p); return; } catch { }
                }
            }
            Open("nvidiaapp:");
        }
    }
}
