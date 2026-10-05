// UI regression entry uses a real message loop, including orderly popup teardown.
using System;
using System.Windows.Forms;

static class TestMessageLoop15
{
    public static void Run(Action test)
    {
        Exception failure = null;
        using (var context = new ApplicationContext())
        using (var start = new Timer
        {
            Interval = 1
        }

        )
        using (var settle = new Timer
        {
            Interval = 200
        }

        )
        {
            System.Threading.ThreadExceptionEventHandler onError = (s, e) =>
            {
                failure = e.Exception;
                context.ExitThread();
            };
            Application.ThreadException += onError;
            start.Tick += (s, e) =>
            {
                start.Stop();
                try
                {
                    test();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                finally
                {
                    settle.Start();
                }
            };
            settle.Tick += (s, e) =>
            {
                settle.Stop();
                context.ExitThread();
            };
            try
            {
                start.Start();
                Application.Run(context);
            }
            finally
            {
                start.Stop();
                settle.Stop();
                Application.ThreadException -= onError;
            }
        }

        if (failure != null)
            throw new InvalidOperationException("UI regression failed.", failure);
    }
}
