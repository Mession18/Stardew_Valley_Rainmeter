# 1.0.0 发布验证

候选版 `builds/current/test-report.json` 和安装版 `docs/test-report.json` 各包含15组检查，所有进程必须退出码0。

## 覆盖
统一阴阳历日期选择与取消、生日/活动外观、农历节日与全年24节气对照、独立桌面月历及待办列表。
原有任务/循环/系列例外、自动完成/多选筛选、番茄计划、提醒布局与焦点、文件身份追踪、1124图标库及三排道具栏。
菜单生命周期、实际后台服务，以及隔离Rainmeter窗口中的道具栏和桌面月历/列表操作。

## 安装包
`tests/integration/package_install.py` 检查最终.rmskin的包尾、校验和、无字体和无私人数据，使用独立中文/空格路径测试首次启动及覆盖升级保留记录。
首次初始化对Rainmeter的命令使用隔离记录程序验证；真实Rainmeter交互由桌面集成测试覆盖。没有把模拟初始化称为在新电脑上真实安装。
无随包字体的11组界面/数据回归检查必须正常退出。此结果不代表所有Windows版本、分辨率或第三方软件均已实测。

## 记录
`docs/package-install-test.json`：安装包隔离测试。
`docs/release-status.json`：此次复查及GitHub提交、标签和Release。
`dist/package-audit.json`：安装包清单、哈希和隐私排除。
`docs/source-export.json`：可发布源码白名单，不上传本机审计文件本身。

历史0.16清理核对仍可在 `docs/post-cleanup-check.json` 查看；它不能替代1.0.0发布测试。

## 1.0.1 本机输入修复
候选及最终安装版16组核心回归通过；原生真实鼠标路由见docs/local-input-fix.json中的actual_input_test。实际用户桌面的添加/返回/筛选/点外收起通过，未保存测试任务。一次缩放文本断言失败未复现，原日志保留，最终复跑未改变断言。GitHub未更新。
