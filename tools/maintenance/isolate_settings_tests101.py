from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'tests/source/TestCommands.cs';s=f.read_text(encoding='utf-8');old='''        TestMessageLoop15.Run(check);
        return true;''';new='''        // UI windows now persist their own preferences. Even formerly read-only
        // screenshot suites must not read or write a real user's window settings.
        string original=Store.Data;
        string fixture=System.IO.Path.Combine(Store.Root,"tests","results","command-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        System.IO.Directory.CreateDirectory(fixture);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(fixture,"icons"));
        Store.Data=fixture;
        try { TestMessageLoop15.Run(check); }
        finally { Store.Data=original; }
        return true;''';assert old in s;s=s.replace(old,new);f.write_text(s,encoding='utf-8')
f=R/'tests/source/ModuleScalingTests.cs';s=f.read_text(encoding='utf-8');needle='            Find<WoodChoice>(editor,"RepeatFrequency").SelectedIndex=2;';extra='''            var date=Find<WoodDate>(editor,"PlannedDate");date.OpenCalendar();Application.DoEvents();
            var popup=date.CalendarPopup;var child=((ToolStripControlHost)popup.Items[0]).Control;
            Check(popup.Visible&&UiUnits.Factor(child)==1.5&&popup.Width==child.Width,"date dropdown follows owner scale and remains modeless");
            popup.Close();Application.DoEvents();
''';assert needle in s;s=s.replace(needle,extra+needle);f.write_text(s,encoding='utf-8')
print('All selftests now isolate window/module preferences as well as tasks; scaled date popup test added.')
