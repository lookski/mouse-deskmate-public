using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Threading;

namespace MouseDeskmate
{
    internal sealed partial class Controller
    {
        private readonly DispatcherTimer _reminderPulse = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly HashSet<Guid> _shownReminders = new HashSet<Guid>();
        private bool _reminderBalloon, _notifyReminders;
        public ReminderView ReminderPanel { get; private set; }
        public ReminderBook Reminders { get; private set; }
        public int DueReminders { get; private set; }

        private void InitReminders(string settingsPath, bool notifyReminders)
        {
            Reminders = new ReminderBook(Path.Combine(Path.GetDirectoryName(settingsPath), "reminders.xml"));
            _notifyReminders = notifyReminders;
            _reminderPulse.Tick += delegate { TickReminders(DateTime.UtcNow); };
        }

        public void OpenReminderPanel()
        {
            if (ReminderPanel != null) { ReminderPanel.Activate(); return; }
            ClosePanel();
            var view = new ReminderView(this) { Opacity = 0 };
            ReminderPanel = view;
            view.Closed += delegate { if (ReminderPanel == view) ReminderPanel = null; };
            view.Render(DateTime.UtcNow);
            view.Show();
            AlignPanel();
            view.Opacity = 1;
            view.Activate();
            view.StartTyping();
        }

        public string AddReminder(string text, string time)
        {
            var now = DateTime.UtcNow;
            long due;
            if (!ReminderBook.TryTime(time, now, TimeZoneInfo.Local, out due))
                return "请填 1–10080 分钟或 24 小时制时间（如 21:30）。";
            string error = Reminders.Add(text, due);
            if (error == null) TickReminders(now, true);
            return error;
        }

        public string ChangeReminder(Guid id, bool snooze)
        {
            var now = DateTime.UtcNow;
            string error = Reminders.Change(id, snooze ? (long?)now.AddMinutes(10).Ticks : null);
            if (error == null)
            {
                _shownReminders.Remove(id);
                TickReminders(now, true);
            }
            return error;
        }

        // Signal once per schedule, and keep every overdue item visible until handled.
        internal int TickReminders(DateTime now, bool changed = false)
        {
            int due = 0, newDue = 0;
            bool future = false;
            string first = null;
            foreach (var r in Reminders.Items)
            {
                if (!r.IsDue(now)) { if (r.DueUtcTicks > 0) future = true; continue; }
                due++;
                if (!_shownReminders.Add(r.Id)) continue;
                newDue++;
                if (first == null) first = r.Title;
            }
            if (future) _reminderPulse.Start(); else _reminderPulse.Stop();
            if (due != DueReminders || changed)
            {
                DueReminders = due;
                if (ReminderPanel != null) { ReminderPanel.Render(now); AlignPanel(); }
                Refresh();
            }
            if (newDue > 0 && _tray != null && _notifyReminders)
            {
                _reminderBalloon = true;
                _tray.BalloonTipTitle = "小鼠同桌 · 待办到点";
                _tray.BalloonTipText = newDue == 1 ? first : String.Format("{0} 条待办到点，打开清单查看。", newDue);
                _tray.ShowBalloonTip(6000);
            }
            return newDue;
        }
    }
}
