# 祥之歌 · SAKISONG

《空洞骑士：丝之歌》丰川祥子「旋律的主人」非官方角色 Mod　·　**v2.7.3 八纹章版**

**[下载玩家安装包](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.7.3/Silksong-Sakiko-v2.7.3-EightCrests.zip)　·　[下载 BepInEx 前置](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip)　·　[第一次安装？看分步教程](docs/INSTALL.md)**

![祥之歌，丰川祥子挥动白剑，剑尖牵出音符](docs/images/cover.jpg)

## v2.7.3 更新

- 八枚纹章移动普攻时延续走跑步伐，连击和换向时保持步伐节奏。
- 女巫和萨满重调两段普攻剑路、连招和命中特效，上劈抬头、下劈低头。野兽普通与狂暴状态也加入上劈抬头。
- 新增符文之怒和苍白之爪特效。符文之怒用白剑指挥符文依次爆发。

| 适配范围 | 内容 |
| --- | --- |
| 白剑动作 | 漫游者、猎手、收割者、野兽、萨满、建筑师、女巫、DLC 纹章 Seafarer |
| 纹章专属攻击特效 | 漫游者、猎手、收割者、野兽、女巫、萨满 |
| 丝技能特效 | 丝线风暴、丝之矛、十字绣、丝刃冲刺、符文之怒、苍白之爪 |

**F8** 在祥子和原版大黄蜂之间切换。**F9** 开关无限丝线，默认关闭，开启时显示 **INF SILK**。回主菜单或重启后关闭。已补的丝量会保留，正常游玩建议保持关闭。

## 可选玩法插件 · [收割者「丰收」v0.2.9](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.7.3/ReaperHarvest-v0.2.9.zip)

**会改变战斗数值**，可单独使用。装备收割者后可积累碎丝、触发强化斩和三段真蓄力。第三段有霸体，首次有效受伤会额外扣一格血。只想换皮肤请跳过这个包。

- 两个包都只需 [BepInEx 5.4.23.4 Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip)。退出游戏，将所选包内的 BepInEx 文件夹合并到游戏根目录。丰收的详细玩法见包内 ReaperHarvest-README.md。
- **丰收默认开启**，仅装备收割者时生效。装好[可选配置管理器（BepInEx 5 版）](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases/download/v19.1/BepInEx.ConfigurationManager_BepInEx5_v19.1.zip)后按 **F1**，找到 Reaper Harvest → General → Enabled。
- 不装管理器也能切换。首次启动后退出游戏，打开 `BepInEx/config/local.silksong.reaperharvest.cfg`，在 `[General]` 下设 `Enabled = false` 关闭，改为 `true` 开启，保存后重启。只想关闭真蓄力就改 `[TrueCharge]` 下的 Enabled。关闭插件会清空丰收进度。
- **F8 和 F9 都不控制丰收**。切回大黄蜂后，丰收仍按自身设置生效。

## 祥子安装速查

Windows 64 位 · 游戏 1.1.33404 · BepInEx 5.4.23.4 · 支持八枚纹章

1. 退出游戏，Steam 库右键游戏 → 管理 → 浏览本地文件。能看到 `Hollow Knight Silksong.exe` 的那一层就是游戏根目录。
2. 第一次装前置时，把上方 **BepInEx_win_x64** 压缩包里的文件全部复制到根目录。确认 `winhttp.dll` 与游戏 exe 并排。启动一次到主菜单再退出。已装好 BepInEx 5 可以跳过。
3. 解压 **Silksong-Sakiko-v2.7.3-EightCrests.zip**，把里面的 BepInEx 文件夹合并到根目录。检查 `BepInEx/plugins/SakikoMotion/` 下同时有 `SakikoMotion.dll` 和 `Sakiko.skr`。
4. 停用其他主角替换插件，启动游戏。进存档后可在长椅切换已获得的纹章。不用安装 Stitchwork、拉普兰德或开发素材。

[完整目录树、升级卸载和日志排错](docs/INSTALL.md) · [全部发布附件](https://github.com/Yrainy721/Silksong-Sakiko/releases/tag/v2.7.3)

## 让白剑当一次指挥棒

平地站稳约 **4.5 秒**，祥子会闭眼点两拍，音符从剑尖升起。继续等到约 **16.5 秒**，她会提裙颔首。移动和出招可随时打断。

角色使用实时骨骼与局部手绘，保留原版输入、移动、攻击判定和伤害。包含八纹章白剑动作、双翼滑翔、头发裙摆、演奏、血条头像、丝线琴键和主菜单。

| 漫游者连斩 | 掌心向外的格挡 |
| --- | --- |
| ![开发期连斩慢放](docs/images/wanderer.gif) | <img src="docs/images/guard.png" width="230" alt="持剑格挡定姿"> |

封面是 AI 辅助绘制的宣传插画。表内为开发期动作预览。[标题预览](docs/images/title.png) · [血条设计](docs/images/hud.png)

预渲染影片保留原角色，个别特殊镜头可能出现原角色。

## 制作资料

[源码构建](docs/BUILD.md) · [项目经验与人工试玩](docs/EXPERIENCE.md) · [素材清单](assets/README.md) · [Codex Skill](skills/silksong-sakiko/SKILL.md)

本项目建议 **AI 做好，玩家实机测试**。反复让 AI 跑游戏和看回放很耗时间和 token，对手感、透视和短暂穿模的判断也可能不准确。欢迎在 [Issues](https://github.com/Yrainy721/Silksong-Sakiko/issues) 附上前后动作、纹章和短视频。
