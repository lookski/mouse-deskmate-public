using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace MouseDeskmate
{
    internal sealed class Reminder
    {
        public readonly Guid Id;
        public readonly string Title;
        public readonly long DueUtcTicks;

        public Reminder(Guid id, string title, long dueUtcTicks)
        { Id = id; Title = title; DueUtcTicks = dueUtcTicks; }

        public bool IsDue(DateTime nowUtc) { return DueUtcTicks > 0 && DueUtcTicks <= nowUtc.Ticks; }
    }

    internal sealed class ReminderBook
    {
        public const int TitleLimit = 80;
        private const int ItemLimit = 100, MinuteLimit = 7 * 24 * 60;
        private readonly string _path;
        private List<Reminder> _items = new List<Reminder>();
        private bool _unreadable;
        public string LoadNote { get; private set; }
        public int Count { get { return _items.Count; } }
        public IEnumerable<Reminder> Items { get { return _items.OrderBy(r => r.DueUtcTicks == 0 ? long.MaxValue : r.DueUtcTicks); } }

        public ReminderBook(string path)
        {
            _path = path;
            List<Reminder> found;
            if (TryRead(path, out found)) _items = found;
            else if (TryRead(path + ".bak", out found))
            {
                _items = found;
                LoadNote = "已读入上一份待办备份，最后一次修改可能未保留。";
            }
            else if (File.Exists(path) || File.Exists(path + ".bak"))
            {
                _unreadable = true;
                LoadNote = "不能读取待办文件。原文件未改动。";
            }
        }

        public static bool TryTime(string raw, DateTime nowUtc, TimeZoneInfo zone, out long due)
        {
            string input = (raw ?? "").Trim();
            due = 0;
            if (input.Length == 0) return true;
            var chars = input.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= '０' && chars[i] <= '９') chars[i] = (char)('0' + chars[i] - '０');
                else if (chars[i] == '：') chars[i] = ':';
            }
            input = new string(chars);
            int minutes;
            string relative = input.EndsWith("分钟", StringComparison.Ordinal) ? input.Substring(0, input.Length - 2).TrimEnd() : input;
            if (Int32.TryParse(relative, NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
            {
                if (minutes < 1 || minutes > MinuteLimit) return false;
                due = nowUtc.AddMinutes(minutes).Ticks;
                return true;
            }
            DateTime hm;
            if (!DateTime.TryParseExact(input, new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture,
                DateTimeStyles.NoCurrentDateDefault, out hm)) return false;
            var local = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone);
            var target = DateTime.SpecifyKind(local.Date + hm.TimeOfDay, DateTimeKind.Unspecified);
            if (target <= local) target = target.AddDays(1);
            if (zone.IsInvalidTime(target)) return false;
            due = TimeZoneInfo.ConvertTimeToUtc(target, zone).Ticks;
            return true;
        }

        public string Add(string title, long due)
        {
            title = (title ?? "").Trim();
            if (title.Length == 0 || title.Length > TitleLimit) return "请写一条待办，最多 80 个字。";
            if (_items.Count >= ItemLimit) return "最多保留 100 条待办，请先完成几条。";
            if (due < 0 || due > DateTime.MaxValue.Ticks) return "提醒时间不在支持范围内。";
            try { XmlConvert.VerifyXmlChars(title); }
            catch (XmlException) { return "待办中有无法保存的字符。"; }
            var next = new List<Reminder>(_items) { new Reminder(Guid.NewGuid(), title, due) };
            return Save(next);
        }

        public string Change(Guid id, long? newDue)
        {
            int index = _items.FindIndex(r => r.Id == id);
            if (index < 0) return "这条待办已处理。";
            var next = new List<Reminder>(_items);
            if (newDue.HasValue) next[index] = new Reminder(id, next[index].Title, newDue.Value);
            else next.RemoveAt(index);
            return Save(next);
        }

        private static bool TryRead(string path, out List<Reminder> result)
        {
            result = new List<Reminder>();
            try
            {
                using (var reader = XmlReader.Create(path, new XmlReaderSettings {
                    DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 131072 }))
                {
                    var root = XDocument.Load(reader).Root;
                    if (root == null || root.Name != "MouseDeskmateReminders") return false;
                    var seen = new HashSet<Guid>();
                    foreach (var row in root.Elements())
                    {
                        long due;
                        Guid id;
                        if (row.Name != "Task" || row.HasElements || result.Count >= ItemLimit ||
                            !Guid.TryParseExact((string)row.Attribute("id"), "N", out id) || !seen.Add(id) ||
                            !Int64.TryParse((string)row.Attribute("dueUtcTicks"), NumberStyles.None, CultureInfo.InvariantCulture, out due) ||
                            due > DateTime.MaxValue.Ticks || row.Value.Trim().Length == 0 || row.Value.Length > TitleLimit) return false;
                        result.Add(new Reminder(id, row.Value, due));
                    }
                }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            catch (XmlException) { return false; }
        }

        private static string Encode(IEnumerable<Reminder> items)
        {
            return new XElement("MouseDeskmateReminders", items.Select(r => new XElement("Task",
                new XAttribute("id", r.Id.ToString("N")), new XAttribute("dueUtcTicks", r.DueUtcTicks), r.Title)))
                .ToString(SaveOptions.DisableFormatting);
        }

        private string Save(List<Reminder> next)
        {
            if (_unreadable) return LoadNote;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                // Keep the last valid snapshot in case the new write is interrupted.
                File.WriteAllText(_path + ".bak", Encode(_items));
                File.WriteAllText(_path, Encode(next));
                _items = next;
                LoadNote = null;
                return null;
            }
            catch (IOException) { return "待办未能保存，这次没有修改。"; }
            catch (UnauthorizedAccessException) { return "没有待办文件的写入权限，这次没有修改。"; }
        }
    }
}
