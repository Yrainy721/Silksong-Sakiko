# 祥之歌 · SAKISONG

《空洞骑士：丝之歌》丰川祥子「旋律的主人」非官方角色 Mod　·　**v2.10.4**

白剑随八枚纹章切换动作和剑光。首次安装请从下面的整合包中选一个，两个都含 BepInEx 5.4.23.4。

| 下载 | 适合谁 |
| --- | --- |
| **[祥子 + 收割者增强「丰收」](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/Sakiko-v2.10.4-ReaperHarvest-v0.2.14-Windows-x64-Full.zip)** | 想体验碎丝、三段真蓄力与终结斩。**会改变收割者伤害** |
| [祥子标准整合包](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/Sakiko-v2.10.4-Windows-x64-Full.zip) | 想换角色、保留原版战斗数值 |
| [祥子纯插件](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/Silksong-Sakiko-v2.10.4-EightCrests.zip) | 已装 BepInEx 5，或只升级祥子 |

增强包内的丰收 v0.2.14 默认开启，**在长椅装备收割者纹章后生效**。丝线栏下会出现六段充能槽。切回大黄蜂不会关闭丰收。[查看玩法与关闭方法](docs/REAPER.md) · [安装排错](docs/INSTALL.md)

| 还想做什么 | 去哪里 |
| --- | --- |
| 已装祥子，只想补装丰收 | [丰收 v0.2.14 独立包](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/ReaperHarvest-v0.2.14.zip) · [玩法、开关和代价](docs/REAPER.md) |
| 看从拉普兰德到祥子的制作过程 | [项目历程](docs/STORY.md) · [动作问题复盘](docs/EXPERIENCE.md) |
| 用 Codex 继续制作或移植角色 | [下载 Skill](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/silksong-sakiko-skill-v2.10.4.zip) · [使用方法](docs/SKILL.md) · [源码构建](docs/BUILD.md) |
| 查找旧版本和校验值 | [所有版本](https://github.com/Yrainy721/Silksong-Sakiko/releases) · [本版 SHA-256](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.10.4/SHA256SUMS.txt) |

## 第一次安装

1. 退出游戏。在 Steam 库右键《丝之歌》，选「管理 → 浏览本地文件」。找到 `Hollow Knight Silksong.exe`。
2. **第一次装 Mod**，把整合包里的文件直接解压到这一层。`winhttp.dll` 要和游戏 exe 并排。整合包已含 BepInEx 5.4.23.4，无需安装器，也不用再下载前置。
3. 从 Steam 启动游戏。若没有变化，先检查是否多套了一层压缩包同名目录。

**已经装过 BepInEx 5 或使用管理器**，请选纯插件包。退出游戏，将旧 `SakikoMotion` 目录移出游戏备份，再将包内 `BepInEx` 合并到根目录。停用其他主角替换插件。如需增强，另装上面的丰收独立包。

进入存档，在安全的平地站稳后按 **F10 → 5**，可以直接看祥子坐下听留声机。移动即可打断，游戏不会暂停。

| 按键 | 用途 |
| --- | --- |
| F8 | 祥子和原版大黄蜂之间切换，只切外观 |
| F9 | 练习用无限丝线，默认关闭。开启时显示 INF SILK，回主菜单或重启后关闭，已补的丝仍保留 |
| F10 | 开关动作排练。点击或按主键盘 1–6 看待机、7–9 看迎战，0 停止 |
| F1 | 另装[配置管理器](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases/download/v19.1/BepInEx.ConfigurationManager_BepInEx5_v19.1.zip)后，可在 Reaper Harvest → General → Enabled 开关丰收。F8 和 F9 均不控制它 |

## 从 v2.7.3 到 v2.10.4

- **战斗工具**接入独立的工具角色，匹配 62 段动作。念珠炮的炮口跟随发射高度。燧石板正握白剑，另一只手从下向上擦火，手在衣服前、白剑后，火光沿剑锋展开。
- **角色表现**加入战后待机、残血表情、视线跟随、风场与长椅细节。调整灵丝风暴和符文之怒的特效，以及苍白之爪、丝刃冲刺的起落衔接。
- **纹章**补上建筑师与 Seafarer 的专属攻击特效。漫游者、猎手、收割者、野兽、萨满、女巫、建筑师和 Seafarer 都有对应的白剑动作与特效。
- **可选联动**装上丰收后，祥子会显示碎丝晶片、小祥头像充能槽、霸体金扣和绯红终结斩。只装祥子不会改变收割者数值。

[素材来源与权利说明](assets/README.md)

预渲染影片保留原角色，少数特殊镜头可能出现原角色。本次玩家确认了燧石板修改，工具片段数是映射统计，其他场景仍欢迎[反馈](https://github.com/Yrainy721/Silksong-Sakiko/issues)。请附版本、纹章、前一个动作和触发方式，有几秒短视频更好。
