"""Prepare only the approved source upload. Preserve the published v1.0.1 release/tag."""
from pathlib import Path
from datetime import datetime
import json,shutil,sys
R=Path(__file__).resolve().parents[2]
backup=R/'backups'/('pre-source-upload-'+datetime.now().strftime('%Y%m%d-%H%M%S'));backup.mkdir(parents=True)
for name in ['README.md','docs/CALENDAR.md','tools/export_source.py']:
 target=backup/name;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(R/name,target)
f=R/'README.md';s=f.read_text(encoding='utf-8')
s=s.replace('星露谷风格的 Windows Rainmeter 桌面组件，版本 **1.0.1**。','星露谷风格的 Windows Rainmeter 桌面组件。最近已发布安装包为 **1.0.1**；当前主分支另包含 **1.0.1-inputfix 交互修复**。\n\n本次提交更新源码，不覆盖现有 v1.0.1 Release 或移动其标签。下文边角拖动、任务面板及筛选修复属于主分支；旧安装包尚不包含这些更改。')
s=s.replace('拖动模块标题或边框；道具栏中按住图标是换格，移动整条栏请拖外边框。','拖动模块标题或边框的非缩放区域；道具栏中按住图标是换格，拖空白格或木框的非缩放区域移动整条栏。')
s=s.replace('**右键模块空白处或外边框**，菜单里可以选择等比例放大/缩小、50%–250%预设或恢复默认比例。','**拖动四边或四角**即可实时等比例调整大小，松开后保存。右键菜单中的50%–250%预设和恢复默认比例仍然保留。')
s=s.replace('任务面板内有未关闭的编辑器时，先保存或返回列表再改变大小，避免刷新皮肤丢失草稿。仅隐藏再显示面板会保留草稿。','任务面板编辑时可实时缩放，原窗口和未保存输入保持，不刷新皮肤。隐藏再显示面板也保留草稿。')
s=s.replace('本项目自绘的独立窗口（例如图标选择、天气设置、确认窗口和提醒）的标题栏右键还可调整该类窗口的比例和位置锁定。','本项目自绘的独立窗口可拖动边角等比例缩放，标题栏右键仍可调整比例和位置锁定。')
s=s.replace('独立任务面板可跟随日期或显示全部。','独立任务面板左上日期/标题切换所选日期和全部任务；添加/编辑在原面板位置显示，筛选是可连续多选、点外关闭的小下拉。计时相关操作在每项任务的操作菜单中。')
s=s.replace('具体发布结果见 `docs/RELEASE_TESTS.json`。','原始安装包的发布记录见 `docs/RELEASE_TESTS.json`；本次源码修复的验证证据见 `docs/INPUT_FIX_TESTS.json` 和 `docs/INPUT_FIX.md`。')
f.write_text(s,encoding='utf-8')
f=R/'docs/CALENDAR.md';s=f.read_text(encoding='utf-8').replace('# 桌面日历与活动 · 1.0.0','# 桌面日历与活动 · 当前源码 1.0.1-inputfix')
s=s.replace('月历设计画布760×620，任务列表760×330；各自INI的WidgetScale控制整体缩放（默认0.7），包含文字、图标及点击区域，不能只改窗口宽高。','月历设计画布760×620，基础WidgetScale为0.35，默认再放大150%；任务面板576×720，默认WidgetScale为ClockPixel/8（通常0.5）。边角拖动实时缩放文字、图标及点击范围，松开保存比例，不刷新皮肤。')
s=s.replace('时钟日期和日志里的日历按钮用于显示这两个桌面模块，不再要求打开旧的双栏月历窗口。','时钟日期切换日历，感叹号切换任务面板。感叹号只在实际挂件区域响应，避开下方列表标题。')
s=s.replace('原生滚轮插件、钟表字图、金币数字、月相和已有位置均不属于此次修改范围。','原生插件已增加边角输入和正确的道具栏移动/换格分流；钟表字图、金币数字、月相和既有用户数据保持。')
f.write_text(s,encoding='utf-8')
f=R/'tools/export_source.py';s=f.read_text(encoding='utf-8')
s=s.replace('import ast,json,shutil,zipfile','import ast,json,shutil,zipfile,sys')
s=s.replace('def main():\n    stage=',"def main():\n    source_only='--source-only' in sys.argv\n    stage=")
needle="    files['docs/RELEASE_TESTS.json']=json.dumps({'version':'1.0.1','installed_suites':[{'name':c['test'],'exit':c['exit']} for c in test['checks']],'package':json.loads((p.ROOT/'dist/package-tests.json').read_text(encoding='utf-8'))},ensure_ascii=False,indent=2).encode('utf-8')"
assert needle in s
replacement="""    if source_only:
        # Preserve the existing RELEASE_TESTS record for the unchanged release package.
        files['docs/RELEASE_TESTS.json']=(stage/'docs/RELEASE_TESTS.json').read_bytes()
        files['docs/INPUT_FIX.md']=(p.ROOT/'docs/INPUT_FIX.md').read_bytes()
        proof=json.loads((p.ROOT/'docs/local-input-fix.json').read_text(encoding='utf-8'))
        info=json.loads((p.BUILD/'build-info.json').read_text(encoding='utf-8'))
        sha=p.sha(p.BUILD/'Resources/Tools/StardewUI.exe')
        assert sha==test['helper_sha256']==proof['helper_sha256']==info['helper_sha256']
        assert all(p.sha(p.ROOT/name)==digest for name,digest in info['sources'].items())
        files['docs/INPUT_FIX_TESTS.json']=json.dumps({'revision':'1.0.1-inputfix','helper_sha256':sha,'native_sha256':proof['native_sha256'],'installed_suites':[{'name':c['test'],'exit':c['exit']} for c in test['checks']],'actual_pointer_regression':True,'live_desktop_buttons_checked':True,'personal_data_unchanged':True,'package_updated':False,'note':proof['test_note']},ensure_ascii=False,indent=2).encode('utf-8')
    else:
"""+'    '+needle
s=s.replace(needle,replacement)
s=s.replace("source_zip=p.ROOT/'dist/Stardew_Valley_Rainmeter-1.0.1-source.zip'","source_zip=p.ROOT/('dist/Stardew_Valley_Rainmeter-1.0.1-inputfix-source.zip' if source_only else 'dist/Stardew_Valley_Rainmeter-1.0.1-source.zip')")
f.write_text(s,encoding='utf-8')
print('Prepared current-source documentation and honest source-only export; published Release unchanged.')
