# StardewUI · 当前开发约定（1.0.1 + 交互修复源码已上传）

## 范围和数据
项目位于 C:\Users\Mession\Desktop\Rainmeter\StardewUI。不要修改同级项目、游戏安装文件、Windows壁纸/任务栏/系统字体/自启动。
真实任务、循环、计时进度及36格入口在data/desktop.json，格式版本6；用户图标在data/custom-icons。禁止用测试夹具、旧备份覆盖真实数据或并发修改。
模块比例在data/module-scales.inc，独立窗口比例/锁定在data/dialog-modules.json；这些文件也不是测试数据，不发布到GitHub。
保留稳定JSON字段、图标ID、entryId和文件身份。字体文件只在本机项目使用，不提供任何字体二进制附件。

## 唯一当前源码与发布
现行源码在src/Helper、src/Native、src/StardewUI；编译清单config/build.json，资源清单config/runtime-assets.json。不通配编译archive和旧草稿。
Build.cmd只生成builds/current候选；Test.cmd检查退出码；Deploy.cmd通过测试后部署。恢复皮肤显示不恢复旧JSON。
测试代码在tests/source和tests/integration；TestCommands对所有测试入口再包一层独立Store.Data，避免截图窗口保存偏好时触碰实际用户设置。
UI测试使用真实消息循环正常退出，不能只看PASS.json忽略退出码。模块缩放入口--selftest-module-scaling；真实Rainmeter测试module_scaling.py。
有未保存编辑窗口时停止部署，不强杀。辅助服务正常停止；PIN原生DLL未修改则不得重编译或无故重启Rainmeter。
package.py生成合并安装的1.0.1 .rmskin；首次Setup初始化本机数据和模块设置。export_source.py只导出白名单到publish/Stardew_Valley_Rainmeter。
仓库Mession18/Stardew_Valley_Rainmeter保持原有可见性；不强推远端未知提交。不上传data、日志、账户凭据、archive、backups、完整游戏原图或字体文件。
发布前核对候选、安装版、包内EXE和测试哈希；最终记录docs/release-status.json。修改源代码后必须重新构建测试，不能沿用旧报告。

## 五个桌面模块与等比例缩放
Clock包含右上钟表、登录会话计时和任务感叹号，整组不可拆散；Hotbar、Vitals、Calendar、Agenda为另四个独立Rainmeter皮肤。
用户本轮明确要求全部默认可拖动，覆盖旧“整条道具栏默认锁定”。ModuleSettings.EnableInitialMovement只执行一次；之后尊重Rainmeter原生Draggable设置，刷新、缩放和升级不反复解锁。
Calendar设计760x620，WidgetScale=0.35*CalendarScale，CalendarScale默认1.5；Agenda设计576x720，WidgetScale=ClockPixel/8*AgendaScale，默认和Clock同宽。其他模块默认100%。
各模块只按统一比例改变全部坐标、宽高、字体和点击范围，不单独改字体或产生拉伸。比例50%–250%，保存在独立变量中。
Rainmeter变量顺序必须先Project、默认比例、用户比例、ModuleScale，最后计算WidgetScale。否则引用未定义比例会导致尺寸错误。
模块外边框右键使用原生Rainmeter菜单，加入缩放项同时保留设置/可拖动。道具栏格子内继续用入口小菜单。
Clock动态QuestGlyph坐标必须乘ModuleScale；固定挂件连接在计时栏底、提醒在正下方，不能让动态标记缩放脱节。
Hotbar原生插件按客户端实际宽度归一化命中。DragTarget是唯一使用TransformationMatrix的无交互覆盖层，插件写入原逻辑X；不能把交互米表仅用矩阵缩放而不改命中。

