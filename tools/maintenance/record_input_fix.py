"""Record verified local-only changes; official GitHub release metadata is not rewritten."""
from pathlib import Path
from datetime import datetime
import sys,json,subprocess
sys.path.insert(0,str(Path(__file__).resolve().parents[1]));import project as p
R=p.ROOT
summary=json.loads((R/'docs/local-input-fix.json').read_text(encoding='utf-8'))
installed=p.runtime_skin()/'@Resources/Tools/StardewUI.exe';native=p.SETTINGS.parent/'Plugins/MessionStardewDrop.dll'
report=json.loads((R/'docs/test-report.json').read_text(encoding='utf-8'));candidate=json.loads((p.BUILD/'test-report.json').read_text(encoding='utf-8'))
proof=Path((R/'docs/latest-input-regression.txt').read_text(encoding='utf-8').strip());actual=json.loads((proof/'PASS.json').read_text(encoding='utf-8'));buttons=json.loads((R/'docs/installed-button-check.json').read_text(encoding='utf-8'))
sha=p.sha(installed);assert sha==p.sha(p.BUILD/'Resources/Tools/StardewUI.exe')==p.sha(p.SOURCE/'@Resources/Tools/StardewUI.exe')==report['helper_sha256']==candidate['helper_sha256']==actual['helper_sha256']
assert report['passed'] and candidate['passed'] and actual['passed'] and all(v['exit']==0 for v in report['checks'])
assert p.sha(native)==p.sha(R/'builds/native/MessionStardewDrop.dll')==actual['native_sha256']
assert buttons['real_installed_add_button'] and buttons['real_installed_filter_button'] and buttons['filter_outside_close']
private_before=Path(summary['backup'])/'desktop.json';same=private_before.read_bytes()==(R/'data/desktop.json').read_bytes()
summary.update(verified_at=datetime.now().isoformat(),helper_sha256=sha,native_sha256=p.sha(native),candidate_suites=len(candidate['checks']),installed_suites=len(report['checks']),actual_input_test=str(proof),installed_buttons=buttons,task_bytes_still_preserved=same,github_changed=False,release_published=False)
summary['test_note']='一次安装版缩放草稿文本保留断言失败，未采集当时内容，原因未确认；未删改该断言，随后完整16组复测退出码均为0。原始失败日志保留。'
for mod in p.MODULES:
 assert (p.runtime_skin()/mod/(mod+'.ini')).read_bytes()==(p.SOURCE/mod/(mod+'.ini')).read_bytes()
summary['source_runtime_skins_match']=True
p.write_json(R/'docs/local-input-fix.json',summary)
p.write_json(R/'docs/local-input-work.json',{'status':'deployed-and-verified','local_revision':'1.0.1-inputfix','report':'docs/local-input-fix.json','github_update':False})
f=R/'AGENTS.md';text=f.read_text(encoding='utf-8');text=text.replace('# StardewUI · 当前开发约定（1.0.1）','# StardewUI · 当前开发约定（1.0.1 + 本机交互修复，未上传）')
text=text.replace('AgendaEditorHost是Agenda原生子窗口，不是独立任务弹窗；编辑器逻辑宽度288，按父窗口实际宽度统一缩放，包括Windows DPI。不要按宽度重新设计排列。','AgendaEditorHost使用与Agenda完全重合的owned toolwindow（没有任务栏入口），而不是layered窗口无法合成的native child。编辑器逻辑宽度288，按Agenda实际宽度等比例显示，定时跟随位置/可见性。需要实际屏幕截图验证，不能只检查IsWindowVisible。')
text=text.replace('任务面板内有编辑器时缩放必须提示先保存/返回，不能刷新并丢失草稿。隐藏/显示仍保留草稿。嵌入标题拖动遵守Rainmeter Agenda的Draggable。','任务面板的编辑器支持实时等比缩放，保留原HWND和草稿，不刷新皮肤。隐藏/显示仍保留草稿。标题拖动遵守Rainmeter Agenda的Draggable。')
text+='''
## 本机交互修复（详细证据 docs/local-input-fix.json）
五模块八边角由原生ExecuteBang启动鼠标捕获，ModuleLayout.lua更新全部动态坐标，无刷新保存比例；独立窗口ParchmentResize使用同一比例。
已有道具格必须在WM_NCHITTEST返回HTCLIENT，空格交给Rainmeter的移动/锁定，避免OS真实鼠标走非客户区而绕过换格代码。
QuestHit严格44×56，位于212,240，不能把下方提醒图和空白也做成开关区域。任务面板标题是日期/全部范围开关。
筛选为真实ToolStripDropDown，无零透明中间窗；PopupOutsideDismiss仅弹层可见时观察外部点击并关闭，不安装全局钩子，不改变前台窗口。
本轮新增测试是--selftest-input-repair及input_regression.py；后者验证实际WindowFromPoint/鼠标路由和屏幕可见图像，取代旧child-only断言。
官方docs/release-status.json仍描述GitHub v1.0.1；此次不提交Git、不更新Release，dist旧包不是当前本机修复版。
'''
f.write_text(text,encoding='utf-8')
f=R/'docs/TESTS.md';f.write_text(f.read_text(encoding='utf-8')+'\n## 1.0.1 本机输入修复\n候选及最终安装版16组核心回归通过；原生真实鼠标路由见docs/local-input-fix.json中的actual_input_test。实际用户桌面的添加/返回/筛选/点外收起通过，未保存测试任务。一次缩放文本断言失败未复现，原日志保留，最终复跑未改变断言。GitHub未更新。\n',encoding='utf-8')
print(json.dumps({k:summary[k] for k in ['local_revision','deployed','helper_sha256','native_sha256','candidate_suites','installed_suites','task_bytes_still_preserved','source_runtime_skins_match','github_changed']},indent=2))
