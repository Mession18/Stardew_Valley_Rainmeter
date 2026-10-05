from pathlib import Path
R=Path(__file__).resolve().parents[2]
f=R/'src/Helper/Theme/ProportionalUnits.cs';s=f.read_text(encoding='utf-8').replace('    public static bool Raw {','    public static bool LogicalPainting { get { return painting != null; } }\n    public static bool Raw {').replace('scale<.5||scale>3.5','scale<.125||scale>8');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/Art.cs';s=f.read_text(encoding='utf-8');old='''        using (var f = PixelFont.Make(size))
            TextRenderer.DrawText(g, s, f, r, color, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);''';new='''        using (var f = PixelFont.Make(size))
        {
            if (!UiUnits.LogicalPainting) { TextRenderer.DrawText(g,s,f,r,color,flags|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix); return; }
            // TextRenderer's memory HDC uses display font metrics. DrawString keeps
            // the logical canvas font metrics consistent before the whole image is scaled.
            using(var brush=new SolidBrush(color))
            using(var format=new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment=(flags&TextFormatFlags.HorizontalCenter)!=0?StringAlignment.Center:(flags&TextFormatFlags.Right)!=0?StringAlignment.Far:StringAlignment.Near;
                format.LineAlignment=(flags&TextFormatFlags.VerticalCenter)!=0?StringAlignment.Center:StringAlignment.Near;
                format.Trimming=(flags&TextFormatFlags.EndEllipsis)!=0?StringTrimming.EllipsisCharacter:StringTrimming.None;
                if((flags&TextFormatFlags.WordBreak)==0)format.FormatFlags|=StringFormatFlags.NoWrap;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(s??"",f,brush,r,format);
            }
        }''';assert old in s;s=s.replace(old,new);f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/DialogModules.cs';s=f.read_text(encoding='utf-8');s=s.replace('    public static void PlaceOnScreen(Form form)\n    {\n        var area=Screen.FromRectangle(form.Bounds).WorkingArea;', '    public static void PlaceOnScreen(Form form,Rectangle? requested=null)\n    {\n        var area=requested??Screen.FromRectangle(form.Bounds).WorkingArea;');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Theme/ParchmentForm.cs';s=f.read_text(encoding='utf-8');s=s.replace('    bool moduleReady;','    protected virtual Rectangle? ModuleWorkingArea { get { return null; } }\n    bool moduleReady;').replace('        UiUnits.Apply(this,value);','        if(value<.5||value>2.5||Double.IsNaN(value)||Double.IsInfinity(value))throw new ArgumentOutOfRangeException("value");\n        UiUnits.Apply(this,value);').replace('DialogModules.PlaceOnScreen(this)','DialogModules.PlaceOnScreen(this,ModuleWorkingArea)');f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Notifications/ReminderToast.cs';s=f.read_text(encoding='utf-8');s=s.replace('    readonly Rectangle working;','    readonly Rectangle working;\n    protected override Rectangle? ModuleWorkingArea { get { return working; } }').replace('return working.Contains(Bounds);','return working.Contains(((Control)this).Bounds);')
s=s.replace('''    protected override bool AllowTitleDrag
    {
        get
        {
            return false;
        }
    }''','''    protected override bool AllowTitleDrag { get { return true; } }''')
f.write_text(s,encoding='utf-8')
f=R/'src/Helper/Tasks/AgendaEditorHost.cs';s=f.read_text(encoding='utf-8').replace('UiUnits.Apply(editor,Math.Max(.5,Math.Min(2.5,scale)))','UiUnits.Apply(editor,Math.Max(.125,Math.Min(8,scale)))');f.write_text(s,encoding='utf-8')
f=R/'tests/source/CompactPanelsTests.cs';s=f.read_text(encoding='utf-8').replace('new[]{288,360,432}','new[]{288,360,432,864,1080}');f.write_text(s,encoding='utf-8')
print('Logical text rendering corrected; popup work area remains caller-controlled. Embedded editor supports DPI times module zoom.')
