// Persist unread task reminders independently from task completion.
using System.IO;
using System.Linq;

static class AlertState
{
    public static int Count(DesktopState state)
    {
        return state.tasks.Count(task => task.alertPending);
    }

    public static void Publish(DesktopState state)
    {
        string path = Path.Combine(Store.Data, "alerts-count.txt");
        string value = Count(state).ToString();
        if (!File.Exists(path) || File.ReadAllText(path) != value)
            Store.Atomic(path, value);
    }

    public static void Acknowledge()
    {
        if (!Store.Load().tasks.Any(task => task.alertPending))
            return;
        Store.Update(state =>
        {
            foreach (var task in state.tasks)
                task.alertPending = false;
        });
    }
}
