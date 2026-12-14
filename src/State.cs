using System;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace MouseDeskmate
{
    internal enum Coat { Gold, Soot, Snow }
    internal enum ClockPhase { Ready, Running, Paused, Done }

    internal sealed class FocusClock
    {
        public const int Focus = 25 * 60;
        public const int Rest = 5 * 60;
        public ClockPhase Phase { get; private set; }
        public int Duration { get; private set; }
        public long Deadline { get; private set; }
        public int PausedSeconds { get; private set; }
        public bool Busy { get { return Phase == ClockPhase.Running || Phase == ClockPhase.Paused; } }
        public bool IsRest { get { return Duration == Rest; } }

        public FocusClock() { Reset(Focus); }

        public void Reset(int seconds)
        {
            Duration = seconds == Rest ? Rest : Focus;
            Deadline = 0;
            PausedSeconds = 0;
            Phase = ClockPhase.Ready;
        }

        public int Remaining(DateTime now)
        {
            if (Phase == ClockPhase.Running)
            {
                double seconds = Math.Ceiling((Deadline - now.Ticks) / (double)TimeSpan.TicksPerSecond);
                return (int)Math.Max(0, Math.Min(Duration, seconds));
            }
            if (Phase == ClockPhase.Paused) return PausedSeconds;
            return Phase == ClockPhase.Done ? 0 : Duration;
        }

        public bool Tick(DateTime now)
        {
            if (Phase != ClockPhase.Running || now.Ticks < Deadline) return false;
            Phase = ClockPhase.Done;
            Deadline = 0;
            return true;
        }

        public void Toggle(DateTime now)
        {
            if (Tick(now)) return;
            if (Phase == ClockPhase.Running)
            {
                PausedSeconds = Remaining(now);
                Deadline = 0;
                Phase = ClockPhase.Paused;
                return;
            }
            Deadline = now.AddSeconds(Phase == ClockPhase.Paused ? PausedSeconds : Duration).Ticks;
            PausedSeconds = 0;
            Phase = ClockPhase.Running;
        }

        public void Restore(int duration, ClockPhase phase, long deadline, int pausedSeconds)
        {
            Reset(duration);
            if (phase == ClockPhase.Running && deadline > 0 && deadline <= DateTime.MaxValue.Ticks)
            {
                Phase = phase;
                Deadline = deadline;
            }
            else if (phase == ClockPhase.Paused && pausedSeconds > 0 && pausedSeconds <= Duration)
            {
                Phase = phase;
                PausedSeconds = pausedSeconds;
            }
            else if (phase == ClockPhase.Done) Phase = phase;
        }
    }

    internal sealed class Settings
    {
        public Coat Coat;
        public PetStyle Style = PetStyle.Soft;
        public bool PassThrough;
        public bool Motion = true;
        public int? X, Y;
        public int Fact;
        public readonly FocusClock Clock = new FocusClock();

        public static Settings Load(string path)
        {
            var value = new Settings();
            try
            {
                using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 16384 }))
                {
                    var root = XDocument.Load(reader).Root;
                    if (root == null || root.Name != "MouseDeskmate") return value;
                    Coat coat;
                    PetStyle style;
                    ClockPhase phase;
                    if (Enum.TryParse((string)root.Attribute("coat"), out coat) && Enum.IsDefined(typeof(Coat), coat)) value.Coat = coat;
                    if (Enum.TryParse((string)root.Attribute("style"), out style) && Enum.IsDefined(typeof(PetStyle), style)) value.Style = style;
                    value.PassThrough = (string)root.Attribute("pass") == "1";
                    value.Motion = (string)root.Attribute("motion") != "0";
                    value.X = Integer(root, "x");
                    value.Y = Integer(root, "y");
                    value.Fact = Math.Max(0, Math.Min(Content.Facts.Length - 1, Integer(root, "fact") ?? 0));
                    long deadline;
                    long.TryParse((string)root.Attribute("deadlineUtcTicks"), NumberStyles.Integer, CultureInfo.InvariantCulture, out deadline);
                    if (Enum.TryParse((string)root.Attribute("phase"), out phase))
                        value.Clock.Restore(Integer(root, "duration") ?? FocusClock.Focus, phase, deadline, Integer(root, "paused") ?? 0);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            return value;
        }

        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var root = new XElement("MouseDeskmate",
                    new XAttribute("coat", Coat), new XAttribute("style", Style), new XAttribute("pass", PassThrough ? 1 : 0),
                    new XAttribute("motion", Motion ? 1 : 0), new XAttribute("fact", Fact),
                    new XAttribute("duration", Clock.Duration), new XAttribute("phase", Clock.Phase),
                    new XAttribute("deadlineUtcTicks", Clock.Deadline), new XAttribute("paused", Clock.PausedSeconds));
                if (X.HasValue && Y.HasValue) { root.SetAttributeValue("x", X.Value); root.SetAttributeValue("y", Y.Value); }
                // Serialize before opening the file. A malformed or interrupted write falls back to defaults on load.
                File.WriteAllText(path, root.ToString(SaveOptions.DisableFormatting));
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static int? Integer(XElement root, string name)
        {
            int result;
            return Int32.TryParse((string)root.Attribute(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ? (int?)result : null;
        }
    }

    internal sealed class Fact
    {
        public readonly string Title, Body, Source;
        public Fact(string title, string body, string source) { Title = title; Body = body; Source = source; }
    }

    internal static class Content
    {
        public static readonly Coat[] Coats = { Coat.Soot, Coat.Snow, Coat.Gold };
        public static string Name(Coat c) { return c == Coat.Soot ? "墨墨" : c == Coat.Snow ? "雪团" : "麦芽"; }
        public static string ColorName(Coat c) { return c == Coat.Soot ? "黑色" : c == Coat.Snow ? "白色" : "金白花"; }

        public static readonly Fact[] Facts = {
            new Fact("小鼠，不是仓鼠", "我是小家鼠（Mus musculus）。看我的尖尖鼻口和细长尾巴，这两样在桌宠身上也保留了。", "Merck Veterinary Manual"),
            new Fact("我有夜班", "小鼠多在黄昏和夜间活动。白天看见我睡着了，让我继续做梦就好。", "RSPCA · 行为"),
            new Fact("给自己盖个窝", "小鼠会把能撕碎的纸材搬到一起，搭一个能钻进去休息的窝。", "RSPCA · 居住环境"),
            new Fact("隧道探险家", "藏身处和隧道让小鼠能探索，也能在想躲起来时有地方可去。", "RSPCA · 行为"),
            new Fact("外衣不止白色", "宠物小鼠有许多毛色和花纹。墨墨、雪团和麦芽是三种外衣，不是三种动物。", "Merck Veterinary Manual"),
            new Fact("温柔地接住我", "比起从尾巴拎起，让小鼠走进隧道或用双手轻托，更能减少紧张。", "NC3Rs · 温和抓取")
        };
    }
}
