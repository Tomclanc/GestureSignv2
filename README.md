<p align="center">
  <img src="docs/assets/logo.png" width="96" alt="GestureSign V2 Logo">
</p>

<h1 align="center">GestureSign V2</h1>

<p align="center">
  面向 Windows 11 的触控板、触摸屏和鼠标手势工具，支持 TipTap、边缘交互与本地 AI 意图判断。
</p>

<p align="center">
  <a href="https://github.com/Tomclanc/GestureSignv2/releases/latest">
    <img alt="Release" src="https://img.shields.io/github/v/release/Tomclanc/GestureSignv2?style=flat-square">
  </a>
  <a href="https://winstall.app/apps/Tomclanc.GestureSignV2">
    <img alt="WinGet" src="https://img.shields.io/badge/winget-Tomclanc.GestureSignV2-0078D4?style=flat-square">
  </a>
  <a href="https://apps.microsoft.com/store/detail/9P2WKMHF43PN?cid=DevShareMCLPCB">
    <img alt="Microsoft Store" src="https://img.shields.io/badge/Microsoft%20Store-Download-0078D4?style=flat-square&logo=microsoft">
  </a>
  <img alt="Windows 11" src="https://img.shields.io/badge/Windows-11-0078D4?style=flat-square">
  <img alt="WinUI 3" src="https://img.shields.io/badge/UI-WinUI%203-0078D4?style=flat-square">
  <img alt="Platform" src="https://img.shields.io/badge/Platform-x64%20%2F%20ARM64-555?style=flat-square">
</p>

<p align="center">
  简体中文 | <a href="#english">English</a> | <a href="#日本語">日本語</a> | <a href="#软件展示">软件展示 / Screenshots</a> | <a href="#赞赏">赞助 / Sponsor</a>
</p>

## ⭐ 感谢 50 Stars！

GestureSign V2 达到 **50 Stars** 了！感谢每一位点亮 Star、试用软件、反馈问题和参与贡献的朋友。你们的支持，是我继续修复问题、打磨手势体验的动力。感谢大家一路支持！

## 软件展示

### 动作管理

按应用管理手势与命令，查看轨迹缩略图，并导入、导出或备份配置。

| 浅色模式 / Light | 深色模式 / Dark |
| --- | --- |
| ![浅色模式的动作管理界面](docs/assets/screenshots/actions.png) | ![深色模式的动作管理界面](docs/assets/screenshots/actions-dark.png) |

### Xbox 大屏模式 / Xbox full-screen experience / Xbox 全画面

进入大屏模式后，应用会隐藏系统标题栏和窗口边框。下图为在 Windows 上模拟大屏信号后拍摄的实际应用窗口。

![模拟 Xbox 大屏信号时的 GestureSign V2 界面](docs/assets/screenshots/xbox-big-screen.png)

### 多语言 / Languages / 多言語

日语界面展示本地化导航与手势库。阿拉伯语界面采用从右到左的布局。

| 日本語 | العربية · RTL |
| --- | --- |
| ![日语界面的手势库](docs/assets/screenshots/gestures-ja.png) | ![阿拉伯语界面的从右到左布局](docs/assets/screenshots/actions-ar-rtl-218265b4.png) |

### 手势库 / Gesture library / ジェスチャーライブラリ

按手指数量查看轨迹预览，支持重训、改名和导入导出手势。

![手势库与多指轨迹预览](docs/assets/screenshots/gestures.png)

### TipTap 与边缘交互 / TipTap and edges / TipTap とエッジ操作

按住手指，再用另一指轻点不同方向；可为各组合以及触控板、触摸屏四边分别配置动作。

![TipTap 手指组合与四方向动作设置](docs/assets/screenshots/tiptap.png)

### 输入设备 / Input devices / 入力デバイス

分别管理鼠标、触摸屏等输入方式，选择鼠标手势启动键，并设置触摸屏边缘屏蔽区。

![输入设备、鼠标启动键与触摸屏屏蔽区设置](docs/assets/screenshots/input-settings.png)

### 无障碍设置 / Accessibility / アクセシビリティ

提供大控件、手势轨迹编号和触控板边缘宽度设置，适应不同操作需求。

![无障碍显示与操作设置](docs/assets/screenshots/accessibility.png)

### 快捷操作 / Quick Actions / クイックアクション

在应用内管理可选环形菜单组件，并设置独立唤起快捷键。

![环形菜单组件与快捷操作页面](docs/assets/screenshots/quick-actions.png)

## 项目简介

