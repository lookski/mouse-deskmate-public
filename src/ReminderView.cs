using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace MouseDeskmate
{
    internal sealed class ReminderView : Overlay
    {
        public readonly Border Surface;
        public readonly TextBox NameInput, TimeInput;
        public readonly Button Add;
        private readonly Controller _app;
        private readonly TextBlock _status, _summary;
        private readonly StackPanel _list;

        public ReminderView(Controller app) : base(338)
        {
            _app = app;
            Title = "小鼠同桌 · 待办与提醒";
            SizeToContent = SizeToContent.Height;
            Surface = Theme.Card(Theme.Paper, 20, new Thickness(15, 13, 15, 13), true);
            var items = new StackPanel();
            Surface.Child = items; Content = Surface;

            var heading = new DockPanel { Margin = new Thickness(1, 0, 0, 10) };
            var close = Theme.Button("×", Close, "关闭待办面板"); close.Width = 29;
            var back = Theme.Button("返回", app.OpenPanel, "返回同桌面板"); back.Margin = new Thickness(0, 0, 5, 0);
            DockPanel.SetDock(close, Dock.Right); heading.Children.Add(close);
            DockPanel.SetDock(back, Dock.Right); heading.Children.Add(back);
            var title = Theme.Text("待办与提醒", 22, Theme.Ink, true); title.VerticalAlignment = VerticalAlignment.Center;
            heading.Children.Add(title); items.Children.Add(heading);

            var entry = Theme.Card(Theme.Pale, 13, new Thickness(10));
            var fields = new StackPanel(); entry.Child = fields; items.Children.Add(entry);
            fields.Children.Add(Theme.Text("要做什么？", 12, Theme.Violet, true));
            NameInput = Input("待办内容", ReminderBook.TitleLimit, "例如：发会议纪要");
            NameInput.Margin = new Thickness(0, 4, 0, 7); fields.Children.Add(NameInput);
            var line = new DockPanel();
            TimeInput = Input("提醒时间", 16, "数字表示几分钟后；时:分表示下次该时刻。也可以留空。");
            TimeInput.Margin = new Thickness(0, 0, 6, 0);
            Add = Theme.Button("添加待办", Submit); Theme.Style(Add, true);
            DockPanel.SetDock(Add, Dock.Right); line.Children.Add(Add); line.Children.Add(TimeInput); fields.Children.Add(line);
            fields.Children.Add(new TextBlock { Text = "留空不提醒 · 30 = 30 分钟后 · 21:30 = 下次 21:30", FontFamily = Theme.Font,
                FontSize = 10.5, Foreground = Theme.Muted, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap });
            _status = Theme.Text("", 11, Theme.Violet); _status.Margin = new Thickness(1, 4, 1, 0); items.Children.Add(_status);
            SetStatus(app.Reminders.LoadNote);

            _summary = Theme.Text("", 12, Theme.Violet, true); _summary.Margin = new Thickness(1, 9, 1, 5); items.Children.Add(_summary);
            _list = new StackPanel();
            items.Children.Add(new ScrollViewer { Content = _list, MaxHeight = 236, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            PreviewKeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.Key == Key.Escape) { e.Handled = true; Close(); }
                else if (e.Key == Key.Enter && (NameInput.IsKeyboardFocusWithin || TimeInput.IsKeyboardFocusWithin)) { e.Handled = true; Submit(); }
            };
        }

        public void StartTyping() { NameInput.Focus(); }

        private static TextBox Input(string name, int limit, string tooltip)
        {
            var box = new TextBox { FontFamily = Theme.Font, FontSize = 13, Foreground = Theme.Ink, Background = Theme.Light,
                BorderBrush = Theme.Line, BorderThickness = new Thickness(1), Padding = new Thickness(6, 4, 6, 4),
                MinHeight = 28, MaxLength = limit, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = tooltip };
            AutomationProperties.SetName(box, name);
            return box;
        }

        private void SetStatus(string text)
        {
            _status.Text = text ?? "";
            _status.Visibility = String.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Submit()
        {
            string err = _app.AddReminder(NameInput.Text, TimeInput.Text);
            if (err == null)
            {
                NameInput.Clear(); TimeInput.Clear(); StartTyping();
            }
            SetStatus(err ?? "已保存到待办。");
        }

        public void Render(DateTime nowUtc)
        {
            _summary.Text = String.Format("待处理 · {0}", _app.Reminders.Count);
            _list.Children.Clear();
            if (_app.Reminders.Count == 0)
            {
                _list.Children.Add(Theme.Text("暂无待办。写一件想记住的事吧。", 12, Theme.Muted));
                return;
            }
            foreach (var r in _app.Reminders.Items) AddRow(r, nowUtc);
        }

        private void AddRow(Reminder r, DateTime nowUtc)
        {
            bool due = r.IsDue(nowUtc);
            var card = Theme.Card(due ? Theme.Pale : Theme.Light, 10, new Thickness(8, 6, 8, 6), true);
            card.Margin = new Thickness(0, 0, 0, 5);
            var stack = new StackPanel(); card.Child = stack;
            var text = Theme.Text(r.Title, 13, Theme.Ink, true); text.ToolTip = r.Title; stack.Children.Add(text);
            var row = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
            var done = Theme.Button("完成", () => SetStatus(_app.ChangeReminder(r.Id, false) ?? "已完成。"), "完成：" + r.Title);
            done.Padding = new Thickness(7, 1, 7, 1); done.MinHeight = 23;
            DockPanel.SetDock(done, Dock.Right); row.Children.Add(done);
            if (due)
            {
                var later = Theme.Button("晚 10 分钟", () => SetStatus(_app.ChangeReminder(r.Id, true) ?? "已延后 10 分钟。"), "延后十分钟：" + r.Title);
                later.Padding = new Thickness(6, 1, 6, 1); later.MinHeight = 23;
                later.Margin = new Thickness(0, 0, 4, 0);
                DockPanel.SetDock(later, Dock.Right); row.Children.Add(later);
            }
            var label = Theme.Text(TimeLabel(r, due, nowUtc), 10.5, due ? Theme.Violet : Theme.Muted, due);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(label); stack.Children.Add(row);
            _list.Children.Add(card);
        }

        private static string TimeLabel(Reminder r, bool due, DateTime nowUtc)
        {
            if (r.DueUtcTicks == 0) return "未设提醒";
            var local = new DateTime(r.DueUtcTicks, DateTimeKind.Utc).ToLocalTime();
            var today = nowUtc.ToLocalTime().Date;
            string day = local.Date == today ? "今天" : local.Date == today.AddDays(1) ? "明天" : local.ToString("M-d");
            return (due ? "已到点 · " : "") + day + " " + local.ToString("HH:mm");
        }
    }
}
