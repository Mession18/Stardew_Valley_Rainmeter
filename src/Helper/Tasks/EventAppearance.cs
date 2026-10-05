// Event appearance is independent of task timing and recurrence progress.
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

static class EventAppearance
{
    public static readonly string[] Kinds =
    {
        "task",
        "event",
        "birthday",
        "anniversary"
    };
    public static readonly string[] Effects =
    {
        "none",
        "glow",
        "sparkle",
        "confetti",
        "hearts"
    };
    public static readonly string[] Colors =
    {
        "",
        "CE638B",
        "5592BC",
        "6E9954",
        "9271B4",
        "D58B3D",
        "C65542",
        "custom"
    };
    public static Color ColorOf(string value)
    {
        int n;
        string hex = (value ?? "").Trim().TrimStart('#');
        return hex.Length == 6 && Int32.TryParse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out n) ? Color.FromArgb((n >> 16) & 255, (n >> 8) & 255, n & 255) : Color.FromArgb(193, 128, 53);
    }

    public static string NormalizeColor(string value)
    {
        if (String.IsNullOrWhiteSpace(value))
            return "";
        string s = value.Trim().TrimStart('#').ToUpperInvariant();
        int n;
        if (s.Length != 6 || !Int32.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out n))
            throw new ArgumentException("颜色请填写6位十六进制色值，例如 CE638B。");
        return s;
    }

    public static string KindLabel(TaskItem t)
    {
        return t.eventKind == "birthday" ? "生日" : t.eventKind == "anniversary" ? "纪念日" : t.eventKind == "event" ? "活动" : "任务";
    }

    public static void DrawEffect(Graphics g, Rectangle cell, string effect, Color color, int frame)
    {
        if (effect == "none" || String.IsNullOrEmpty(effect))
            return;
        var saved = g.Save();
        g.SetClip(cell);
        int phase = frame % 2;
        using (var pen = new Pen(Color.FromArgb(phase == 0 ? 105 : 210, color), effect == "glow" ? 3 : 2))
            g.DrawRectangle(pen, cell.X + 3, cell.Y + 3, cell.Width - 7, cell.Height - 7);
        if (effect != "glow")
        {
            using (var brush = new SolidBrush(Color.FromArgb(phase == 0 ? 180 : 250, color)))
            {
                for (int i = 0; i < 3; i++)
                {
                    int x = cell.X + 9 + (i * 29 + phase * 7) % Math.Max(1, cell.Width - 20);
                    int y = cell.Y + 7 + ((i + phase) % 2) * Math.Max(1, cell.Height - 20);
                    if (effect == "hearts")
                    {
                        g.FillRectangle(brush, x, y, 3, 3);
                        g.FillRectangle(brush, x + 5, y, 3, 3);
                        g.FillRectangle(brush, x + 1, y + 2, 6, 3);
                        g.FillRectangle(brush, x + 3, y + 5, 2, 2);
                    }
                    else if (effect == "confetti")
                        g.FillRectangle(brush, x, y, i % 2 == 0 ? 5 : 3, i % 2 == 0 ? 3 : 5);
                    else
                    {
                        g.FillRectangle(brush, x + 2, y, 2, 8);
                        g.FillRectangle(brush, x, y + 3, 6, 2);
                    }
                }
            }
        }

        g.Restore(saved);
    }
}

partial class EventAppearanceEditor : UnitPanel
{
    readonly WoodChoice kind, color, effect;
    readonly WoodText custom;
    readonly UnitLabel customLabel;
    public event EventHandler KindChanged;
    public string Kind
    {
        get
        {
            return EventAppearance.Kinds[Math.Max(0, kind.SelectedIndex)];
        }
    }

    public string Effect
    {
        get
        {
            return EventAppearance.Effects[Math.Max(0, effect.SelectedIndex)];
        }
    }

    public string ColorValue
    {
        get
        {
            return EventAppearance.NormalizeColor(color.SelectedIndex == 7 ? custom.Text : EventAppearance.Colors[Math.Max(0, color.SelectedIndex)]);
        }
    }