## 独立窗口和嵌入编辑
ProportionalUnits/ProportionalControls提供统一逻辑坐标。UnitControl等包装类型的公开坐标是逻辑值；(Control)对象的Bounds/ClientSize是实际像素。不要混用。
自绘窗口通过OnUnitPaint、OnUnitMouseDown/Up/Move和OnUnitResize实现，包装层负责比例绘制与命中转换。原生文本框、标签按物理坐标和字体比例显示，保持中文输入能力。
改变比例使用保存的原设计坐标，不能累积反复取整。动态边界取整按左右/上下边缘分别计算，防止1px越界。更新控件布局时要走包装属性。
离屏逻辑文字用DrawString保持字形间距，不能在缩放逻辑位图上直接用依赖屏幕HDC字形度量的TextRenderer导致重叠。默认100%原窗口保持既定渲染。
ParchmentForm类型分别保存比例、位置和锁定，标题栏右键调整。Windows系统文件/文件夹选择器不改造、不宣称是Rainmeter皮肤。
AgendaEditorHost使用与Agenda完全重合的owned toolwindow（没有任务栏入口），而不是layered窗口无法合成的native child。编辑器逻辑宽度288，按Agenda实际宽度等比例显示，定时跟随位置/可见性。需要实际屏幕截图验证，不能只检查IsWindowVisible。
任务面板的编辑器支持实时等比缩放，保留原HWND和草稿，不刷新皮肤。隐藏/显示仍保留草稿。标题拖动遵守Rainmeter Agenda的Draggable。
日期弹层跟随拥有者比例；点外部/Esc隐藏，关闭回调不立即Dispose，拥有者关闭再统一释放。

## 视觉、任务与提醒
Clock日期x月x日（一）、时间上午/下午h:mm，默认28px预绘字图；金币栏MoneyDial深红数字、既定位置和登录会话口径保留。完整24小时独立表盘和64帧月相不能退回旧盘。
只保留天气实况、非空入口名称悬停；不增加键盘快捷键/全局钩子。道具栏空格左键无动作，三排滚轮、内部换位和拖动禁换排保持。
图标库1124项、16个物品主类；专题为搜索标签，多词AND匹配，自定义图片可复用。入口操作不修改原文件。
日期选择器直接切阳历/阴历；重复规则跟随历法。重复实例独立完成；单次删除登记excluded，整个系列删除生成规则和关联项；保留已完成、独立例外和进行中的计时。
到点任务/倒计时默认自动完成，番茄计划最后一段计划专注后完成，中间阶段不划掉；0轮不限需显式结束，autoComplete=false兼容保留。
已完成默认隐藏但不删除。筛选同组OR、跨组AND。查看任务标已读，done与alertPending仍独立。
提醒保留WS_EX_NOACTIVATE与SWP_NOACTIVATE，不使用会激活窗口的TopMost赋值，不抢回前台。用户主动拖动、查看时才处理交互。
ParchmentForm松开鼠标关闭，任务行检查按下/松开同一操作，避免关闭穿透重开。

## 收尾
只清理确认无引用的旧文件，先校验归档再移除，保留近期恢复点。本次一次性maintenance脚本不参与发布或正常构建。
不要把布局计算声称为多台电脑实测；不要把节日名当作年度调休安排。后台运行才会准时提醒，离线不补算专注轮数。

## 本机交互修复（详细证据 docs/local-input-fix.json）
五模块八边角由原生ExecuteBang启动鼠标捕获，ModuleLayout.lua更新全部动态坐标，无刷新保存比例；独立窗口ParchmentResize使用同一比例。
已有道具格必须在WM_NCHITTEST返回HTCLIENT，空格交给Rainmeter的移动/锁定，避免OS真实鼠标走非客户区而绕过换格代码。
QuestHit严格44×56，位于212,240，不能把下方提醒图和空白也做成开关区域。任务面板标题是日期/全部范围开关。
筛选为真实ToolStripDropDown，无零透明中间窗；PopupOutsideDismiss仅弹层可见时观察外部点击并关闭，不安装全局钩子，不改变前台窗口。
本轮新增测试是--selftest-input-repair及input_regression.py；后者验证实际WindowFromPoint/鼠标路由和屏幕可见图像，取代旧child-only断言。
官方docs/release-status.json仍描述GitHub v1.0.1；此次不提交Git、不更新Release，dist旧包不是当前本机修复版。

## 源码上传与关机记录
用户随后授权上传修复源码并在成功后关机。main已推送提交 217a5a0fb5bfb8cf81e7c43fe32eff87183b36a5，远程完整树校验通过；v1.0.1 Release/历史附件未更改。过程见docs/inputfix-upload-and-shutdown.json。不要把源码已上传误说成新的安装包已发布。
