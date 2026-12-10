# LunaDeskPet · 露娜喵桌宠

做了个《三角洲行动》露娜主题的 Windows 小桌宠，顺便加了几种参考 Aimlabs 的鼠标瞄准训练。平时让露娜在桌面角落发呆、侦察、射箭，想练手感的时候开一局，练完还有高分和低分的装备梗。

目前是 v0.2.4，属于个人同人小项目。没有联网功能，日常只显示文字气泡，不播放声音。

![露娜日常互动与训练结算效果](docs/images/reactions.png)

## 怎么运行

适用于 Windows 10/11（需要系统中有 .NET Framework 4.5 或更新版本的 C# 编译器）。正常运行不需要安装 Python、Unity 或 Aimlabs。

1. 下载本仓库的 ZIP（`Code → Download ZIP`），或从 [Releases](https://github.com/prongs02/LunaDeskPet/releases) 下载版本包（若已发布）。
2. 完整解压到自己有写权限的文件夹；如果之前运行过旧版，先在系统托盘退出。
3. 首次建议双击 `test.cmd`，确认编译和内置测试通过，再双击 `start.cmd`。
4. 启动后可以在屏幕右下角找到露娜；右键角色或系统托盘图标，可以调整训练、大小和显示设置。

`start.cmd` 会从源码编译生成 `LunaDeskPet.exe` 并启动。之后也可以直接运行这个 EXE。若修改源码，先退出程序，再重新运行 `start.cmd`。

![启动及训练项目菜单示意](docs/images/operation.png)

### 快捷键

| 操作 | 快捷键 |
| --- | --- |
| 显示 / 隐藏桌宠 | `Ctrl + Alt + F8` |
| 开始 / 暂停 / 继续训练；结算后返回 | `Ctrl + Alt + F9` |
| 取消训练；结算后返回 | `Ctrl + Alt + F10` |
| 暂停训练 / 退出结算 | `Esc` |
| 完全退出程序 | 右键系统托盘 → 退出 LunaDeskPet |

左键点击露娜可以互动，按住左键拖动可以改变位置。右键菜单里也可以打开安静待机、预览角色动作或重置位置。快捷键冲突时可使用托盘菜单；训练时可用 Esc。

## 露娜喵

不用一直点她，桌宠也会自己在待机、打盹、侦察、射箭、小跑、持枪等状态之间切换。台词用独立气泡显示，比如：

- 我的箭下没有秘密。
- Where are you going?（程序内为 `where are you going?`）
- I'm watching~
- 各方面看下来你都不行

![九种实际角色素材](docs/images/states.png)

训练结束会根据百分制综合得分切换装备：

| 得分 | 形态 | 台词 |
| --- | --- | --- |
| > 80 | 六头 + AW | 队友吃包不解释 / 豪到你了吗小妹妹 |
| = 80 | 开心 | Nice! |
| < 80 | 阿萨拉钢盔 + 野牛 | 我了我了卡了卡了 |

两句高分台词随机选一句。日常无音频，训练结算的语音默认关闭，可在菜单开启本地合成语音，或自行放入有权使用的 WAV（见 `voices/说明.txt`）。不是游戏原声。

## 鼠标训练

训练直接在透明桌面覆盖层上进行，不需要打开游戏。顶部会显示剩余时间、得分和命中情况；靶点有独立的存在时限，超时会换到其他位置。**左键单击才是射击；跟枪只需要移动鼠标，不需要按住左键。** 跟中时靶点从绿色变浅红，离开后恢复绿色。

![点击射击、跟枪与颜色反馈示意](docs/images/training.png)

| 模式 | 训练内容 |
| --- | --- |
| Gridshot | 三个静态目标，快速瞄准并单击 |
| Sixshot | 六个更小的静态目标，练精准度 |
| Microshot | 小距离准星微调，定期切换区域 |
| Smooth Track | 持续跟随一个平滑移动的目标 |
| Reactive Track | 跟随随机变速、变向的目标 |
| Target Switch | 在多个移动目标间切换，持续覆盖后消除 |
| Reflex | 限时瞄准并点击随机出现的目标 |

默认一局 60 秒。右键菜单可以调节时间、点击靶点大小、跟枪靶点大小、速度、时限和可见度。第一次玩跟枪觉得难的话，可以把跟枪速度设为 70%，跟枪大小设为 125%。

训练思路参考 [Aimlabs Aim Basics](https://aimlabs.com/articles/aimlabs/train-your-core-fundamentals-with-the-aimlabs-aim-basics-routine/) 和 [Horizontal Smoothness](https://aimlabs.com/articles/aimlabs/struggling-with-tracking-improve-your-horizontal-smoothness/)，也参考了 [Voltaic 入门跟枪资料](https://voltaic.gg/resources/precise-tracking?level=novice)。这是二维鼠标训练，并非 Aimlabs 原版任务、游戏内视角或官方评分。更多参数和计分方式见 [技术说明](docs/technical.md)。

## 其他说明

- 使用 C# / WinForms 和 Windows 分层窗口实现；素材是透明 PNG 和简单的状态切换，不是 Live2D 或完整逐帧动画。
- 训练期间覆盖层用于接收鼠标输入；暂停、结算退出时才恢复正常操作。特殊置顶窗口、焦点抢占等情况下无法保证绝对拦截。首次请在空白记事本或计算器上测试，确认不会点到下方应用。
- 默认不自启动，不需要管理员权限，不注入游戏，不联网。请遵守设备所在单位的软件使用规定。
- 这是开发版，尚未完成系统性的 Windows 兼容性测试。本文图片为使用实际角色 PNG 制作的操作示意，并非实机截图。

## 项目结构

```text
LunaDeskPet/
├── LunaDeskPet.cs       # 程序源码
├── assets/              # 角色素材与素材处理脚本
├── docs/                # 操作示意图、技术说明
├── voices/              # 可选结算语音的说明（没有附带音频）
├── build.cmd            # 编译
├── start.cmd            # 编译并启动
├── test.cmd             # 编译并执行内置测试
├── CHANGELOG.md         # 版本记录
└── README.md
```

## 关于素材和分享

非官方同人项目，与《三角洲行动》、Aimlabs、Voltaic 无隶属或授权合作关系。角色和装备是基于同人参考图进行的 AI 辅助漫画化绘制，台词来自项目开发时提供的文本，未逐句核对游戏原声。项目未打包游戏原声。相关角色、名称、装备设计等权利归各自权利方。详见 [素材说明](ASSETS.md)。

当前未添加开源许可证；代码公开与授予第三方修改、再分发权是不同的事。公开前请确认有权分享代码和相关素材，不要把未经许可的同人参考图、语音等重新分发。

欢迎通过 Issues 交流使用体验、训练参数建议和遇到的问题（若仓库公开）。
