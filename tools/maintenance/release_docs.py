"""Reconcile the local documentation with the tested 1.0.0 release; no task writes."""
from pathlib import Path
from datetime import datetime
import shutil, sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import project as p
import export_source

backup = p.ROOT / 'backups' / ('release-docs-' + datetime.now().strftime('%Y%m%d-%H%M%S'))
backup.mkdir(parents=True)
for name in ('README.md', 'AGENTS.md', 'docs/CALENDAR.md', 'docs/TESTS.md'):
    source = p.ROOT / name
    target = backup / name
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(source, target)

readme = export_source.README.replace('## 功能\n', '## 界面预览\n\n以下为独立测试数据的截图，不包含个人任务。\n\n![桌面日历](docs/images/calendar.png)\n\n![独立待办模块](docs/images/agenda.png)\n\n## 功能\n')
local = '\n## 本机开发目录\n\n当前维护源码在本项目的 `src/Helper`、`src/Native`、`src/StardewUI`。`data` 是真实数据，不能提交到GitHub。\nGit工作副本位于 `publish/Stardew_Valley_Rainmeter`，由 `tools/export_source.py` 按白名单生成；不要直接把整个本机项目加入Git。\n`Build.cmd` 编译候选，`Test.cmd` 测试，`Deploy.cmd` 更新本机，`Restore.cmd` 恢复皮肤显示。\n发行文件在 `dist`；源码、安装包和Release状态以 `docs/release-status.json` 为准。\n'
(p.ROOT / 'README.md').write_text(readme + local, encoding='utf-8')
calendar = p.ROOT / 'docs/CALENDAR.md'
calendar.write_text(calendar.read_text(encoding='utf-8').replace('0.17.0', '1.0.0'), encoding='utf-8')
agents = (p.ROOT / 'AGENTS.md').read_text(encoding='utf-8').replace('（0.16.0）', '（1.0.0）').replace('发布版本0.16.0', '发布版本1.0.0')
agents += '''\n## 1.0.0 发布和桌面日历\n五个运行模块为Clock、Hotbar、Vitals、Calendar、Agenda；日历与列表分开，位置独立保存。\n日期选择器内切换阳历/阴历；重复编辑器跟随已选历法，不能恢复第二套独立农历输入。\n节气按UTC+8日期计算；节日标签不是年度调休表。活动颜色/特效/生日和自定义图标已接入。\n删除普通任务及循环范围使用羊皮纸窗口；保留已修复的菜单复用、关闭防穿透和不抢焦点提醒。\npackage.py生成不含字体、私人路径、任务数据的.rmskin；首次Setup初始化包内UserData并加载五个模块。\n仓库Mession18/Stardew_Valley_Rainmeter保持既有可见性；发布只使用export_source.py的白名单目录。\n禁止上传data、archive、backups、日志、账户凭据、完整游戏原图或字体文件。不要强推覆盖远程未知提交。\n源码、运行EXE、安装包、对应测试必须核对哈希后发布，记录到docs/release-status.json。\n'''
(p.ROOT / 'AGENTS.md').write_text(agents, encoding='utf-8')
(p.ROOT / 'docs/TESTS.md').write_text('''# 1.0.0 发布验证\n\n候选版 `builds/current/test-report.json` 和安装版 `docs/test-report.json` 各包含15组检查，所有进程必须退出码0。\n\n## 覆盖\n统一阴阳历日期选择与取消、生日/活动外观、农历节日与全年24节气对照、独立桌面月历及待办列表。\n原有任务/循环/系列例外、自动完成/多选筛选、番茄计划、提醒布局与焦点、文件身份追踪、1124图标库及三排道具栏。\n菜单生命周期、实际后台服务，以及隔离Rainmeter窗口中的道具栏和桌面月历/列表操作。\n\n## 安装包\n`tests/integration/package_install.py` 检查最终.rmskin的包尾、校验和、无字体和无私人数据，使用独立中文/空格路径测试首次启动及覆盖升级保留记录。\n首次初始化对Rainmeter的命令使用隔离记录程序验证；真实Rainmeter交互由桌面集成测试覆盖。没有把模拟初始化称为在新电脑上真实安装。\n无随包字体的11组界面/数据回归检查必须正常退出。此结果不代表所有Windows版本、分辨率或第三方软件均已实测。\n\n## 记录\n`docs/package-install-test.json`：安装包隔离测试。\n`docs/release-status.json`：此次复查及GitHub提交、标签和Release。\n`dist/package-audit.json`：安装包清单、哈希和隐私排除。\n`docs/source-export.json`：可发布源码白名单，不上传本机审计文件本身。\n\n历史0.16清理核对仍可在 `docs/post-cleanup-check.json` 查看；它不能替代1.0.0发布测试。\n''', encoding='utf-8')
(p.ROOT / 'dist/RELEASE_NOTES.md').write_text('''# Stardew Valley Rainmeter 1.0.0\n\n## 安装\n下载 **Stardew_Valley_Rainmeter-1.0.0.rmskin**，双击，在Rainmeter Skin Installer中点击 **Install**，保留 **Load included skins**。\n需要Windows 10/11 64位与Rainmeter 4.5+ 64位；运行不需要Python、编译器或游戏安装。\n首次加载Setup会初始化本机数据并开启Clock、Hotbar、Vitals、Calendar、Agenda五个独立模块。\n\n## 本版功能\n- 常驻桌面月历和独立待办列表，可分别拖动；日期格标记待办与完成数量。\n- 日期选择器直接切换阳历/阴历，循环支持日/周/月/年、自定义间隔及多星期。\n- 传统节日、公历节日和24节气；生日/活动/纪念日、颜色和简单日期格特效。\n- 单次或整系列编辑/删除，多选筛选，计时自动完成与已完成隐藏。\n- 任务与三排道具栏共用1124项图标库，提供可复用的自定义图标分类。\n- 星露谷式钟表、金币数字会话计时、天气、月相，以及CPU/内存状态条。\n\n## 升级与数据\n先保存并关闭编辑窗口、退出Rainmeter、等待5秒，再安装。使用合并安装，不携带或覆盖个人任务。\n普通安装数据位于Skins/StardewUI/@Resources/UserData，升级前建议自行备份。\n开发安装可保持原项目数据目录。不会同步或上传任务到Google Calendar或GitHub。\n\n## 验证和边界\n本机候选和安装版各通过15组回归，最终无字体安装包通过11组独立界面/数据测试，以及中文路径、首次初始化、合并升级检查。\n节日不等于年度放假调休安排；需要程序运行才能按时提醒，离线不补算番茄轮数。\n字体文件不随包提供，使用已安装字体或Windows中文字体；钟表日期/时间字图保留。\n非官方爱好者项目；游戏图像归原权利人，未声明拥有其版权。\n''', encoding='utf-8')
# Keep the export README and local README in agreement without changing production code.
path = p.ROOT / 'tools/export_source.py'
text = path.read_text(encoding='utf-8')
needle = "files['README.md']=README.encode('utf-8')"
assert text.count(needle) == 1
text = text.replace(needle, "files['README.md']=README.replace('## 功能\\n', '## 界面预览\\n\\n以下为独立测试数据截图。\\n\\n![桌面日历](docs/images/calendar.png)\\n\\n![独立待办](docs/images/agenda.png)\\n\\n## 功能\\n').encode('utf-8')")
path.write_text(text, encoding='utf-8')
print('Updated 1.0.0 documentation and release notes. Production code and real data unchanged.')
print('BACKUP=' + str(backup))
