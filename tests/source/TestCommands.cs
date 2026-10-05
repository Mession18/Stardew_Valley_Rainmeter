using System;

static class TestCommands
{
    public static bool Run(string[] args)
    {
        Action check;
        switch (args[0])
        {
            case "--selftest-input-repair":
                check = InputRepairTests.Run;
                break;
            case "--selftest-module-scaling":
                check = ModuleScalingTests.Run;
                break;
            case "--selftest-compact-panels":
                check = CompactPanelsTests.Run;
                break;
            case "--selftest-desktop-calendar":
                check = DesktopCalendarTests.Run;
                break;
            case "--selftest-unified-date":
                check = UnifiedDateTests.Run;
                break;
            case "--selftest":
                check = StoreSmokeTests.Run;
                break;
            case "--selftest-tracking":
                check = TestsTracking9.Run;
                break;
            case "--selftest-hotbar":
                check = TestsHotbar11.Run;
                break;
            case "--selftest-tasks15":
                check = TestsTasks15.Run;
                break;
            case "--selftest-tasks15-extra":
                check = TestsTasks15Extra.Run;
                break;
            case "--selftest-calendar14":
                check = TestsCalendar14.Run;
                break;
            case "--selftest-pomodoro":
                check = TestsPomodoroV10.Run;
                break;
            case "--selftest-v4":
                check = TestsV4.Run;
                break;
            case "--selftest-v7":
                check = TestsV7.Run;
                break;
            case "--selftest-catalog12":
                check = TestsCatalog12.Run;
                break;
            case "--selftest-city":
                check = TestsV4.Network;
                break;
            case "--selftest-weather":
                check = TestsV3.Network;
                break;
            default:
                return false;
        }

        // UI windows now persist their own preferences. Even formerly read-only
        // screenshot suites must not read or write a real user's window settings.
        string original = Store.Data;
        string fixture = System.IO.Path.Combine(Store.Root, "tests", "results", "command-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        System.IO.Directory.CreateDirectory(fixture);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(fixture, "icons"));
        Store.Data = fixture;
        try
        {
            TestMessageLoop15.Run(check);
        }
        finally
        {
            Store.Data = original;
        }

        return true;
    }
}