    public EventAppearanceEditor(int width, TaskItem item)
    {
        Name = "EventAppearance";
        Width = width;
        Height = 150;
        BackColor = Art.Paper;
        int col = (width - 28) / 3;
        AddLabel("类型", 0, col);
        AddLabel("标记颜色", col + 14, col);
        AddLabel("日期格特效", 2 * (col + 14), col);
        kind = Choice("EventKind", 0, col, new[] { "待办任务", "活动", "生日", "纪念日" });
        color = Choice("EventColor", col + 14, col, new[] { "默认木色", "粉色", "蓝色", "绿色", "紫色", "橙色", "红色", "自定义色值" });
        effect = Choice("EventEffect", 2 * (col + 14), col, new[] { "无特效", "柔光边框", "像素星光", "小彩纸", "小爱心" });
        customLabel = new UnitLabel
        {
            Text = "自定义 #RRGGBB",
            Font = PixelFont.Make(18),
            ForeColor = Art.Ink,
            BackColor = Art.Paper,
            Bounds = new Rectangle(0, 89, 192, 44)
        };
        custom = new WoodText
        {
            Name = "EventColorHex",
            Bounds = new Rectangle(198, 84, Math.Max(160, width - 198), 48),
            Text = item.eventColor ?? "CE638B"
        };
        Controls.Add(customLabel);
        Controls.Add(custom);
        kind.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Kinds, item.eventKind ?? "task"));
        int ci = Array.IndexOf(EventAppearance.Colors, (item.eventColor ?? "").ToUpperInvariant());
        color.SelectedIndex = ci < 0 ? 7 : ci;
        effect.SelectedIndex = Math.Max(0, Array.IndexOf(EventAppearance.Effects, item.eventEffect ?? "none"));
        color.SelectedIndexChanged += (s, e) => UpdateCustom();
        kind.SelectedIndexChanged += (s, e) =>
        {
            if (Kind == "birthday")
            {
                if (color.SelectedIndex == 0)
                    color.SelectedIndex = 1;
                if (effect.SelectedIndex == 0)
                    effect.SelectedIndex = 3;
            }

            if (Kind == "anniversary")
            {
                if (color.SelectedIndex == 0)
                    color.SelectedIndex = 4;
                if (effect.SelectedIndex == 0)
                    effect.SelectedIndex = 4;
            }

            if (KindChanged != null)
                KindChanged(this, EventArgs.Empty);
        };
        UpdateCustom();
    }

    void UpdateCustom()
    {
        custom.Visible = color.SelectedIndex == 7;
        customLabel.Visible = color.SelectedIndex == 7;
    }

    void AddLabel(string text, int x, int width)
    {
        Controls.Add(new UnitLabel { Text = text, Bounds = new Rectangle(x, 0, width, 24), Font = PixelFont.Make(18), ForeColor = Art.Ink, BackColor = Art.Paper });
    }

    WoodChoice Choice(string name, int x, int width, string[] labels)
    {
        var c = new WoodChoice
        {
            Name = name,
            Bounds = new Rectangle(x, 28, width, 48),
            Items = labels
        };
        Controls.Add(c);
        return c;
    }
}

class ThemedConfirm : ParchmentForm
{
    public ThemedConfirm(string title, string message, string accept)
    {
        Text = "StardewUI - " + title;
        TitleText = title;
        ClientSize = new Size(600, 290);
        Controls.Add(new UnitLabel { Text = message, Bounds = new Rectangle(44, 86, 512, 115), Font = PixelFont.Make(22), ForeColor = Art.Ink, BackColor = Art.Paper, AutoEllipsis = false });
        ButtonAt(accept, 316, 224, 112, () =>
        {
            DialogResult = DialogResult.OK;
            Close();
        });
        ButtonAt("取消", 444, 224, 112, Close);
    }

    public static bool Ask(Form owner, string title, string message, string accept = "确定")
    {
        using (var dialog = new ThemedConfirm(title, message, accept))
            return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
