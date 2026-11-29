# 社区客制化

可以分享一套手势、某个软件的动作配置、Kando 环形菜单，或者自己写的脚本。也欢迎用 Issue 交流玩法，方便其他用户找到、试用和改进。

| 内容 | 文件 | 在哪里导入或导出 |
| --- | --- | --- |
| 手势轨迹 | `.gest` | 「手势 → 导入／导出手势文件」 |
| 动作与应用匹配规则 | `.gsa` | 「忽略 → 忽略列表」底部的「导入／导出」也处理动作配置 |
| Kando 环形菜单 | `.json` | 安装环形菜单组件后，在「快捷操作」的菜单编辑器中导入或导出 |
| 脚本 | `.ps1`、`.cmd`、`.bat`、`.py`、`.ahk` | 「运行命令 → 选择脚本」，按说明安装所需解释器。 [脚本说明](SCRIPTS.md) |

如果动作绑定了自己画的手势，两种文件一起分享，使用时先导入手势，再导入动作。动作和环形菜单导出会包含整个列表，分享前请检查内容，去掉无关条目、个人路径和密钥。导入前备份现有配置，并检查动作或菜单里要执行的命令。

[分享配置或玩法](https://github.com/Tomclanc/GestureSignv2/issues/new?template=community-customization.yml) · [浏览社区分享](https://github.com/Tomclanc/GestureSignv2/issues?q=is%3Aissue+%22%5B%E7%A4%BE%E5%8C%BA%E5%88%86%E4%BA%AB%5D%22+in%3Atitle)

## Community customization

Share gesture strokes (`.gest`), application actions (`.gsa`), Kando menus (`.json`), or scripts. Use **Gestures → Import/Export Gesture File** for strokes, **Ignored → Ignored List → Import/Export** for the action file, and the **Quick Actions** editor for menu files after installing the radial-menu component. For scripts, see [Script extensions](SCRIPTS.md#script-extensions).

If an action uses a custom gesture, share both files and import the gestures first. Action and radial-menu exports include the whole list. Review the files and remove unrelated entries, local paths, and credentials before sharing. Back up your current configuration and review any commands before using a community setup.

[Share a setup](https://github.com/Tomclanc/GestureSignv2/issues/new?template=community-customization.yml)
