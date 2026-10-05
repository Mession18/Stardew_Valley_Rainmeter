using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

class WeatherDialog : ParchmentForm
{
    WoodText query;
    ListBox choices;
    WoodChoice hemisphere;
    UnitLabel status;
    Place selected;
    PixelButton search;
    public WeatherDialog()
    {
        TitleText = "天气与季节";
        Text = "StardewUI - 天气设置";
        ClientSize = new Size(940, 660);
        var settings = Weather.Settings();
        selected = settings.place;
        Controls.Add(new UnitLabel { Text = "搜索地点（结果会同时显示所属省、市）", Bounds = new Rectangle(46, 76, 848, 28), Font = PixelFont.Make(18), ForeColor = Art.Ink, BackColor = Art.Paper });
        query = new WoodText
        {
            Bounds = new Rectangle(46, 112, 696, 52),
            Text = selected == null ? "" : selected.name
        };
        Controls.Add(query);
        search = ButtonAt("搜索", 766, 116, 128, Search);
        var frame = new WoodListFrame
        {
            Bounds = new Rectangle(46, 188, 848, 244)
        };
        Controls.Add(frame);
        choices = new ListBox
        {
            Bounds = new Rectangle(12, 12, 824, 220),
            BorderStyle = BorderStyle.None,
            Font = PixelFont.Make(24),
            BackColor = WoodStyle.Fill,
            ForeColor = Art.Ink,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 44,
            HorizontalScrollbar = false
        };
        frame.Controls.Add(choices);
        choices.DrawItem += (s, e) =>
        {
            if (e.Index < 0)
                return;
            using (var b = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Color.FromArgb(240, 180, 89) : WoodStyle.Fill))
                e.Graphics.FillRectangle(b, e.Bounds);
            Art.Text(e.Graphics, choices.Items[e.Index].ToString(), new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, e.Bounds.Width - 16, e.Bounds.Height - 8), 24, Art.Ink);
        };
        if (selected != null)
        {
            choices.Items.Add(selected);
            choices.SelectedIndex = 0;
        }

        choices.SelectedIndexChanged += (s, e) =>
        {
            selected = choices.SelectedItem as Place;
            ShowSelection();
        };
        Controls.Add(new UnitLabel { Text = "季节划分", Bounds = new Rectangle(46, 452, 240, 36), Font = PixelFont.Make(24), BackColor = Art.Paper, ForeColor = Art.Ink });
        hemisphere = new WoodChoice
        {
            Bounds = new Rectangle(302, 446, 592, 52),
            Items = new[]
            {
                "按地点所在半球",
                "固定北半球",
                "固定南半球"
            }
        };
        Controls.Add(hemisphere);
        hemisphere.SelectedIndex = settings.hemisphere == "north" ? 1 : settings.hemisphere == "south" ? 2 : 0;
        status = new UnitLabel
        {
            Text = "选择完整地点后保存；不会默认选中搜索结果第一项。",
            Bounds = new Rectangle(46, 518, 848, 62),
            Font = PixelFont.Make(18),
            BackColor = Art.Paper,
            ForeColor = Art.Ink
        };
        Controls.Add(status);
        ButtonAt("保存", 658, 596, 108, () =>
        {
            if (selected == null)
            {
                status.Text = "请先点击一个搜索结果，核对所属地区。";
                return;
            }

            Weather.Save(new WeatherSettings { place = selected, hemisphere = new[] { "auto", "north", "south" }[hemisphere.SelectedIndex] });
            DialogResult = DialogResult.OK;
            Close();
        });
        ButtonAt("取消", 786, 596, 108, Close);
        ShowSelection();
    }

    void ShowSelection()
    {
        if (status == null)
            return;
        status.Text = selected == null ? "请点击一个地点，核对省、市；同名地点不等于同一个城市。" : selected.ToString() + "\n坐标 " + selected.latitude.ToString("0.00000") + ", " + selected.longitude.ToString("0.00000") + "；来源 GeoNames / Open-Meteo。";
    }

    async void Search()
    {
        string text = query.Text.Trim();
        if (text.Length < 2)
        {
            status.Text = "请至少输入两个字符，可输入 烟台、烟台市 或 Yantai。";
            return;
        }

        search.Enabled = false;
        selected = null;
        choices.Items.Clear();
        status.Text = "正在搜索并补查城市全称…";
        try
        {
            var places = await Task.Run(() => Weather.Search(text));
            if (IsDisposed)
                return;
            choices.Items.AddRange(places);
            choices.SelectedIndex = -1;
            status.Text = places.Length == 0 ? "未找到；可尝试 城市名, 省份 或拼音。" : "请点击正确的地点；不会把同名聚落自动当成城市。";
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                status.Text = "搜索失败：" + ex.Message;
        }
        finally
        {
            if (!IsDisposed)
                search.Enabled = true;
        }
    }
}

class WoodListFrame : UnitPanel
{
    public WoodListFrame()
    {
        DoubleBuffered = true;
        BackColor = Art.Paper;
    }

    protected override void OnUnitPaint(PaintEventArgs e)
    {
        WoodStyle.Frame(e.Graphics, ClientRectangle, true);
    }
}
