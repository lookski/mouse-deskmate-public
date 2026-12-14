using System;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MouseDeskmate
{
    internal sealed partial class Controller : IDisposable
    {
        private readonly Application _app;
        private readonly string _path;
        private readonly DispatcherTimer _clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        private readonly DispatcherTimer _idle = new DispatcherTimer { Interval = TimeSpan.FromSeconds(24) };
        private readonly DispatcherTimer _greeting = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        private Forms.NotifyIcon _tray;
        private Forms.ContextMenuStrip _menu;
        private Forms.ToolStripMenuItem _passItem, _visibility;
        private Drawing.Icon _icon;
        private string _warning, _hello;
        private bool _disposed;
        public readonly PetView Pet = new PetView();
        public readonly Settings Data;
        public PanelView Panel { get; private set; }

        public Controller(Application app, string path, bool notifyReminders = true)
        {
            _app = app;
            _path = path;
            Data = Settings.Load(path);
            InitReminders(path, notifyReminders);
            Pet.Look(Data.Style, Data.Coat);
            Pet.Tapped += TogglePanel;
            Pet.DragBegan += ClosePanel;
            Pet.Dropped += RememberPosition;
            _clock.Tick += delegate { TickTime(); };
            _idle.Tick += delegate { Pet.Bounce(true); };
            _greeting.Tick += delegate { _greeting.Stop(); _hello = null; Refresh(); };
        }

        public void Show()
        {
            CreateTray();
            Pet.Opacity = 0;
            Pet.Show();
            var h = Desktop.Handle(Pet);
            Desktop.Place(h, Data.X, Data.Y);
            if (!Desktop.PassThrough(h, Data.PassThrough))
            {
                Data.PassThrough = false;
                Desktop.PassThrough(h, false);
            }
            Pet.Opacity = 1;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            TickTime();
            TickReminders(DateTime.UtcNow);
        }

        private void Greet(Coat c)
        {
            if (!Data.Clock.Busy && !Data.PassThrough)
            {
                _hello = Content.Name(c) + "来打招呼";
                _greeting.Stop(); _greeting.Start();
                if (Data.Motion) Pet.Bounce(false);
            }
        }

        public void SetDuration(int time) { if (!Data.Clock.Busy) { Data.Clock.Reset(time); Commit(); } }
        public void ResetClock() { Data.Clock.Reset(Data.Clock.Duration); Commit(); }
        public void ToggleClock()
        {
            var now = DateTime.UtcNow;
            if (Data.Clock.Tick(now)) Finish();
            else { Data.Clock.Toggle(now); Commit(); }
        }
        public void NextFact()
        {
            Data.Fact = (Data.Fact + 1) % Content.Facts.Length;
            Commit();
            AlignPanel();
        }
        public void ToggleMotion() { Data.Motion = !Data.Motion; Commit(); }
        public void TogglePass()
        {
            bool next = !Data.PassThrough;
            if (Desktop.PassThrough(Desktop.Handle(Pet), next)) { Data.PassThrough = next; Commit(); }
            else
            {
                Desktop.PassThrough(Desktop.Handle(Pet), Data.PassThrough);
                _warning = "Windows 未切换鼠标穿透，仍可从托盘操作。";
                Refresh();
            }
        }

        public void OpenPanel()
        {
            if (!Pet.IsVisible) { Pet.Show(); Desktop.KeepVisible(Desktop.Handle(Pet), false); }
            if (Panel != null) { Panel.Activate(); return; }
            ClosePanel();
            var view = new PanelView(this) { Opacity = 0 };
            Panel = view;
            view.Closed += delegate { if (Panel == view) Panel = null; };
            view.Refresh(Data, DateTime.UtcNow, _warning);
            view.Show();
            AlignPanel();
            view.Opacity = 1;
            view.Activate();
            Refresh();
        }

        private void TogglePanel()
        {
            if (Data.Motion && !Data.Clock.Busy) Pet.Bounce(false);
            if (Panel != null || ReminderPanel != null || AppearancePanel != null) ClosePanel();
            else if (DueReminders > 0) OpenReminderPanel();
            else OpenPanel();
        }
        private void ClosePanel()
        {
            if (Panel != null) Panel.Close();
            if (ReminderPanel != null) ReminderPanel.Close();
            if (AppearancePanel != null) AppearancePanel.Close();
        }
        private void AlignPanel()
        {
            Window view = (Window)AppearancePanel ?? (Window)ReminderPanel ?? Panel;
            if (view == null) return;
            view.UpdateLayout();
            Desktop.Beside(Desktop.Handle(view), Desktop.Handle(Pet));
        }
        private void RememberPosition()
        {
            var bounds = Desktop.Bounds(Desktop.Handle(Pet));
            Data.X = bounds.Left; Data.Y = bounds.Top;
            Commit();
        }
        private void ToggleVisible()
        {
            if (Pet.IsVisible) { ClosePanel(); Pet.Hide(); }
            else { Pet.Show(); Desktop.KeepVisible(Desktop.Handle(Pet), false); }
            Refresh();
        }
        private void ResetPosition()
        {
            Desktop.Place(Desktop.Handle(Pet), null, null);
            RememberPosition();
            AlignPanel();
        }
        private void OnDisplayChanged(object sender, EventArgs args)
        {
            _app.Dispatcher.BeginInvoke(new Action(() => {
                if (_disposed) return;
                Desktop.KeepVisible(Desktop.Handle(Pet), false);
                RememberPosition(); AlignPanel();
            }));
        }

        public void TickTime()
        {
            if (Data.Clock.Tick(DateTime.UtcNow)) Finish(); else Refresh();
        }
        private void Finish()
        {
            Commit();
            if (!Pet.IsVisible && _tray != null)
            {
                _reminderBalloon = false;
                _tray.BalloonTipTitle = "小鼠同桌";
                _tray.BalloonTipText = Data.Clock.IsRest ? "休息结束啦。" : "一轮专注完成，起来动一动吧。";
                _tray.ShowBalloonTip(3500);
            }
        }
        private void Commit()
        {
            _warning = Data.Save(_path) ? null : "这次设置未能保存，当前会话仍可使用。";
            Refresh();
        }
        private void Refresh()
        {
            var now = DateTime.UtcNow;
            var t = Data.Clock;
            if (t.Phase == ClockPhase.Running) _clock.Start(); else _clock.Stop();
            bool play = Data.Motion && !Data.PassThrough && !t.Busy && Pet.IsVisible;
            if (play) _idle.Start(); else { _idle.Stop(); Pet.Still(); }
            string badge = _hello ?? (Content.Name(Data.Coat) + " · 小鼠同桌");
            if (t.Phase == ClockPhase.Done) badge = t.IsRest ? "休息结束 · 回来啦" : "一轮完成 · 休息一下";
            if (t.Busy)
            {
                int s = t.Remaining(now);
                badge = String.Format("{0:00}:{1:00} · {2}", s / 60, s % 60, t.Phase == ClockPhase.Paused ? "暂停" : (t.IsRest ? "休息" : "专注"));
            }
            if (DueReminders > 0) badge = t.Busy
                ? String.Format("{0:00}:{1:00} · {2} 条到点", t.Remaining(now) / 60, t.Remaining(now) % 60, DueReminders)
                : String.Format("{0} 条待办到点", DueReminders);
            Pet.Badge(badge);
            if (Panel != null)
            {
                Panel.Refresh(Data, now, _warning);
                Panel.ReminderLink.Content = DueReminders > 0 ? String.Format("有 {0} 条待办到点 →", DueReminders)
                    : Reminders.Count > 0 ? String.Format("待办与提醒 · {0} 条 →", Reminders.Count) : "待办与提醒 →";
            }
            if (_passItem != null) _passItem.Text = Data.PassThrough ? "恢复小鼠点击" : "开启鼠标穿透";
            if (_visibility != null) _visibility.Text = Pet.IsVisible ? "隐藏小鼠" : "显示小鼠";
        }

        private void CreateTray()
        {
            _menu = new Forms.ContextMenuStrip();
            _menu.Items.Add("待办与提醒", null, delegate { OpenReminderPanel(); });
            _menu.Items.Add("外观", null, delegate { OpenAppearancePanel(); });
            _menu.Items.Add("打开同桌面板", null, delegate { OpenPanel(); });
            _passItem = (Forms.ToolStripMenuItem)_menu.Items.Add("开启鼠标穿透", null, delegate { TogglePass(); });
            _visibility = (Forms.ToolStripMenuItem)_menu.Items.Add("隐藏小鼠", null, delegate { ToggleVisible(); });
            _menu.Items.Add("移回屏幕右下角", null, delegate { ResetPosition(); });
            _menu.Items.Add(new Forms.ToolStripSeparator());
            _menu.Items.Add("退出小鼠同桌", null, delegate { _app.Shutdown(); });
            _icon = TrayIcon();
            _tray = new Forms.NotifyIcon { Icon = _icon, Text = "小鼠同桌 · 双击打开面板", ContextMenuStrip = _menu, Visible = true };
            _tray.DoubleClick += delegate { OpenPanel(); };
            _tray.BalloonTipClicked += delegate { if (_reminderBalloon) OpenReminderPanel(); else OpenPanel(); };
        }

        private static Drawing.Icon TrayIcon()
        {
            using (var bmp = new Drawing.Bitmap(32, 32))
            using (var g = Drawing.Graphics.FromImage(bmp))
            using (var ink = new Drawing.SolidBrush(Drawing.Color.FromArgb(73, 49, 80)))
            using (var fur = new Drawing.SolidBrush(Drawing.Color.FromArgb(255, 219, 164)))
            using (var pink = new Drawing.SolidBrush(Drawing.Color.FromArgb(241, 146, 160)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(ink, 0, 0, 32, 32);
                g.FillEllipse(fur, 5, 6, 12, 12); g.FillEllipse(fur, 16, 6, 11, 12);
                g.FillEllipse(pink, 8, 8, 7, 7); g.FillEllipse(pink, 18, 8, 7, 7);
                g.FillEllipse(fur, 7, 12, 18, 14);
                g.FillEllipse(ink, 11, 16, 3, 3); g.FillEllipse(ink, 19, 16, 3, 3);
                g.FillEllipse(pink, 14, 20, 5, 4);
                IntPtr icon = bmp.GetHicon();
                try { using (var native = Drawing.Icon.FromHandle(icon)) return (Drawing.Icon)native.Clone(); }
                finally { Desktop.DestroyIcon(icon); }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            _idle.Stop(); _clock.Stop(); _greeting.Stop(); _reminderPulse.Stop();
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
            if (_menu != null) _menu.Dispose();
            if (_icon != null) _icon.Dispose();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 2 && (args[0] == "--export-art" || args[0] == "--self-test"))
            {
                string dir = Path.GetFullPath(args[1]);
                try
                {
                    if (args[0] == "--self-test") return Smoke.Run(dir);
                    MouseArt.Export(dir);
                    return 0;
                }
                catch (Exception e)
                {
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(Path.Combine(dir, "error.txt"), e.ToString());
                    return 1;
                }
            }
            try
            {
                bool first;
                using (var mutex = new Mutex(true, @"Local\MouseDeskmate-0.1", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show("小鼠已经在运行。请从任务栏托盘打开它。", "小鼠同桌");
                        return 0;
                    }
                    string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MouseDeskmate", "settings.xml");
                    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    using (var controller = new Controller(app, path))
                    {
                        controller.Show();
                        return app.Run();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("小鼠没有成功启动。\n\n" + ex.Message, "小鼠同桌", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
