from pathlib import Path
p=Path(r"C:\Users\Mession\Desktop\Rainmeter\StardewUI\tests\integration\input_regression.py")
s=p.read_text(encoding="utf-8")
old="actual_click(menu,mw/2,min(hm:=mh-10,100));time.sleep(.35)\n assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope menu did not switch to all tasks'"
new="actual_click(menu,mw/2,min(hm:=mh-10,100))\n end=time.monotonic()+3\n while time.monotonic()<end and not json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks']:time.sleep(.08)\n assert json.loads((T/'data/desktop-calendar.json').read_text(encoding='utf-8'))['allTasks'],'scope menu did not switch to all tasks'"
assert old in s
p.write_text(s.replace(old,new),encoding="utf-8")
print("Added wait for asynchronous scope-menu action.")
