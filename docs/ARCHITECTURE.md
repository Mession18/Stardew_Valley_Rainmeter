# 当前项目架构

## 运行链路

Rainmeter 读取 `src/StardewUI` 的部署副本；Clock.lua 和 Hotbar.lua 读取本地状态摘要。
点击日期、任务按钮或道具栏菜单时，调用 `StardewUI.exe`。该程序负责任务窗口、循环规则、天气、提醒及入口管理。
原生 `MessionStardewDrop.dll` 只负责当前道具栏窗口的拖放、换位与滚轮消息；不安装全局键盘或鼠标钩子。

## C# 源码职责

| 目录 | 内容 |
| --- | --- |
| `src/Helper/Core` | 任务、入口和桌面状态模型 |
| `src/Helper/Storage` | JSON读取、互斥更新、原子保存及摘要输出 |
| `src/Helper/Tasks` | 任务日志、编辑器、番茄状态机、完成状态、筛选与图标控件 |
| `src/Helper/Calendar` | 月历、循环系列、日期实例、农历与重复设置 |
| `src/Helper/Hotbar` | 三排入口、自选图标、开始菜单与文件身份追踪 |
| `src/Helper/Theme` | 羊皮纸窗口、字体、日期弹层、下拉菜单及主题滚动条 |
| `src/Helper/Notifications` | 自适应、不激活前台的提醒窗口 |
| `src/Helper/Services` | 本地后台循环、天气与月相 |
| `src/Helper/Platform` | Windows窗口、图标及文件身份接口 |
| `src/Helper/Commands` | 非测试命令分发 |
| `tests/source` | 回归实现和测试命令分发；直接测试同一套实际控件 |

原本混在StardewUI.cs、Features.cs、Service.cs中的职责已拆开。无调用的旧任务时钟、旧日志、旧模态日历实现已移出生产源码。
部分内部类型名保留历史数字后缀以保持反射测试兼容；当前版本由config/build.json和发布报告确定，不通过数字文件名猜测。

## 构建与资源

统一入口为 tools/build.py、tools/test.py 和 tools/deploy.py。显式源文件清单在config/build.json，归档和旧草稿不会被通配编译。
Rainmeter布局的唯一源码为src/StardewUI中的INI/Lua。日常编译不会重新执行早期版本生成器，也不会把后来的布局重新覆盖回早期模板。
tools/assets/rebuild.py负责当前图集、字图和表盘资源；tools/assets/catalog.py根据assets/game-data和assets/game-textures生成图标库。
原始图集、图标兼容ID和当前字体来源保存在assets。重新生成只写builds目录，先与认可的图像核对再考虑采用。

## 状态边界

data为用户数据；builds/current为可替换候选；tests/results为测试夹具与结果；backups为恢复点；archive为不参与运行的历史。
系列模板不是每天的一条待办。未来日期按需投影，只有实际当天或被操作的实例持久化；单次删除保存例外日期，防止再次生成。
自动完成、提醒未读和计时阶段是独立字段，编辑窗口必须合并到最新状态，不用旧快照覆盖后台计时进度。
