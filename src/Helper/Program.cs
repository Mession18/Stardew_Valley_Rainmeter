// Local desktop helper for StardewUI. Built on this PC; no network or global keys.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Native.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            string config = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "project.txt");
            string root = RuntimeBootstrap.ResolveRoot(config);
            Store.Init(root);
            PixelFont.Load();
            if (args.Length == 0)
                args = new[]
                {
                    "--todo"
                };
            if (args[0] == "--package-init")
            {
                if (args.Length != 2)
                    throw new ArgumentException("缺少Rainmeter路径。");
                RuntimeBootstrap.InitializePackage(args[1]);
                return 0;
            }

            if (TestCommands.Run(args))
                return 0;
            if (args[0] == "--selftest-resolve")
            {
                int ix;
                if (args.Length != 2 || !Int32.TryParse(args[1], out ix) || ix < 1 || ix > 12)
                    throw new ArgumentException("slot");
                File.WriteAllText(Path.Combine(Store.Data, "resolve-result.txt"), SlotTracking9.Resolve(ix - 1) ?? "", Encoding.UTF8);
                return 0;
            }

            if (args[0] == "--start-menu")
            {
                int ix;
                if (args.Length != 2 || !Int32.TryParse(args[1], out ix) || ix < 1 || ix > 12)
                    throw new ArgumentException("slot");
                Application.Run(new StartMenuPicker9(Hotbar11.VisibleIndex(Store.Load(), ix - 1)));
                return 0;
            }

            if (args[0] == "--hotbar-page")
            {
                int page;
                if (args.Length != 2 || !Int32.TryParse(args[1], out page))
                    throw new ArgumentException("page");
                Hotbar11.Page(page);
                return 0;
            }

            if (ModuleSettings.Run(args))
                return 0;
            if (FeatureMain.Run(args))
                return 0;
            if (args[0] == "--sync")
            {
                SlotTracking9.EnrollExisting();
                Store.Update(v =>
                {
                });
                return 0;
            }

            if (args[0] == "--todo")
            {
                AlertState.Acknowledge();
                DesktopPanels.Show("Agenda");
                return 0;
            }

            int i;
            if (args.Length < 2 || !Int32.TryParse(args[1], out i) || i < 1 || i > 12)
                throw new ArgumentException("物品栏编号应为 1～12。");
            i = Hotbar11.VisibleIndex(Store.Load(), i - 1);
            if (args[0] == "--slot-click")
            {
                Store.Launch(i);
                return 0;
            }

            if (args[0] == "--slot")
            {
                Application.Run(new SlotMenu(i));
                return 0;
            }

            if (args[0] == "--drop")
            {
                if (args.Length != 3)
                    throw new ArgumentException("缺少拖放数据。");
                string p = Path.GetFullPath(args[2]);
                if (!p.StartsWith(Path.GetFullPath(Path.Combine(Store.Data, "inbox")) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("无效拖放路径。");
                try
                {
                    Store.Drop(i, File.ReadAllText(p, Encoding.Unicode).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries));
                }
                finally
                {
                    File.Delete(p);
                }

                return 0;
            }

            throw new ArgumentException("未知操作。");
        }
        catch (Exception ex)
        {
            try
            {
                Store.Log(ex);
            }
            catch
            {
            }

            if (args.Length == 0 || !args[0].StartsWith("--selftest"))
                MessageBox.Show(ex.Message, "StardewUI", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
