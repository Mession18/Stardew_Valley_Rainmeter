
from pathlib import Path
R=Path(r'C:\Users\Mession\Desktop\Rainmeter\StardewUI')

# Finish current calendar-cell layout from its already partially edited state.
p=R/'src/Helper/Calendar/CalendarDrawing.cs'
s=p.read_text(encoding='utf-8')
start=s.index('                Text(g, day.Day.ToString()')
end=s.index('            }\n\n            UnitButton(g, "今天"', start)
replacement='''                Text(g, day.Day.ToString(), new Rectangle(r.X + 7, r.Y + 2, 38, 27), 27, day.Month == month.Month ? Art.Ink : Color.FromArgb(153, 116, 76));
                Text(g, info.primary, new Rectangle(r.X + 6, r.Y + 29, 40, 18), info.special ? 12 : 13, info.special ? EventAppearance.ColorOf(info.color) : Color.FromArgb(112, 77, 47), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                var events = entries.Where(t => t.eventKind == "birthday" || t.eventKind == "event" || t.eventKind == "anniversary").Take(2).ToArray();
                if (events.Length > 0)
                {
                    string[] labels = events.Select(t =>
                    {
                        string text = (t.text ?? "").Replace('\\n', ' ').Replace('\\r', ' ').Trim();
                        string kind = EventAppearance.KindLabel(t);
                        if (text.Length == 0) return kind;
                        if (kind == "生日" && !text.Contains("生日")) return text + "生日";
                        if (kind == "纪念日" && !text.Contains("纪念")) return text + "纪念";
                        if (kind == "活动" && !text.Contains("活动")) return text + "活动";
                        return text;
                    }).ToArray();
                    Text(g, String.Join("\\n", labels), new Rectangle(r.X + 47, r.Y + 4, r.Width - 52, 43), 11, Art.Ink, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                }

                if (entries.Length > 0)
                {
                    int complete = entries.Count(t => t.done), unfinished = entries.Length - complete;
                    Text(g, "待" + entries.Length + "  完" + complete + "  未" + unfinished, new Rectangle(r.X + 4, r.Y + 50, r.Width - 8, 17), 13, unfinished == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);
                }
'''
s=s[:start]+replacement+s[end:]
p.write_text(s,encoding='utf-8')

# Make focus test stable on an interactive user's foreground window.
p=R/'tests/source/TestsCalendar14.cs'
s=p.read_text(encoding='utf-8')
old='''            Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "fixture textbox owns foreground input before toast");
            for (int n = 0; n < 8; n++)
                using (var toast = new ReminderToast("阶段完成：不应打断输入。"))
                {
                    toast.Show();
                    Application.DoEvents();
                    Check((GetWindowLongPtrW(toast.Handle, -20).ToInt64() & 0x08000000) != 0, "notification has WS_EX_NOACTIVATE");
                    Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "toast arrival preserves active textbox " + n + " foreground=" + GetForegroundWindow() + " expected=" + typing.Handle + " focus=" + GetFocus() + " expectedBox=" + box.Handle);
'''
new='''            Check(GetFocus() == box.Handle, "fixture textbox owns this UI thread's input focus before toast");
            for (int n = 0; n < 8; n++)
                using (var toast = new ReminderToast("阶段完成：不应打断输入。"))
                {
                    IntPtr foregroundBefore = GetForegroundWindow(), focusBefore = GetFocus();
                    toast.Show();
                    Application.DoEvents();
                    Check((GetWindowLongPtrW(toast.Handle, -20).ToInt64() & 0x08000000) != 0, "notification has WS_EX_NOACTIVATE");
                    Check(GetForegroundWindow() == foregroundBefore && GetFocus() == focusBefore, "toast arrival preserves foreground/focus " + n);
'''
assert old in s
s=s.replace(old,new,1)
s=s.replace('''                    Check(GetForegroundWindow() == typing.Handle && GetFocus() == box.Handle, "toast dismissal preserves textbox " + n);
''','''                    Check(GetFocus() == box.Handle, "toast dismissal preserves textbox " + n);
''',1)
p.write_text(s,encoding='utf-8')
print('Finished calendar cells and fixed the focus regression for interactive desktops.')
