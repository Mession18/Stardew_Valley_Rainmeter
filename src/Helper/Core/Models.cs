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

public class TaskItem
{
    public string id, text, created;
    public string plannedDate, icon, seriesId, occurrenceDate;
    public string eventKind = "task", eventColor = "", eventEffect = "none";
    public RepeatRule15 repeat;
    public bool autoComplete = true, recurrenceException;
    public double completedUtc;
    public bool done, running, notified, expired, alertPending;
    public string mode = "none", stage = "focus";
    public int minutes = 25, breakMinutes = 5, sessions;
    public double remaining, endUtc;
    public int targetRounds = 0, longBreakMinutes = 20, longBreakEvery = 4;
    public bool autoSwitch, planEnded, focusTimeIncomplete;
    public double focusSeconds;
}

public class SlotItem
{
    public string path;
    public string name;
    public string entryId;
    public FileIdentity9 identity;
    public string customIcon;
}

public class DesktopState
{
    public int version = 6;
    public List<TaskSeries15> series = new List<TaskSeries15>();
    public PomodoroRhythm pomodoro;
    public List<TaskItem> tasks = new List<TaskItem>();
    public SlotItem[] slots = new SlotItem[12];
    public SlotItem[] extraSlots = new SlotItem[24];
    public int hotbarPage;
}
