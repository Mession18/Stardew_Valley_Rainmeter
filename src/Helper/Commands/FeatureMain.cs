using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;

static class FeatureMain
{
    public static string StopName
    {
        get
        {
            return "Local\\StardewUI-stop-" + Store.Hash(Store.Root);
        }
    }

    public static bool Run(string[] args)
    {
        if (DesktopCalendarCommands.Run(args))
            return true;
        switch (args[0])
        {
            case "--service":
                using (var mutex = new Mutex(false, "Local\\StardewUI-service-" + Store.Hash(Store.Root)))
                {
                    bool own;
                    try
                    {
                        own = mutex.WaitOne(0);
                    }
                    catch (AbandonedMutexException)
                    {
                        own = true;
                    }

                    if (own)
                    {
                        try
                        {
                            Application.Run(new DesktopService());
                        }
                        finally
                        {
                            mutex.ReleaseMutex();
                        }
                    }
                }

                return true;
            case "--stop-service":
                try
                {
                    using (var e = EventWaitHandle.OpenExisting(StopName))
                        e.Set();
                }
                catch (WaitHandleCannotBeOpenedException)
                {
                }

                return true;
            case "--hotbar-step":
                int delta;
                if (args.Length != 2 || !Int32.TryParse(args[1], out delta))
                    throw new ArgumentException("无效滚轮步数。");
                Hotbar11.Step(delta);
                return true;
            case "--calendar":
                DesktopPanels.Show("Calendar");
                return true;
            case "--weather":
                Application.Run(new WeatherDialog());
                return true;
            case "--ack-alerts":
                AlertState.Acknowledge();
                return true;
            case "--context":
                int i;
                if (args.Length != 2 || !Int32.TryParse(args[1], out i) || i < 1 || i > 12)
                    throw new ArgumentException("无效格子。");
                Application.Run(new SlotMenu(Hotbar11.VisibleIndex(Store.Load(), i - 1)));
                return true;
            case "--swap":
                int from, to;
                if (args.Length != 3 || !Int32.TryParse(args[1], out from) || !Int32.TryParse(args[2], out to) || from < 1 || from > 12 || to < 1 || to > 12)
                    throw new ArgumentException("无效格子。");
                if (from != to)
                    Store.Update(v =>
                    {
                        Hotbar11.Swap(v, Hotbar11.VisibleIndex(v, from - 1), Hotbar11.VisibleIndex(v, to - 1));
                    });
                return true;
            default:
                return false;
        }
    }
}
