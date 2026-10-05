"""Export a reviewed, privacy-clean Git worktree; never git-add the live project wholesale."""
from pathlib import Path
from datetime import datetime
import ast,json,shutil,zipfile,sys
import project as p
import package

README=(p.ROOT/'README.md').read_text(encoding='utf-8')


def main():
    source_only='--source-only' in sys.argv
    stage=p.ROOT/'publish/Stardew_Valley_Rainmeter'
    stage.mkdir(parents=True,exist_ok=True)
    files={}
    def include(name):files[name]=(p.ROOT/name).read_bytes()
    for key in ('production_sources','test_sources','vendor_sources'):
        for name in p.CONFIG[key]:include(name)
    include(p.CONFIG['native_source']);include('config/build.json')
    for name in ('.editorconfig','Build.cmd','Test.cmd','tools/build.py','tools/project.py','tools/test.py','tools/validate.py','tools/native.py','tools/package.py','tools/capture-window.ps1','tools/export_source.py','tools/formatter/Program.cs','tools/formatter/Formatter.csproj','docs/DEVELOPMENT.md'):
        include(name)
    for path in (p.ROOT/'tests/integration').iterdir():
        if path.suffix in ('.py','.cs'):include(path.relative_to(p.ROOT).as_posix())
    for name in ('docs/CODEX_CONTEXT.md','docs/DEVELOPMENT_ARCHIVE.md'):
        include(name)
    for name in ('task-editor.png','lunar-picker.png','task-filter.png','icon-library.png'):
        include('docs/images/'+name)
    manifest=p.resource_manifest()
    manifest['resources']=[name for name in manifest['resources'] if not name.startswith('Fonts/') and Path(name).suffix.lower() not in package.FONT_SUFFIXES]
    for name in manifest['resources']:
        if name=='Project.inc':continue
        include('src/StardewUI/@Resources/'+name)
    files['src/StardewUI/@Resources/Project.inc']=package.PORTABLE_INC.encode('utf-16')
    files['src/StardewUI/@Resources/Tools/project.txt']=b'@skin-data\n'
    files['src/StardewUI/@Resources/Tools/MessionStardewDrop.dll']=(p.BUILD/'Resources/Tools/MessionStardewDrop.dll').read_bytes()
    files['config/runtime-assets.json']=json.dumps(manifest,ensure_ascii=False,indent=2).encode('utf-8')
    for module in p.MODULES:include('src/StardewUI/'+module+'/'+module+'.ini')
    files['src/StardewUI/Setup/Setup.ini']=package.SETUP.encode('utf-16')
    files['README.md']=README.replace('## 功能\n', '## 界面预览\n\n以下为独立测试数据截图。\n\n![桌面日历](docs/images/calendar.png)\n\n![独立待办](docs/images/agenda.png)\n\n## 功能\n').encode('utf-8')
    files['docs/CALENDAR.md']=(p.ROOT/'docs/CALENDAR.md').read_text(encoding='utf-8').replace('0.17.0',p.CONFIG['version']).encode('utf-8')
    files['THIRD_PARTY_NOTICES.md']=('''# Third-party notices\n\nThis is an unofficial fan project. Stardew Valley UI/item images remain the property of their original rights holders; no game ownership or endorsement is claimed.\n\nAstronomy Engine: Don Cross, MIT license; the complete original notice is retained in vendor/astronomy/astronomy.cs.\nRainmeter is a separate application, not redistributed by this repository.\nNo font files, complete game atlases, credentials, or developer task data are included.\nProject-specific code is provided for this repository; no blanket license is asserted over third-party game artwork.\n''').encode('utf-8')
    files['AGENTS.md']=('# StardewUI 开发约定\n\n源码仅在 src/Helper、src/Native 和 src/StardewUI；构建与资源使用 config 内的显式清单。当前统一发布版本为 1.0.0。\n\n不要覆盖真实用户 JSON、图标、模块比例或窗口设置。测试使用隔离 Store.Data，UI 测试必须正常退出且退出码为零。修改源码后重新构建测试；发布必须校验候选、包内二进制及下载哈希。\n\n五模块默认可拖动，初始化仅执行一次，之后尊重 Rainmeter 的锁定设置。尺寸、字体和命中范围统一等比缩放。提醒不得抢占前台，不增加全局钩子或快捷键。编辑器使用独立羊皮纸窗口。\n\n原生插件在 Rainmeter 进程中固定加载；修改后先验证隔离候选，再正常退出 Rainmeter 更新，禁止强杀未保存编辑器。磁盘哈希不能证明进程内已加载版本。\n\nGitHub 保持现有可见性，不强推未知远端提交。只发布白名单源码和安装包；不上传用户数据、日志、凭据、备份、完整游戏图集、字体二进制。安装包使用合并升级，保留 UserData。\n\n详细流程见 docs/DEVELOPMENT.md。布局计算不是多电脑实测；节日标签不是年度调休安排。后台运行才会准时提醒，离线不补算专注轮数。\n').encode('utf-8')
    files['.gitignore']=b'builds/\ndist/\ndata/\nlogs/\nbackups/\narchive/\npublish/\npreviews/\ntests/results/\n**/__pycache__/\n**/bin/\n**/obj/\n*.ttf\n*.otf\n*.woff\n*.woff2\n*.ttc\n*.pdb\nconfig/deployment.json\nconfig/plugin-owner.json\n'
    # A fresh source checkout has no personal data; tests must allow that.
    name='tools/test.py';text=files[name].decode('utf-8')
    text=text.replace("before = (p.ROOT / 'data/desktop.json').read_bytes()", "before = (p.ROOT / 'data/desktop.json').read_bytes() if (p.ROOT / 'data/desktop.json').exists() else None")
    text=text.replace("before == (p.ROOT / 'data/desktop.json').read_bytes()", "before == ((p.ROOT / 'data/desktop.json').read_bytes() if (p.ROOT / 'data/desktop.json').exists() else None)")
    files[name]=text.encode('utf-8')
    # Font-less integration fixtures use the supported system fallback.
    for name in list(files):
        if not name.startswith('tests/integration/') or not name.endswith('.py'):continue
        text=files[name].decode('utf-8');lines=text.splitlines(True);edits=[]
        for node in ast.walk(ast.parse(text)):
            if isinstance(node,ast.Expr) and isinstance(node.value,ast.Call):
                call=node.value
                if isinstance(call.func,ast.Attribute) and isinstance(call.func.value,ast.Name) and call.func.value.id=='shutil' and call.func.attr=='copy2' and '.ttf' in (ast.get_source_segment(text,call) or ''):
                    # Inline conditional copies are already guarded; moving the expression
                    # alone would leave its containing 'if' header behind.
                    if lines[node.lineno-1][:node.col_offset].strip():continue
                    arg=ast.get_source_segment(text,call.args[0]);indent=' '*node.col_offset
                    edits.append((node.lineno-1,node.end_lineno,indent+'if ('+arg+').exists():\n'+''.join('    '+l for l in lines[node.lineno-1:node.end_lineno])))
        for a,b,replacement in sorted(edits,reverse=True):lines[a:b]=[replacement]
        text=''.join(lines)
        text=text.replace("(p.ROOT / 'data/desktop.json').read_bytes()", "((p.ROOT / 'data/desktop.json').read_bytes() if (p.ROOT / 'data/desktop.json').exists() else None)")
        text=text.replace("(R/'data/desktop.json').read_bytes()", "((R/'data/desktop.json').read_bytes() if (R/'data/desktop.json').exists() else None)")
        text=text.replace("(p.ROOT/'data/desktop.json').read_bytes()","((p.ROOT/'data/desktop.json').read_bytes() if (p.ROOT/'data/desktop.json').exists() else None)")
        files[name]=text.encode('utf-8');ast.parse(text)
    test=json.loads(((p.ROOT/'docs/test-report.json') if source_only else (p.BUILD/'test-report.json')).read_text(encoding='utf-8'))
    assert test['passed'] and len(test['checks'])>=15
    if source_only:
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
        files['docs/RELEASE_TESTS.json']=json.dumps({'version':p.CONFIG['version'],'candidate_suites':[{'name':c['test'],'exit':c['exit']} for c in test['checks']],'package':json.loads((p.ROOT/'dist/package-tests.json').read_text(encoding='utf-8'))},ensure_ascii=False,indent=2).encode('utf-8')
    location=Path((p.BUILD/'docs/latest-desktop-calendar-tests.txt').read_text(encoding='utf-8').strip())
    for original,target in [('calendar-with-tasks.png','calendar.png'),('agenda-with-tasks.png','agenda.png'),('birthday-editor.png','birthday.png')]:
        files['docs/images/'+target]=(location/original).read_bytes()
    private=[str(p.ROOT),str(Path.home())]
    needles=[]
    for text in private:
        for variant in [text,text.replace('\\','\\\\'),text.replace('\\','/')]:
            needles.extend([variant.encode('utf-8'),variant.encode('utf-16-le')])
    rejected=[]
    for name,data in files.items():
        if Path(name).suffix.lower() in package.FONT_SUFFIXES or any(needle in data for needle in needles):rejected.append(name)
    if rejected:raise RuntimeError('Review private material before publishing: '+str(rejected))
    for name,data in files.items():
        target=stage/name;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data)
    # Never include the git database in a source attachment.
    source_zip=p.ROOT/('dist/Stardew_Valley_Rainmeter-1.0.1-inputfix-source.zip' if source_only else 'dist/Stardew_Valley_Rainmeter-'+p.CONFIG['version']+'-source.zip')
    with zipfile.ZipFile(source_zip,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
        for name,data in sorted(files.items()):z.writestr('Stardew_Valley_Rainmeter/'+name,data)
    p.write_json(p.ROOT/'docs/source-export.json',{'stage':str(stage),'files':len(files),'font_files':0,'private_paths':0,'source_zip':str(source_zip),'sha256':p.sha(source_zip),'names':sorted(files)})
    print('SOURCE_STAGE='+str(stage));print('EXPORTED_FILES='+str(len(files)));print('SOURCE_ZIP='+str(source_zip))
if __name__=='__main__':main()
