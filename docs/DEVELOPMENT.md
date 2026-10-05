# 构建、测试、部署与恢复

## 日常开发

在项目根目录执行：

```powershell
py -3 tools/build.py
py -3 tools/test.py
py -3 tools/deploy.py --no-build --helper-only
```

build只生成builds/current候选，不修改运行EXE。test使用候选的隔离数据目录，并检查进程退出码；测试失败禁止部署。
helper-only只替换已验证的辅助程序，保留所有桌面资源和位置。要同时更新手动修改的皮肤模板，去掉helper-only参数。
双击Deploy.cmd会执行完整构建、测试、部署流程；Deploy.cmd --no-build只能使用同一份已有通过记录的候选EXE。
构建要求Python3及当前使用的Roslyn/Visual Studio构建工具；图像重新生成另外需要Pillow。图形集成测试需Rainmeter正在运行。

## 修改位置

编辑任务功能：src/Helper/Tasks、Calendar。修改道具栏入口与图标选择：src/Helper/Hotbar。
修改下拉菜单、日历弹层和滚动条：src/Helper/Theme。提醒窗口：src/Helper/Notifications。
修改Rainmeter布局：src/StardewUI/Clock、Hotbar、Vitals以及@Resources中的Lua。
新增C#文件后须加入config/build.json；新增动态图片系列须更新config/runtime-assets.json。

## 重新生成当前美术资源

```powershell
py -3 tools/assets/rebuild.py
```

输出位于builds/artwork-check/Resources，不会覆盖运行皮肤或原始游戏文件。生成器已合并为当前实现，不依赖旧build_v01至build_v8链。
当前日历/时间/金币数字、半圆表盘、月相、状态图标和页签使用已认可的参数。修改参数后如与现有图像不同，检查报告，不要自动覆盖。
图标库根据本机游戏数据快照生成；它不是所有家具、服装染色或模组美术的全集。

## 代码格式

```powershell
dotnet run --project tools/formatter/Formatter.csproj -- .
```

此工具使用本机.NET SDK附带的Roslyn，仅调整src/Helper和tests/source的格式，并检查前后语法token相同。不会格式化vendor或改动JSON字段。

## 原生输入插件

```powershell
py -3 tools/native.py
```

只生成builds/native/MessionStardewDrop.dll，不安装、不关闭任何程序。原生DLL被PIN，实际替换必须先让Rainmeter正常退出，复制后再正常启动。
普通辅助程序更新不需要重编译插件；部署器发现活动插件哈希不一致时会拒绝静默替换。

## 恢复与历史

Restore.cmd恢复皮肤显示，不回写旧任务JSON。近期备份包含以前的辅助EXE和当时的数据快照；不要把旧数据覆盖到之后的真实进度。
清理前的完整快照在backups/pre-refactor-*.zip，旧版源码/补丁/图片/测试在archive/history-before-0.16-*.zip。
历史压缩包内的project/对应项目根目录，runtime/对应Rainmeter运行副本；MANIFEST.json记录原路径和SHA256。需要查看时解压到临时目录，不要整包覆盖当前项目。
后续清理先运行tools/maintenance/cleanup.py查看计划，确认后才加--apply。该工具不选择data或当前C#源码，也不跟随目录链接。
