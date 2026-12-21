# 祥之歌 · SAKISONG

《空洞骑士：丝之歌》丰川祥子「旋律的主人」非官方角色 Mod　·　**V2.0 正式版**

**[下载玩家安装包](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.0/Silksong-Sakiko-v2.0-Wanderer.zip)　·　[下载 BepInEx 前置](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip)　·　[第一次安装？看分步教程](docs/INSTALL.md)**

![祥之歌，丰川祥子挥动白剑，剑尖牵出音符](docs/images/cover.jpg)

## 安装速查

Windows 64 位 · 游戏 1.1.33404 · BepInEx 5.4.23.4 · 推荐漫游者纹章

1. 退出游戏，Steam 库右键游戏 → 管理 → 浏览本地文件。能看到 `Hollow Knight Silksong.exe` 的那一层就是游戏根目录。
2. 第一次装前置时，把上方 **BepInEx_win_x64** 压缩包里的文件全部复制到根目录。确认 `winhttp.dll` 与游戏 exe 并排。启动一次到主菜单再退出。已装好 BepInEx 5 可以跳过。
3. 解压 **Silksong-Sakiko-v2.0-Wanderer.zip**，把里面的 BepInEx 文件夹合并到根目录。检查 `BepInEx/plugins/SakikoMotion/` 下同时有 `SakikoMotion.dll` 和 `Sakiko.skr`。
4. 停用其他主角替换插件，启动游戏。进存档后到长椅选择**漫游者**。不用安装 Stitchwork、拉普兰德或开发素材。

[完整目录树、升级卸载和日志排错](docs/INSTALL.md) · [全部发布附件](https://github.com/Yrainy721/Silksong-Sakiko/releases/tag/v2.0)

## 让白剑当一次指挥棒

平地站稳约 **4.5 秒**，祥子会闭眼点两拍，音符从剑尖升起。继续等到约 **16.5 秒**，她会提裙颔首。移动和出招可随时打断。

角色使用实时骨骼与局部手绘，保留原版输入、移动、攻击判定和伤害。包含漫游者白剑、双翼滑翔、头发裙摆、演奏、血条头像、丝线琴键和主菜单。

| 漫游者连斩 | 掌心向外的格挡 |
| --- | --- |
| ![开发期连斩慢放](docs/images/wanderer.gif) | <img src="docs/images/guard.png" width="230" alt="持剑格挡定姿"> |

封面是 AI 辅助绘制的宣传插画。表内为开发期动作预览。[标题预览](docs/images/title.png) · [血条设计](docs/images/hud.png)

**适配范围**　专属攻击集中在漫游者。其他纹章的专属攻击、预渲染影片和部分特殊镜头可能显示原角色。开发期玩家已反馈血条、淌水、二段跳等效果正常。V2.0 沿用 v0.1.32 动作库，两段待机、乘车和潜钟调整仍待玩家确认。

## 制作资料

[源码构建](docs/BUILD.md) · [项目经验与人工试玩](docs/EXPERIENCE.md) · [素材清单](assets/README.md) · [Codex Skill](skills/silksong-sakiko/SKILL.md)

本项目建议 **AI 做好，玩家实机测试**。反复让 AI 跑游戏和看回放很耗时间和 token，对手感、透视和短暂穿模的判断也可能不准确。欢迎在 [Issues](https://github.com/Yrainy721/Silksong-Sakiko/issues) 附上前后动作、纹章和短视频。