GestureSign V2 是基于经典开源项目 [TransposonY/GestureSign](https://github.com/TransposonY/GestureSign) 的 Windows 11 适配重构版。

原版 GestureSign 长期未维护，在新系统和高强度使用场景下容易遇到按键粘滞、界面老旧、DPI 适配不足等问题。这个版本的目标很直接：保留原来的手势能力，同时修复 Windows 11 下的体验问题，并用更现代的 WinUI 3 界面重新承载配置流程。

## 客制化软件开发

我也有偿承接客制化软件开发。有需求欢迎通过 [GitHub Issues](https://github.com/Tomclanc/GestureSignv2/issues) 联系，说明希望实现的功能、预算和期望交付时间。具体开发范围、费用与排期沟通后确认。

## 社区客制化

[社区客制化指南](docs/COMMUNITY-CUSTOMIZATION.md)介绍如何分享手势、动作、Kando 环形菜单和脚本。欢迎[发布你的配置或玩法](https://github.com/Tomclanc/GestureSignv2/issues/new?template=community-customization.yml)。

## 主要特性

- WinUI 3 重构界面，适配 Windows 11 圆角、Mica 风格、深色 / 亮色模式动态切换。
- 适配 Windows 上的 Xbox 大屏模式，自动调整窗口边框和标题栏显示，方便在掌机与大屏游戏环境中使用。
- 支持触控板手势、触摸屏手势、鼠标手势、手势轨迹显示和手势缩略图预览。
- 新增“快捷操作”页面，可按需下载环形菜单组件，并用独立快捷键唤起径向菜单。
- 新增“边缘交互”页面，可为触控板和触摸屏上 / 下 / 左 / 右边缘点击与边缘滑动单独绑定动作。
- 边缘手势可作为普通动作加入任意程序分组，当前应用动作优先，未命中时自动回退全局动作。
- 本地意图学习与 AI 否决，支持手动纠正误判；可用推理后端及回退情况在设置中显示。
- 支持按程序、窗口类名、可执行文件、标题和分组管理动作。
- 支持快捷键、浏览器、窗口、媒体、系统操作等常用命令；新增动作时可直接配置要执行的命令，音量、亮度、打开文件、运行命令等常用命令提供专用编辑控件。
- 支持忽略列表，可按 exe、窗口类名、标题等规则排除指定程序；也可按手势设置全局或指定程序范围的忽略规则。
- 支持通过“运行命令 → 选择脚本”调用 PowerShell、CMD/BAT、Python 和 AutoHotkey 脚本，详见[脚本扩展说明](docs/SCRIPTS.md)。
- 支持优先使用系统触控板设置、Edge 自带手势，并可排除全屏场景。
- 支持将配置文件切换到 OneDrive `Apps\GestureSign V2` 目录，由 OneDrive 负责跨设备同步。
- 支持托盘图标、托盘菜单、单实例启动和更方便阅读的手势日志；托盘可一键暂停/恢复手势识别。
- 支持 90 种 Windows 语言和地区变体，并为阿拉伯语、波斯语、希伯来语、乌尔都语和维吾尔语提供从右到左布局。
- 针对高 DPI、高刷新率屏幕做了界面和输入体验优化。

### 本地 AI 意图学习（可选）

纠正误判后，程序可以在本机用已标注的样本训练模型，帮助区分手势与普通滚动。[组件下载](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) 提供 CPU 轻量版和硬件加速版。硬件版优先尝试兼容的 NPU，其次是受支持的 GPU，无法使用时回退到 CPU。可在「意图学习」查看实际使用的设备。

## 下载

### Microsoft Store（推荐）

<a href="https://apps.microsoft.com/store/detail/9P2WKMHF43PN?cid=DevShareMCLPCB"><img alt="从 Microsoft Store 获取" width="240px" src="https://get.microsoft.com/images/zh-cn%20dark.svg" /></a>

### WinGet

GestureSign V2 已发布到 Windows Package Manager，可以直接通过 winget 安装：

```powershell
winget install --id Tomclanc.GestureSignV2 --source winget
```

也可以前往 [Releases](https://github.com/Tomclanc/GestureSignv2/releases/latest) 下载最新便携版。

GitHub 当前版本为 **18.4.30**；Microsoft Store 和 WinGet 的上架进度可能不同，获取此版本请使用下方 GitHub 附件。

当前版本：

| 架构 | MSI 安装包 | 便携版 ZIP |
| --- | --- | --- |
| x64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64-portable.zip) |
| ARM64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64-portable.zip) |

GitHub 的 MSI 和 ZIP 使用系统共享的 .NET 和 Windows App SDK 运行库，商店版随包提供 .NET；环形菜单和 AI 组件均为可选 DLC，独立下载。便携版解压后运行 `GestureSignV2.WinUI.exe`，升级前退出旧版设置窗口和托盘后台。

运行需要对应架构的 .NET 11 Desktop Runtime 和 Windows App SDK Runtime。WinGet 会按清单安装依赖；手动安装或使用便携版时，请先安装所需运行环境。NPU 另需兼容硬件、驱动与 Windows ML 官方执行提供程序。

如 WinGet 尚未同步新版或缺少运行时，请先安装对应架构的 [Windows App Runtime 2.7.2 或更高的 2.x 版本](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads)，再安装上方 GitHub 附件。

## 更新内容

### 18.4.30

- 可用内存较少时，设置窗口会释放非当前页面的控件，并缩小应用图标缓存。内存进一步减少时会清空缓存，当前页面上的图标仍然可见。
- [意图学习组件 18.4.30](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) 在电脑空闲时检查已标注样本。首次建立索引后只重读有变化的轨迹，标签和训练样本没有变化时跳过训练。已安装组件的用户请在「意图学习」中单独更新。

### 历史版本

此前版本支持各版本共用用户配置，修复了选项保存失败、登录后托盘图标偶尔消失和取消触控板手势时可能崩溃的问题，改进了新动作的排列和命令编辑，并陆续加入紧凑手势库、动作库、多段录制、打开编辑器即可录制，以及触控板、触摸屏和鼠标的边缘与多指手势。也改进了快捷键录入、搜索和托盘、环形菜单更新和卸载、本地意图识别与多语言支持，并迁移到共享 .NET 11 运行时。各版本的详细记录见 [GitHub Releases](https://github.com/Tomclanc/GestureSignv2/releases)。

## 安装

1. 下载 MSI 安装包。
2. 双击安装，按提示完成安装。
3. 从桌面快捷方式或开始菜单打开 `GestureSign V2`。
4. 在“动作”页面启用手势识别，并按需添加程序、手势和命令。

配置文件默认保存在：

```text
%USERPROFILE%\.GestureSignV2
```

启用 OneDrive 同步后，配置文件位于 OneDrive 的 `Apps\GestureSign V2` 目录。

日志文件默认保存在：

```text
%LocalAppData%\GestureSign V2
```

## 快速使用

1. 打开“动作”页面，确认“手势识别”已开启。
2. 在左侧选择“全局动作”或某个程序分组。
3. 点击“新动作”，在列表首位找到新动作并点“编辑”，绘制手势或从手势库选用轨迹，然后保存。
4. 点击“设置命令”，再点“添加命令”，为手势绑定要执行的操作。
5. 回到桌面或目标应用中使用手势触发操作。

如果某个程序已经有系统级手势或自带手势，例如 Windows 11 触控板设置、Microsoft Edge 鼠标手势，可以在“选项”中开启优先使用系统或应用自带行为。

## 页面说明

- “动作”：管理全局动作、程序动作、分组、手势和命令。
- “忽略”：添加不参与识别的程序、窗口或匹配规则。
- “手势”：查看、导入、导出、重训和整理手势库。
- “动作库”：浏览和复用已保存的动作。
- “快捷操作”：选择或编辑环形菜单、设置唤起快捷键、打开菜单设置或预览菜单。
- “边缘交互”：设置触控板和触摸屏四边点击与边缘滑动动作，以及触控板 TipTap 动作：按住 1、2 或 3 个手指，再用另一指在按住的手指组左、右、上、下轻点，可分别绑定共 12 种动作，支持连续轻点。
- “意图学习”：管理学习组件、查看推理设备、纠正样本和设置 AI 否决。
- “选项”：调整轨迹外观、输入设备、全屏排除和启动项。
- “关于”：查看版本、项目链接、日志和维护信息。

## 可选组件与更新

在「快捷操作」管理环形菜单，在「意图学习」管理学习组件。两个页面均可单独检查更新，并通过 GitHub 下载对应架构的组件。也可在「快捷操作」通过「从 ZIP 安装」导入环形菜单包。

## 兼容性

- 推荐系统：Windows 11 x64 / ARM64。
- GitHub 18.4.30 同时提供 x64 / ARM64 的 MSI 和便携 ZIP；请按设备架构选择，不提供 x86 包。
- Windows 10 理论上可运行部分功能，但主要适配目标是 Windows 11。

## 反馈问题

如果遇到手势无法触发、录制异常、配置无法保存或界面显示问题，请在 Issues 中提供：

- 系统版本和屏幕缩放比例。
- 使用的是鼠标、触控板还是触摸屏，并附设备型号。
- 目标应用名称，以及是否全屏。
- “关于”页面中的日志内容。
- 标注问题位置的截图，以及复现步骤和实际现象。

## 致谢

**特别鸣谢 [Pianism1108](https://github.com/Pianism1108)**：感谢你在搭载高通骁龙处理器的 Surface Pro 上持续协助 ARM64 平台测试，提供复现反馈与日志，帮助排查手势输入问题并验证修复。你的实机测试为 GestureSign V2 的 ARM64 支持提供了重要帮助！

特别感谢 [Lambchop1020](https://github.com/Lambchop1020) 贡献日语翻译资源、推进界面翻译资源化，并指出代码中写死的中文文字。这些贡献已通过 [PR #13](https://github.com/Tomclanc/GestureSignv2/pull/13) 整合，保留原始提交与署名，并继续包含在 18.3.7 中。感谢你帮助 GestureSign V2 完善日语支持！详见 [日语本地化反馈 #10](https://github.com/Tomclanc/GestureSignv2/issues/10)。

感谢原项目 [TransposonY/GestureSign](https://github.com/TransposonY/GestureSign) 以及 HighSign、MahApps.Metro、WGestures 等项目。GestureSign V2 仍然站在这些工作的基础上继续前进。

**特别鸣谢 [Kando](https://github.com/kando-menu/kando) 及其作者 Simon Schneegans。** 感谢 Kando 开源环形菜单项目为快捷操作提供交互设计参考。随组件分发的上游资源保留相应许可证和署名。

## 赞赏

### 个人用户

如果 GestureSign V2 对你有帮助，欢迎自愿通过微信赞赏支持日常维护、问题修复和设备测试。所有现有功能均可自由使用。

<img alt="Tom 的微信赞赏码" width="360" src="docs/assets/donation-wechat.jpg" />

### 企业及硬件厂商

欢迎赞助 GestureSign V2 的开源维护，也欢迎提供测试设备，帮助我验证 Windows 触控板、触摸屏、鼠标及 ARM64 设备上的手势兼容性。可以先在 [GitHub Issues](https://github.com/Tomclanc/GestureSignv2/issues/new?title=%E8%B5%9E%E5%8A%A9%E5%90%88%E4%BD%9C%EF%BC%9A) 留下公司或项目名称、设备型号和合作方向，具体细节再私下沟通。

---

## English

### ⭐ Thank you for 50 stars!

GestureSign V2 has reached **50 stars**! Thank you to everyone who has starred the project, tried the app, reported issues, or contributed. Your support keeps me motivated to fix problems and improve the gesture experience. Thank you for being part of this project!

### Screenshots

The [gallery above](#软件展示) shows the 18.4.17 WinUI interface in light and dark mode, the app window with an Xbox full-screen signal simulated, and Japanese and right-to-left Arabic layouts. It also shows the gesture library, TipTap, input devices, accessibility and Quick Actions.

GestureSign V2 is a Windows 11 focused rebuild of the classic open-source project [TransposonY/GestureSign](https://github.com/TransposonY/GestureSign).

The original GestureSign has not been actively maintained for a long time. On newer Windows systems, users may run into sticky modifier keys, dated UI behavior, DPI issues, and inconsistent gesture capture. GestureSign V2 keeps the original gesture workflow while improving the Windows 11 experience and moving the configuration interface to a modern WinUI 3 design.

## Custom Software Development

I'm available for paid custom software development. To discuss a project, contact me through [GitHub Issues](https://github.com/Tomclanc/GestureSignv2/issues) with the features you need, your budget, and your preferred delivery date. Scope, pricing, and schedule will be agreed upon after discussing the requirements.

## Community Customization

See the [community customization guide](docs/COMMUNITY-CUSTOMIZATION.md#community-customization) for gestures, actions, Kando menus, and scripts, or [share your setup](https://github.com/Tomclanc/GestureSignv2/issues/new?template=community-customization.yml).

## Features

- Rebuilt WinUI 3 interface with Windows 11 rounded corners, Mica styling, and light / dark theme support.
- Adapts to Xbox full-screen experience on Windows by automatically adjusting window borders and title-bar visibility for handheld and big-screen gaming environments.
- Touchpad, touchscreen, and mouse gestures with gesture trails and thumbnail previews.
- New Quick Actions page with an optional radial-menu component and dedicated hotkey triggers.
- New Edge Interaction page for touchpad and touchscreen edge taps and edge swipes.
- Edge gestures can also be added to regular app groups; app-specific actions take priority and fall back to global actions when no executable app action is found.
- Local intent learning and AI veto with manual corrections and visible inference backend/fallback status.
- Per-app actions with matching by executable, window class, title, and groups.
- Common commands such as hotkeys, browser actions, window actions, media controls, system operations, file launching, volume, brightness, and command execution. New actions can include their initial command directly from the add-action dialog.
- Ignore list support for excluding specific apps, windows, or matching rules.
- Options to prefer Windows touchpad gestures or built-in browser gestures, with fullscreen exclusions.
- Optional OneDrive sync stores configuration under `OneDrive\Apps\GestureSign V2` and lets OneDrive handle cross-device synchronization.
- Tray icon, tray menu, single-instance startup, readable gesture logs, and one-click pause/resume from the tray.
- 90 Windows language and regional variants, with right-to-left layout for Arabic, Persian, Hebrew, Urdu, and Uyghur.
- Improved UI and input behavior for high-DPI and high-refresh-rate displays.

### Local intent learning (optional)

Correct misclassified inputs to train a local model that distinguishes gestures from scrolling. The [component downloads](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) include a lightweight CPU build and a hardware build. The latter tries a compatible NPU, then a supported GPU and falls back to the CPU. Check Intent Learning for the active backend.

## Download

### Microsoft Store (recommended)

<a href="https://apps.microsoft.com/store/detail/9P2WKMHF43PN?cid=DevShareMCLPCB"><img alt="Get it from Microsoft Store" width="240px" src="https://get.microsoft.com/images/en-us%20dark.svg" /></a>

### WinGet

GestureSign V2 is available from Windows Package Manager. Install it with winget:

```powershell
winget install --id Tomclanc.GestureSignV2 --source winget
```

You can also get the latest portable build from [Releases](https://github.com/Tomclanc/GestureSignv2/releases/latest).

The current GitHub release is **18.4.30**. Microsoft Store and WinGet availability may differ; use the GitHub assets below for this version.

Current version:

| Architecture | MSI installer | Portable ZIP |
| --- | --- | --- |
| x64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64-portable.zip) |
| ARM64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64-portable.zip) |

The GitHub MSI and ZIP use shared .NET and Windows App SDK runtimes. The Store build includes .NET. The radial-menu and AI components are separate optional downloads. Extract the portable ZIP and run `GestureSignV2.WinUI.exe`; exit the old settings window and tray daemon before upgrading.

The matching .NET 11 Desktop Runtime and Windows App SDK Runtime are required. WinGet installs the declared dependencies; install them separately when using the MSI manually or the portable ZIP. NPU use also requires compatible hardware, drivers and an official Windows ML execution provider.

If the WinGet catalog is behind, install [Windows App Runtime 2.7.2 or a later 2.x release](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads) for your architecture before using the GitHub downloads above.

### What's new in 18.4.30

- When memory runs low, Settings releases controls from inactive pages and keeps fewer app icons in memory. Under critical pressure, it clears the icon cache while keeping visible icons on screen.
- [Intent Learning 18.4.30](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) checks labeled samples when the computer is idle. After indexing, it rereads only changed traces and skips training if the labeled set is unchanged. Update the optional component separately in Intent Learning.

### Previous releases

Earlier releases added shared settings across editions and fixed settings save failures, a missing tray icon after sign-in and a crash when canceling touchpad gestures, improved new-action ordering and command editing, and added the compact gesture library, Action Library, multi-stage recording, and ready-to-record gesture editing. They also expanded multi-finger and edge gestures, refined shortcut capture, search and tray controls, improved radial-menu maintenance, and updated local intent recognition and localization alongside the move to shared .NET 11. See [GitHub Releases](https://github.com/Tomclanc/GestureSignv2/releases) for the full history.

## Installation

1. Download the MSI installer.
2. Double-click the installer and follow the setup prompts.
3. Open `GestureSign V2` from the desktop shortcut or Start menu.
4. Go to the Actions page, enable gesture recognition, and add apps, gestures, and commands as needed.

Configuration files are stored in:

```text
%USERPROFILE%\.GestureSignV2
```

When OneDrive sync is enabled, configuration is stored in:

```text
%UserProfile%\OneDrive\Apps\GestureSign V2
```

Log files are stored in:

```text
%LocalAppData%\GestureSign V2
```

## Quick Start

For a step-by-step walkthrough and troubleshooting, see the [English user guide](https://github.com/Tomclanc/GestureSignv2/issues/32#issuecomment-7473023750).

1. Open the Actions page and make sure gesture recognition is enabled.
2. Select Global Actions or an app group on the left.
3. Click **New Action**. On the first card in the list, click **Edit**, draw or select a gesture, then save.
4. Click **Set Command**, then **Add command** to choose what the gesture should do.
5. Return to the desktop or target app and trigger the gesture.

If an app already has system-level or built-in gestures, such as Windows 11 touchpad gestures or Microsoft Edge mouse gestures, you can enable the related preference options on the Options page.

## Pages

- Actions: Manage global actions, app actions, groups, gestures, and commands.
- Ignore: Exclude apps, windows, or matching rules from gesture recognition.
- Gestures: View, import, export, retrain, and organize the gesture library.
- Action Library: Browse and reuse saved actions.
- Quick Actions: Select or edit radial menus, configure their shortcuts, open menu settings, or preview a menu.
- Edge Interaction: Configure taps and swipes along all four edges of the touchpad and touchscreen, plus touchpad TipTap actions: hold one, two, or three fingers and tap with another finger to the left, right, above, or below the held finger group. Each of the 12 combinations can have its own action, and repeated taps are supported.
- Intent Learning: Manage the component, check the active backend, correct samples and configure AI veto.
- Options: Adjust trails, input devices, fullscreen exclusions and startup behavior.
- About: View the version, project links, logs, and maintenance information.

## Optional components and updates

Manage the radial menu in Quick Actions and the learning component in Intent Learning. Each page can check for updates independently and download the package for your architecture from GitHub. Quick Actions also supports installing the radial-menu component from a ZIP.

## Compatibility

- Recommended OS: Windows 11 x64 / ARM64.
- GitHub 18.4.30 provides x64 / ARM64 MSI and portable ZIP packages. Choose the architecture matching your device; x86 is not supported.
- Windows 10 may run some features, but Windows 11 is the primary target.

## Feedback

When reporting gesture, recording, saving, or UI issues, please include:

- Windows version and display scaling.
- Input device: mouse, touchpad or touchscreen, including the device model.
- Target app name and whether it is fullscreen.
- Logs from the About page.
- Screenshots marking the problem, reproduction steps and actual behavior.

## Credits

**Special thanks to [Pianism1108](https://github.com/Pianism1108)** for ongoing ARM64 testing on a Qualcomm Snapdragon-powered Surface Pro, sharing reproduction details and logs, and helping investigate gesture-input issues and verify fixes. Your testing on real hardware has been invaluable to GestureSign V2’s ARM64 support!

Special thanks to [Lambchop1020](https://github.com/Lambchop1020) for contributing Japanese translation resources, moving UI translations into the localization catalog, and identifying hard-coded Chinese text. These contributions were integrated in [PR #13](https://github.com/Tomclanc/GestureSignv2/pull/13), with the original commit and attribution preserved, and remain included in 18.3.7. Thank you for helping improve Japanese support in GestureSign V2! See [Japanese localization feedback #10](https://github.com/Tomclanc/GestureSignv2/issues/10).

Thanks to [TransposonY/GestureSign](https://github.com/TransposonY/GestureSign), HighSign, MahApps.Metro, WGestures, and the projects this work builds on.

**Special thanks to [Kando](https://github.com/kando-menu/kando) and its author, Simon Schneegans.** The open-source radial menu inspired the interaction design in Quick Actions. Upstream resources distributed with the component retain their licenses and attribution.

## Support the project

### Individual support

If GestureSign V2 is useful to you, you can make a voluntary contribution via WeChat Pay to support maintenance, bug fixes, and device testing. All existing features are free to use.

<img alt="Tom's WeChat appreciation code" width="360" src="docs/assets/donation-wechat.jpg" />

### Companies and hardware vendors

Companies can sponsor open-source maintenance or provide test hardware to help me verify gesture compatibility across Windows touchpads, touchscreens, mice, and ARM64 devices. To start a conversation, open a [GitHub issue](https://github.com/Tomclanc/GestureSignv2/issues/new?title=Sponsorship%3A%20) with your company or project name, device model, and what you would like to support. We can discuss the details privately.

---

## 日本語

### ⭐ 50 Stars ありがとうございます！

GestureSign V2 が **50 Stars** に到達しました！Star を付けてくださった皆さん、アプリを試してくださった皆さん、不具合の報告や開発に協力してくださった皆さん、ありがとうございます。皆さんの応援が、不具合の修正やジェスチャー操作の改善を続ける励みになっています。これからもよろしくお願いします！

### 画面

[上のギャラリー](#软件展示)では、18.4.17 の WinUI 画面を紹介しています。ライト・ダークモード、Xbox 全画面の検知を模擬したウィンドウ、日本語と右から左へ表示するアラビア語に加え、ジェスチャーや設定画面も掲載しています。

GestureSign V2 は、クラシックなオープンソースプロジェクト [TransposonY/GestureSign](https://github.com/TransposonY/GestureSign) を Windows 11 向けに再構築したバージョンです。

元の GestureSign は長い間積極的にメンテナンスされていません。新しい Windows 環境では、修飾キーが押されたままになる、UI の挙動が古い、高 DPI 環境で表示が崩れる、ジェスチャー入力が安定しない、といった問題が起こることがあります。GestureSign V2 は従来のジェスチャーワークフローを保ちながら、Windows 11 での体験を改善し、設定画面をモダンな WinUI 3 デザインへ移行しています。

## ソフトウェアの受託開発

有償でソフトウェアのカスタム開発を承っています。ご相談は [GitHub Issues](https://github.com/Tomclanc/GestureSignv2/issues) から、実現したい機能、ご予算、ご希望の納期をお知らせください。開発範囲、費用、スケジュールはご相談のうえ決定します。

## コミュニティで設定を共有

ジェスチャー、アクション、Kando のラジアルメニュー、スクリプトの共有については、[コミュニティガイド（中国語・英語）](docs/COMMUNITY-CUSTOMIZATION.md#community-customization)をご覧ください。[自分の設定を共有する](https://github.com/Tomclanc/GestureSignv2/issues/new?template=community-customization.yml)

## 主な機能

- Windows 11 の角丸、Mica スタイル、ライト / ダークテーマに対応した WinUI 3 インターフェイス。
- Windows の Xbox 全画面エクスペリエンスに対応し、ウィンドウ枠とタイトルバーの表示を自動調整。携帯型ゲーミング PC や大画面のゲーム環境で利用できます。
- タッチパッド、タッチスクリーン、マウスジェスチャー、ジェスチャー軌跡、ジェスチャーサムネイルプレビュー。
- ラジアルメニューのオプションコンポーネントを必要なときにダウンロードできる Quick Actions ページと、専用ホットキーによる呼び出し。
- タッチパッドとタッチスクリーンのエッジタップ / エッジスワイプを設定できる Edge Interaction ページ。
- エッジジェスチャーは通常のアプリグループにも追加でき、アプリ別アクションを優先し、見つからない場合はグローバルアクションへフォールバックします。
- ローカル意図学習と AI 拒否、誤判定の手動修正、推論バックエンドとフォールバック状態の表示。
- 実行ファイル、ウィンドウクラス、タイトル、グループによるアプリ別アクション管理。
- ホットキー、ブラウザー操作、ウィンドウ操作、メディア制御、システム操作などの一般的なコマンド。新規アクション作成時に初期コマンドも同じダイアログで設定できます。
- 特定のアプリ、ウィンドウ、マッチングルールを除外できる無視リスト。
- Windows タッチパッドジェスチャーやブラウザー内蔵ジェスチャーを優先するオプションと、全画面除外設定。
- OneDrive 同期を有効にすると、設定を `OneDrive\Apps\GestureSign V2` に保存し、OneDrive でデバイス間同期できます。
- トレイアイコン、トレイメニュー、単一インスタンス起動、読みやすいジェスチャーログ、トレイからの一時停止 / 再開。
- 90 種類の Windows 言語／地域バリアント。アラビア語、ペルシア語、ヘブライ語、ウルドゥー語、ウイグル語では右から左のレイアウトに対応します。
- 高 DPI および高リフレッシュレート環境向けの UI と入力体験の改善。

### ローカルでの意図学習（任意）

誤判定を修正すると、ラベル付きのサンプルを使って端末上でジェスチャーとスクロールの違いを学習できます。[コンポーネント](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) には軽量な CPU 版とハードウェア版があります。ハードウェア版は対応する NPU、GPU の順に試し、利用できない場合は CPU を使用します。実際の推論デバイスは Intent Learning で確認できます。

## ダウンロード

### Microsoft Store（推奨）

<a href="https://apps.microsoft.com/store/detail/9P2WKMHF43PN?cid=DevShareMCLPCB"><img alt="Microsoft Store から入手" width="240px" src="https://get.microsoft.com/images/ja%20dark.svg" /></a>

### WinGet

GestureSign V2 は Windows Package Manager からインストールできます:

```powershell
winget install --id Tomclanc.GestureSignV2 --source winget
```

最新のポータブル版は [Releases](https://github.com/Tomclanc/GestureSignv2/releases/latest) からも入手できます。

GitHub の現在のリリースは **18.4.30** です。Microsoft Store と WinGet では公開時期が異なる場合があるため、このバージョンは以下の GitHub 添付ファイルから入手してください。

現在のバージョン:

| アーキテクチャ | MSI インストーラー | ポータブル ZIP |
| --- | --- | --- |
| x64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-x64-portable.zip) |
| ARM64 | [MSI](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64.msi) | [ZIP](https://github.com/Tomclanc/GestureSignv2/releases/download/v18.4.30/GestureSign-V2-18.4.30-arm64-portable.zip) |

GitHub の MSI 版と ZIP 版は共有の .NET と Windows App SDK ランタイムを使用します。ストア版には .NET が含まれます。ラジアルメニューと AI コンポーネントは任意の追加ダウンロードです。ZIP を展開し、`GestureSignV2.WinUI.exe` を実行してください。更新前に旧版の設定画面とトレイのバックグラウンドプロセスを終了します。

対応アーキテクチャの .NET 11 Desktop Runtime と Windows App SDK Runtime が必要です。WinGet は宣言された依存関係をインストールします。MSI を手動でインストールする場合やポータブル版を使用する場合は、必要なランタイムを別途インストールしてください。NPU の利用には対応ハードウェア、ドライバー、Windows ML 公式実行プロバイダーも必要です。

WinGet への反映前は、対応する [Windows App Runtime 2.7.2 以降の 2.x](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads) をインストールしてから、上記の GitHub 版をご利用ください。

### 18.4.30 の更新内容

- 空きメモリが少なくなると、設定画面は表示していないページのコントロールを解放し、アプリのアイコンキャッシュを縮小します。さらに不足すると、表示中のアイコンを残してキャッシュを消去します。
- [意図学習コンポーネント 18.4.30](https://github.com/Tomclanc/GestureSignv2/releases/tag/intent-dlc-v18.4.30) はパソコンのアイドル時にラベル付きサンプルを確認します。索引の作成後は変更された軌跡だけを読み直し、学習対象に変更がなければ再学習を省きます。導入済みの場合は「意図学習」で個別に更新してください。

### 過去のバージョン

以前のバージョンでは、各エディションで設定を共有できるようにし、設定の保存に失敗する問題やログイン後にトレイアイコンが消える問題やタッチパッド操作のキャンセル時にクラッシュする問題を修正し、新規アクションの表示順とコマンド編集を改善し、コンパクトなジェスチャーライブラリ、アクションライブラリ、複数段階の録画、編集画面を開いてすぐに録画できる機能を追加しました。複数指と画面端の操作、ショートカット入力、検索、トレイ、ラジアルメニューの管理、ローカルでの意図認識、多言語対応も改善し、共有 .NET 11 ランタイムに移行しました。各バージョンの詳細は [GitHub Releases](https://github.com/Tomclanc/GestureSignv2/releases) をご覧ください。

## インストール

1. MSI インストーラーをダウンロードします。
2. インストーラーをダブルクリックし、画面の案内に従ってセットアップを完了します。
3. デスクトップショートカットまたはスタートメニューから `GestureSign V2` を開きます。
4. Actions ページでジェスチャー認識を有効にし、必要に応じてアプリ、ジェスチャー、コマンドを追加します。

設定ファイルは次の場所に保存されます:

```text
%USERPROFILE%\.GestureSignV2
```

OneDrive 同期を有効にした場合、設定ファイルは次の場所に保存されます:

```text
%UserProfile%\OneDrive\Apps\GestureSign V2
```

ログファイルは次の場所に保存されます:

```text
%LocalAppData%\GestureSign V2
```

## クイックスタート

1. Actions ページを開き、ジェスチャー認識が有効になっていることを確認します。
2. 左側で Global Actions またはアプリグループを選択します。
3. New Action をクリックします。一覧の先頭に表示されたカードで Edit を開き、ジェスチャーを描画するかライブラリから選んで保存します。
4. Set Command、Add command の順にクリックし、ジェスチャーで実行する操作を選びます。
5. デスクトップまたは対象アプリに戻り、ジェスチャーを実行します。

アプリが Windows 11 のタッチパッドジェスチャーや Microsoft Edge のマウスジェスチャーなど、システムまたはアプリ内蔵のジェスチャーを持っている場合は、Options ページで関連する優先オプションを有効にできます。

## ページ

- Actions: グローバルアクション、アプリアクション、グループ、ジェスチャー、コマンドを管理します。
- Ignore: ジェスチャー認識から除外するアプリ、ウィンドウ、マッチングルールを設定します。
- Gestures: ジェスチャーライブラリの表示、インポート、エクスポート、再学習、整理を行います。
- Action Library: 保存済みのアクションを確認して再利用します。
- Quick Actions: ラジアルメニューの選択と編集、ホットキーの設定、メニュー設定の表示、プレビューができます。
- Edge Interaction: タッチパッドとタッチスクリーンの四辺でのタップ／スワイプに加え、タッチパッドの TipTap アクションを設定します。1 本、2 本、または 3 本の指を置いたまま、別の指でその指のグループの左・右・上・下を軽くタップすると、合計 12 通りの操作にそれぞれアクションを割り当てられます。連続タップにも対応しています。
- Intent Learning: コンポーネントの管理、推論デバイスの確認、サンプルの修正、AI 拒否の設定を行います。
- Options: 軌跡、入力デバイス、全画面除外、起動時の動作を設定します。
- About: バージョン、プロジェクトリンク、ログ、メンテナンス情報を確認します。

## オプションコンポーネントのダウンロードと更新

Quick Actions ではラジアルメニュー、Intent Learning では学習コンポーネントを管理します。それぞれの画面から更新を個別に確認し、デバイスのアーキテクチャに合ったパッケージを GitHub から取得できます。Quick Actions ではラジアルメニューの ZIP からインストールすることもできます。

## 互換性

- 推奨 OS: Windows 11 x64 / ARM64。
- GitHub 18.4.30 は x64 / ARM64 の MSI とポータブル ZIP を提供します。デバイスに合うアーキテクチャを選択してください。x86 は提供しません。
- Windows 10 でも一部機能は動作する可能性がありますが、主な対象は Windows 11 です。

## ポータブルパッケージの検証

リリース前に、ポータブル展開先の必須ファイルと不要な診断ファイルを検証できます。PowerShell で次を実行してください。

```powershell
.\tools\Test-PortablePackage.ps1 -PackagePath .\publish\portable -MinimumFileCount 200 -SharedRuntimeOnly
```

この検証では必須ファイルと共有ランタイムへの依存を確認し、同梱された .NET / WinUI ランタイム、ラジアルメニュー / AI コンポーネント、PDB / ダンプ / 診断ログを拒否します。
MSI を生成せず、検証済みのポータブル Payload だけを作成する場合は、次を使用できます。

```powershell
.\installer\Build-GestureSignV2-KandoMsi.ps1 -PayloadOnly -PublishDir .\publish\portable
```

## ビルド警告の回帰防止

CI はビルドログ中の警告をファイル・行・警告コード単位で正規化し、`tools/warning-baseline.json` と比較します。既存の警告は直ちにビルドを止めませんが、新しい警告地点が追加されると CI が失敗します。ローカルでは次のように実行できます。

```powershell
dotnet build GestureSign.Daemon/GestureSign.Daemon.csproj -c Release *> daemon-build.log
dotnet build GestureSign.WinUI/GestureSign.WinUI.csproj -c Release *> winui-build.log
.\tools\Test-WarningBaseline.ps1 -LogPath daemon-build.log,winui-build.log
```

現在のローカル基線は 0 個の警告位置です。新しい警告地点が追加された場合は CI が失敗します。`-UpdateBaseline` は警告を意図的に修正した後にのみ使用してください。

## フィードバック

ジェスチャー、記録、保存、UI 表示に関する問題を報告する場合は、次の情報を含めてください。

- Windows のバージョンとディスプレイの拡大率。
- マウス、タッチパッド、タッチスクリーンのどれを使用しているかと、デバイスの型番。
- 対象アプリ名と、全画面表示かどうか。
- About ページのログ。
- 問題の箇所を示したスクリーンショット、再現手順、実際の挙動。

## クレジット

**[Pianism1108](https://github.com/Pianism1108) さんに特別な感謝を申し上げます。** Qualcomm Snapdragon 搭載の Surface Pro で ARM64 版の継続的な実機テストにご協力いただき、再現手順やログの提供、ジェスチャー入力の問題調査、修正の確認を通じて GestureSign V2 の ARM64 対応を支えてくださっています。ありがとうございます！

[Lambchop1020](https://github.com/Lambchop1020) さんには、日本語翻訳リソースの提供、UI 翻訳のリソース化、コードに直接記述された中国語テキストの指摘にご協力いただきました。心より感謝します。これらの貢献は [PR #13](https://github.com/Tomclanc/GestureSignv2/pull/13) で元のコミットと作者名を保持して統合され、18.3.7 にも引き継がれています。GestureSign V2 の日本語対応の改善にご協力いただき、ありがとうございます！詳しくは [日本語ローカライズの提案 #10](https://github.com/Tomclanc/GestureSignv2/issues/10) をご覧ください。

[TransposonY/GestureSign](https://github.com/TransposonY/GestureSign)、HighSign、MahApps.Metro、WGestures、および本プロジェクトの基礎となった各プロジェクトに感謝します。

**[Kando](https://github.com/kando-menu/kando) と作者の Simon Schneegans さんに特別な感謝を申し上げます。** オープンソースのラジアルメニューを、Quick Actions の操作設計の参考にしました。コンポーネントに含まれる上流のリソースには、元のライセンスとクレジットを保持しています。

## プロジェクトを支援

### 個人の方

GestureSign V2 が役に立ったら、WeChat Pay から任意でご支援いただけます。ご支援は日々の保守、不具合修正、実機テストに役立てます。現在の機能はすべて無料で利用できます。

<img alt="Tom の WeChat Pay 支援用 QR コード" width="360" src="docs/assets/donation-wechat.jpg" />

### 企業・ハードウェアメーカーの方

オープンソースの保守へのスポンサー支援や、Windows のタッチパッド、タッチスクリーン、マウス、ARM64 デバイスでの動作検証に使う実機の提供を歓迎します。[GitHub Issues](https://github.com/Tomclanc/GestureSignv2/issues/new?title=Sponsorship%3A%20) に企業名またはプロジェクト名、機種、希望する支援内容をお知らせください。詳細は個別にご相談します。
