// StardewUI v0.3: local task timers, weather settings and compact slot menus.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

class SlotMenu : UnitForm
{
    ContextMenuStrip menu;
    bool chosen;
    public SlotMenu(int index)
    {
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.None;
        Opacity = 0;
        Size = new Size(1, 1);
        StartPosition = FormStartPosition.Manual;
        Location = Cursor.Position;
        menu = WoodStyle.Menu();
        var slot = Hotbar11.At(Store.Load(), index);
        if (slot != null)
            Add("打开", () => Store.Launch(index));
        Add(slot == null ? "添加文件 / 程序…" : "修改文件 / 程序…", () => Store.Pick(index));
        Add("选择文件夹…", () =>
        {
            using (var d = new FolderBrowserDialog
            {
                Description = "只添加入口，不移动文件"
            }

            )
                if (d.ShowDialog() == DialogResult.OK)
                    Store.Put(index, d.SelectedPath);
        });
        Add("从开始菜单添加…", () =>
        {
            using (var picker = new StartMenuPicker9(index))
                picker.ShowDialog();
        });
        if (slot != null)
        {
            menu.Items.Add(new ToolStripSeparator());
            Add("更换图标…", () =>
            {
                using (var picker = new IconPicker11(index))
                    picker.ShowDialog();
            });
            var rows = new ToolStripMenuItem("移到其他排");
            for (int r = 0; r < 3; r++)
            {
                int row = r;
                var choice = new ToolStripMenuItem("第 " + (r + 1) + " 排")
                {
                    Enabled = r != index / 12
                };
                choice.Click += (s, e) =>
                {
                    chosen = true;
                    BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            Hotbar11.MoveToRow(index, row);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ex.Message, "物品栏");
                        }
                        finally
                        {
                            Close();
                        }
                    }));
                };
                rows.DropDownItems.Add(choice);
            }

            menu.Items.Add(rows);
        }

        if (slot != null)
        {
            menu.Items.Add(new ToolStripSeparator());
            Add("尝试修复路径", () => SlotTracking9.RepairFromMenu(index));
            Add("重命名入口…", () =>
            {
                using (var d = new RenameDialog(slot.name))
                {
                    if (d.ShowDialog() == DialogResult.OK)
                        Store.Update(v =>
                        {
                            var current = Hotbar11.At(v, index);
                            if (current != null)
                                current.name = d.Value;
                        });
                }
            });
            Add("移除此入口", () => Store.Update(v => Hotbar11.Set(v, index, null)));
        }

        menu.Closed += (s, e) =>
        {
            BeginInvoke(new Action(() =>
            {
                if (!chosen)
                    Close();
            }));
        };
        Shown += (s, e) =>
        {
            menu.Show(Cursor.Position);
        };
        FormClosed += (s, e) => menu.Dispose();
    }

    void Add(string text, Action action)
    {
        var item = menu.Items.Add(text);
        item.Click += (s, e) =>
        {
            chosen = true;
            BeginInvoke(new Action(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Store.Log(ex);
                    MessageBox.Show(ex.Message, "StardewUI");
                }
                finally
                {
                    Close();
                }
            }));
        };
    }
}

class RenameDialog : ParchmentForm
{
    UnitTextBox input;
    public string Value;
    public RenameDialog(string name)
    {
        TitleText = "入口名称";
        Text = "StardewUI - 入口名称";
        ClientSize = new Size(550, 250);
        input = new UnitTextBox
        {
            Text = name,
            Bounds = new Rectangle(42, 90, 452, 36),
            Font = PixelFont.Make(24),
            MaxLength = 80
        };
        Controls.Add(input);
        ButtonAt("保存", 278, 160, 100, () =>
        {
            if (input.Text.Trim().Length == 0)
                return;
            Value = input.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        });
        ButtonAt("取消", 394, 160, 100, Close);
    }
}
