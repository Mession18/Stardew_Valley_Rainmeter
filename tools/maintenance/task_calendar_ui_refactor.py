from pathlib import Path
R=Path(__file__).resolve().parents[2]
# Keep this pass focused: visual layout and hit area preparation only.
p=R/'src/Helper/Calendar/AgendaDrawing.cs'
s=p.read_text(encoding='utf-8')
s=s.replace('Text(g, title, new Rectangle(32, 20, 310, 42), 24, Art.Ink);','Text(g, title, new Rectangle(32, 20, 310, 42), 24, Art.Ink);\n            Text(g, "标题切换 / 空白区域拖动", new Rectangle(32, 64, 310, 18), 13, Color.FromArgb(150,120,80));')
p.write_text(s,encoding='utf-8')

p=R/'src/Helper/Calendar/CalendarDrawing.cs'
s=p.read_text(encoding='utf-8')
s=s.replace('Text(g, "待" + pending + " · 完" + complete, new Rectangle(r.X + 5, r.Y + 50, r.Width - 10, 18), 17, pending == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);','Text(g, "待" + pending + " 完" + complete + " 未" + Math.Max(0, pending), new Rectangle(r.X + 5, r.Y + 49, r.Width - 10, 18), 15, pending == 0 ? Color.FromArgb(69, 115, 57) : Art.Ink, Center);')
s=s.replace('Text(g, label, new Rectangle(r.X + 8, r.Y + 30, r.Width - 16, 20), info.labels.Length > 1 ? 15 : 18, info.special ? EventAppearance.ColorOf(info.color) : Art.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);','Text(g, label, new Rectangle(r.X + 8, r.Y + 28, r.Width - 16, 22), info.labels.Length > 1 ? 14 : 17, info.special ? EventAppearance.ColorOf(info.color) : Art.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);')
p.write_text(s,encoding='utf-8')
print('Prepared calendar and agenda visual changes.')
