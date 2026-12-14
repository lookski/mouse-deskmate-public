using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MouseDeskmate
{
    internal static class Smoke
    {
        internal static int Run(string dir)
        {
            Directory.CreateDirectory(dir);
            var log = new List<string>();
            string isolated = Path.Combine(dir, "test-data-" + Guid.NewGuid().ToString("N"));
            string state = Path.Combine(isolated, "smoke-settings.xml");
            var t0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            CheckReminders(t0, isolated, log);
            CheckSkinAssets(isolated, log);
            var c = new FocusClock();
            Check(c.Remaining(t0) == 1500, "default 25-minute session");
            c.Toggle(t0);
            Check(c.Remaining(t0.AddMinutes(9)) == 960, "elapsed clock uses absolute UTC deadline");
            c.Toggle(t0.AddMinutes(9));
            Check(c.Phase == ClockPhase.Paused && c.Remaining(t0.AddHours(4)) == 960, "paused time does not elapse");
            c.Toggle(t0.AddHours(4));
            Check(c.Tick(t0.AddHours(5)) && !c.Tick(t0.AddHours(5)), "wake after deadline completes only once");
            c.Reset(FocusClock.Rest);
            c.Toggle(t0);
            var settings = new Settings { Coat = Coat.Snow, Style = PetStyle.Felt, X = -500, Y = 30, Fact = 2, Motion = false };
            settings.Clock.Restore(c.Duration, c.Phase, c.Deadline, c.PausedSeconds);
            Check(settings.Save(state), "save a rest deadline to local settings");
            var restored = Settings.Load(state);
            Check(restored.Coat == Coat.Snow && restored.Style == PetStyle.Felt && !restored.Motion && restored.X == -500 && restored.Fact == 2 &&
                restored.Clock.Remaining(t0.AddMinutes(1)) == 240 && restored.Clock.Tick(t0.AddHours(1)), "rest, coat and position restored");
            Check(new Settings { Motion = false }.Save(state), "prepare clean runtime test settings");
            var snapped = Desktop.Fit(new PixelRect(-1920, 0, 0, 1040), 200, 150, new PixelPoint(-1914, 885), 24);
            Check(snapped.X == -1920 && snapped.Y == 890, "snap at a negative-origin monitor edge");
            var clamped = Desktop.Fit(new PixelRect(0, 0, 1920, 1040), 200, 150, new PixelPoint(-10000, 9000), 0);
            Check(clamped.X == 0 && clamped.Y == 890, "clamp a disconnected-monitor position");

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using (var demo = new Controller(app, state, false))
            {
                demo.Show();
                demo.OpenPanel();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(650) };
                timer.Tick += delegate {
                    timer.Stop();
                    try
                    {
                        var panel = demo.Panel;
                        var h = Desktop.Handle(demo.Pet);
                        Check(h != IntPtr.Zero && demo.Pet.IsVisible && demo.Pet.Topmost && demo.Pet.AllowsTransparency && panel.IsVisible, "native pet and panel displayed");
                        var hitAt = demo.Pet.PointToScreen(new Point(60, 72));
                        var pixel = new PixelPoint((int)hitAt.X, (int)hitAt.Y);
                        Check(Desktop.WindowFromPoint(pixel) == h, "visible mouse accepts OS hit tests");
                        Click(panel.Pass);
                        Check(demo.Data.PassThrough && Desktop.WindowFromPoint(pixel) != h, "OS hit test passes through the visible mouse");
                        Click(panel.Pass);
                        Check(!demo.Data.PassThrough && Desktop.WindowFromPoint(pixel) == h, "mouse interaction is restored");
                        panel = CheckAppearancePanel(demo, dir, state, log, panel);
                        for (int i = 1; i <= Content.Facts.Length; i++)
                        {
                            Click(panel.NextFact);
                            Check(demo.Data.Fact == i % Content.Facts.Length, "rotate fact " + i);
                        }
                        Click(panel.RestMode); Click(panel.Primary);
                        Check(demo.Data.Clock.IsRest && demo.Data.Clock.Phase == ClockPhase.Running, "panel starts 5-minute rest");
                        Click(panel.Primary);
                        Check(demo.Data.Clock.Phase == ClockPhase.Paused && Settings.Load(state).Clock.Phase == ClockPhase.Paused, "panel pauses and saves");
                        Click(panel.Primary);
                        Check(demo.Data.Clock.Phase == ClockPhase.Running, "panel resumes");
                        demo.Data.Clock.Restore(FocusClock.Rest, ClockPhase.Running, DateTime.UtcNow.AddSeconds(-1).Ticks, 0);
                        demo.TickTime();
                        Check(Settings.Load(state).Clock.Phase == ClockPhase.Done, "elapsed runtime session records completion");
                        demo.SetDuration(FocusClock.Focus);
                        demo.ToggleMotion();
                        panel.UpdateLayout();
                        MouseArt.Png(Path.Combine(dir, "panel.png"), panel.Surface,
                            (int)Math.Ceiling(panel.Surface.ActualWidth), (int)Math.Ceiling(panel.Surface.ActualHeight));
                        CheckReminderPanel(demo, dir, log, panel);
                        // Leave both panels closed while the real timer reaches the deadline.
                        demo.ReminderPanel.Close();
                        Check(demo.Reminders.Add("后台到点测试", DateTime.UtcNow.AddSeconds(1.2).Ticks) == null, "prepare a near deadline");
                        demo.TickReminders(DateTime.UtcNow, true);
                        var background = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
                        background.Tick += delegate {
                            background.Stop();
                            try
                            {
                                Check(demo.ReminderPanel == null && demo.Panel == null && demo.DueReminders == 1,
                                    "real dispatcher timer finds the due reminder with panels closed");
                                log.Insert(0, "PASS");
                                log.Add("Background due event observed with both panels closed.");
                                File.WriteAllLines(Path.Combine(dir, "smoke-report.txt"), log);
                                app.Shutdown(0);
                            }
                            catch (Exception ex)
                            {
                                log.Add(ex.ToString()); File.WriteAllLines(Path.Combine(dir, "smoke-report.txt"), log); app.Shutdown(1);
                            }
                        };
                        background.Start();
                    }
                    catch (Exception e)
                    {
                        log.Add(e.ToString());
                        File.WriteAllLines(Path.Combine(dir, "smoke-report.txt"), log);
                        app.Shutdown(1);
                    }
                };
                timer.Start();
                return app.Run();
            }
        }

        private static void CheckSkinAssets(string dir, List<string> log)
        {
            var unique = new HashSet<ImageSource>();
            foreach (var style in SkinArt.Styles)
                foreach (var coat in Content.Coats)
                {
                    var sprite = SkinArt.Sprite(style, coat) as BitmapSource;
                    Check(sprite != null && sprite.PixelWidth == 384 && sprite.PixelHeight == 224 && unique.Add(sprite),
                        "embedded bitmap: " + SkinArt.Key(style, coat));
                }
            Check(unique.Count == 18, "all 18 combinations loaded as bitmaps");
            string path = Path.Combine(dir, "legacy-settings.xml");
            File.WriteAllText(path, "<MouseDeskmate coat=\"Snow\" pass=\"1\" />");
            var legacy = Settings.Load(path);
            Check(legacy.Coat == Coat.Snow && legacy.Style == PetStyle.Soft && legacy.PassThrough, "legacy settings keep coat and flags");
            File.WriteAllText(path, "<MouseDeskmate coat=\"Soot\" style=\"999\" />");
            Check(Settings.Load(path).Style == PetStyle.Soft, "unknown style safely falls back to Soft");
            log.Add("18 independent embedded skin bitmaps and legacy settings passed.");
        }

        private static PanelView CheckAppearancePanel(Controller demo, string dir, string state, List<string> log, PanelView panel)
        {
            PetStyle activeStyle = demo.Data.Style;
            Coat activeCoat = demo.Data.Coat;
            ImageSource activeArt = demo.Pet.Art;
            Click(panel.AppearanceLink);
            var view = demo.AppearancePanel;
            Check(view != null && view.IsVisible && demo.Panel == null && !view.Apply.IsEnabled, "appearance opens with current look");
            foreach (var style in SkinArt.Styles)
            {
                Coat held = view.DraftCoat;
                Click(view.Styles[style]);
                Check(view.DraftStyle == style && view.DraftCoat == held, "style draft does not change coat");
                foreach (var coat in Content.Coats)
                {
                    Click(view.Coats[coat]);
                    Check(view.DraftStyle == style && view.DraftCoat == coat && ReferenceEquals(view.PreviewArt, SkinArt.Sprite(style, coat)),
                        "coat draft keeps its style and selects the equivalent preview sprite");
                }
            }
            Check(demo.Data.Style == activeStyle && demo.Data.Coat == activeCoat && ReferenceEquals(demo.Pet.Art, activeArt) &&
                Settings.Load(state).Style == activeStyle, "preview leaves active pet and saved settings unchanged");
            Click(view.Back);
            Check(demo.AppearancePanel == null && demo.Panel != null, "back closes and discards the draft");
            Click(demo.Panel.AppearanceLink);
            view = demo.AppearancePanel;
            Check(view.DraftStyle == activeStyle && view.DraftCoat == activeCoat, "reopening drops unapplied changes");
            Click(view.Styles[PetStyle.Felt]);
            Click(view.Coats[Coat.Snow]);
            Click(view.Apply);
            var reloaded = Settings.Load(state);
            Check(demo.Data.Style == PetStyle.Felt && demo.Data.Coat == Coat.Snow &&
                ReferenceEquals(view.PreviewArt, demo.Pet.Art) && reloaded.Style == PetStyle.Felt && reloaded.Coat == Coat.Snow && !view.Apply.IsEnabled,
                "apply changes the actual displayed asset and saves both independent settings");
            view.UpdateLayout();
            MouseArt.Png(Path.Combine(dir, "appearance-panel.png"), view.Surface,
                (int)Math.Ceiling(view.Surface.ActualWidth), (int)Math.Ceiling(view.Surface.ActualHeight));
            Click(view.Back);
            Check(demo.Panel != null && demo.AppearancePanel == null, "return from appearance to the main panel");
            log.Add("All 18 drafts, separate selectors, cancel, apply, saved look, and live desktop sprite passed.");
            return demo.Panel;
        }

        private static void CheckReminders(DateTime now, string dir, List<string> log)
        {
            var zone = TimeZoneInfo.CreateCustomTimeZone("UTC+8 test", TimeSpan.FromHours(8), "+08:00", "+08:00");
            long due;
            Check(ReminderBook.TryTime("", now, zone, out due) && due == 0, "untimed task");
            Check(ReminderBook.TryTime("３０ 分钟", now, zone, out due) && due == now.AddMinutes(30).Ticks, "relative minutes and full-width input");
            Check(ReminderBook.TryTime("21:30", now, zone, out due) && due == now.AddHours(13.5).Ticks, "same-day local time");
            Check(ReminderBook.TryTime("２１：３０", now.AddHours(14), zone, out due) && due == now.AddDays(1).AddHours(13.5).Ticks, "past local time rolls to tomorrow");
            Check(!ReminderBook.TryTime("0", now, zone, out due) && !ReminderBook.TryTime("25:80", now, zone, out due), "reject invalid reminders");
            string probe = Path.Combine(dir, "recover-test.xml");
            var book = new ReminderBook(probe);
            Check(book.Add("提醒一", now.Ticks) == null && book.Add("普通待办", 0) == null && new ReminderBook(probe).Count == 2, "save and reload both reminder types");
            File.WriteAllText(probe, "<!malformed");
            var recovered = new ReminderBook(probe);
            Check(recovered.Count == 1 && recovered.Items.Single().Title == "提醒一" && recovered.LoadNote != null, "restore the last valid backup");
            log.Add("Relative, local time, tomorrow rollover, invalid input, and backup recovery passed.");
        }

        private static void CheckReminderPanel(Controller demo, string dir, List<string> log, PanelView panel)
        {
            Click(panel.ReminderLink);
            var view = demo.ReminderPanel;
            Check(view != null && view.IsVisible && demo.Panel == null, "open real reminder panel from main panel");
            view.NameInput.Text = "发会议纪要";
            view.TimeInput.Text = "25:80";
            Click(view.Add);
            Check(demo.Reminders.Count == 0 && view.NameInput.Text == "发会议纪要", "invalid time does not lose draft");
            view.TimeInput.Text = "30";
            Click(view.Add);
            var task = demo.Reminders.Items.Single();
            var deadline = new DateTime(task.DueUtcTicks, DateTimeKind.Utc);
            Check(view.NameInput.Text == "" && deadline > DateTime.UtcNow.AddMinutes(29), "add timed task through actual controls");
            Check(demo.TickReminders(deadline.AddTicks(-1)) == 0 && demo.TickReminders(deadline) == 1 &&
                demo.TickReminders(deadline) == 0 && demo.DueReminders == 1, "deadline fires once and leaves an overdue indicator");
            view.UpdateLayout();
            MouseArt.Png(Path.Combine(dir, "reminders-panel.png"), view.Surface,
                (int)Math.Ceiling(view.Surface.ActualWidth), (int)Math.Ceiling(view.Surface.ActualHeight));
            var earliest = DateTime.UtcNow.AddMinutes(10).Ticks;
            Click(FindButton(view.Surface, "延后十分钟：发会议纪要"));
            var delayed = demo.Reminders.Items.Single();
            Check(delayed.DueUtcTicks >= earliest && demo.DueReminders == 0, "snooze overdue item for ten minutes");
            Click(FindButton(view.Surface, "完成：发会议纪要"));
            Check(demo.Reminders.Count == 0, "complete and remove from pending view");
            view.NameInput.Text = "拿快递";
            Click(view.Add);
            Check(demo.Reminders.Items.Single().DueUtcTicks == 0, "add a task without a reminder");
            log.Add("WPF add, invalid input, due badge, snooze, complete, and untimed task passed.");
        }

        private static Button FindButton(DependencyObject root, string name)
        {
            var b = root as Button;
            if (b != null && AutomationProperties.GetName(b) == name) return b;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
            {
                var node = child as DependencyObject;
                if (node == null) continue;
                var result = FindButton(node, name);
                if (result != null) return result;
            }
            return null;
        }

        private static void Click(Button button)
        {
            Check(button != null, "button is present in the view");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        private static void Check(bool result, string name)
        {
            if (!result) throw new InvalidOperationException("Failed: " + name);
        }
    }
}
