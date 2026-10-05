# 开发与验证

当前实现位于 src/Helper、src/Native 和 src/StardewUI。config/build.json 显式列出编译文件，config/runtime-assets.json 列出运行资源。历史迁移脚本不参与构建。

在 Windows x64 上安装 Python 3 和 Visual Studio C# 构建工具。Build.cmd 生成 builds/current 候选，Test.cmd 执行隔离数据回归并检查进程退出码。首次检出无需真实 data/desktop.json。

原生插件二进制随源码提供；修改 src/Native/StardewDrop.cpp 后运行 `py -3 tools/native.py`，将 builds/native/MessionStardewDrop.dll 复制到 src/StardewUI/@Resources/Tools，再重新构建和测试。Rainmeter 会固定加载原生插件，磁盘文件哈希不代表进程内已加载版本；更新正式插件须先正常退出 Rainmeter。

`py -3 tools/test.py --desktop` 运行本机 Rainmeter 隔离皮肤检查，需要已安装并运行 Rainmeter。输入回归使用唯一名称的候选插件，避免复用已固定加载的旧代码。这是当前电脑实测，不代表多台电脑验证。

`py -3 tools/package.py` 只接受当前源码对应且通过回归的候选。`py -3 tests/integration/package_install.py` 验证无字体、中文路径、首次初始化和合并升级。安装包采用 MergeSkins=1，不包含用户任务、图标、窗口设置、字体二进制或开发机绝对路径。

运行安装包无需 Python、编译器或游戏安装。任务编辑使用独立羊皮纸窗口；后台服务运行时才会准时提醒，离线不补算专注轮数。
