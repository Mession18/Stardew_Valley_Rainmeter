# Stardew Valley Rainmeter v1.0.0

星露谷风格 Windows Rainmeter 桌面 UI 项目。

将日历、任务日志、计时器、物品栏和状态栏整合成一个可自定义的桌面组件。

## 功能介绍

### Clock 时钟模块

- 日期显示
- 时间显示
- 24小时星露谷风格表盘
- 天气显示
- 月相显示
- 当前登录会话计时
- 任务提醒入口

### Calendar 日历模块

- 桌面常驻月历
- 公历/农历日期
- 节气与节日显示
- 任务完成统计
- 生日、活动标记
- 日期事件特效

### Agenda 任务日志模块

- Todo任务管理
- 循环任务
  - 每日
  - 每周
  - 每月
  - 每年
  - 自定义间隔
- 番茄钟
- 倒计时
- 截止时间提醒
- 任务图标
- 自定义颜色和活动效果

### Hotbar 道具栏模块

- 三排快捷栏
- 文件、文件夹、程序快捷入口
- 拖放添加
- 图标替换
- 自定义图标
- 滚轮切换栏位

### Vitals 状态模块

- HP状态条
- E状态条

## 安装方法

### 环境要求

- Windows 10 / Windows 11
- Rainmeter 4.5+
- 64位 Rainmeter

运行安装包不需要 Python 或开发环境。

### 安装步骤

1. 安装 Rainmeter：

https://www.rainmeter.net/

2. 下载 Release 中的：

```
Stardew_Valley_Rainmeter-1.0.0.rmskin
```

3. 双击安装。

4. 安装时勾选：

```
Load included skins
```

5. 在 Rainmeter 中加载 StardewUI。

## 使用方法

### 模块移动

默认所有模块可以移动：

- Clock
- Calendar
- Agenda
- Hotbar
- Vitals

通过 Rainmeter 设置可以锁定位置。

### 模块缩放

鼠标移动到模块边缘或角落：

- 拖动四边
- 拖动四角

即可等比例调整大小。

文字、图标、按钮会同步缩放。

### 任务系统

添加任务时可以设置：

- 普通任务
- 番茄钟
- 倒计时
- 循环任务
- 阳历日期
- 阴历日期
- 生日
- 活动

循环任务删除时支持：

- 删除本次
- 删除整个系列

## 数据位置

用户数据默认保存在：

```
@Resources/UserData/data
```

主要文件：

```
desktop.json
custom-icons
module-scales.inc
dialog-modules.json
```

任务数据不会上传 GitHub。

## 开发环境

源码结构：

```
src
 ├─ Helper
 ├─ Native
 └─ StardewUI

config
tests
tools
docs
```

开发工具：

```
Build.cmd
Test.cmd
py -3 tools/native.py
py -3 tools/package.py
```

## 开发记录

详细开发记录：

```
docs/DEVELOPMENT.md
```

包含：

- 项目架构
- 模块设计
- 测试流程
- 后续开发规范

## License

本项目为个人学习与桌面美化项目。

游戏相关素材版权归原作者所有。
