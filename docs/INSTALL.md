# 祥之歌 v2.7.3 安装说明

适用 Windows 64 位，以下以 Steam 版为例。开发所用游戏版本为 1.1.33404。先退出游戏，再解压文件。

## 第一步　下载

| 文件 | 谁需要 |
| --- | --- |
| [BepInEx 5.4.23.4 官方前置（Windows x64）](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip) | 第一次装 BepInEx 的玩家 |
| [丰川祥子 v2.7.3 玩家安装包](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.7.3/Silksong-Sakiko-v2.7.3-EightCrests.zip) | 所有玩家 |

如果直链打不开，前往 [BepInEx 官方发布页](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.4)，展开 Assets，选择 **BepInEx_win_x64_5.4.23.4.zip**。请避开 x86、Patcher、Linux 和源码包。再到 [祥子发布页](https://github.com/Yrainy721/Silksong-Sakiko/releases/tag/v2.7.3) 下载 **Silksong-Sakiko-v2.7.3-EightCrests.zip**。

只玩游戏无需下载 Assets 素材包、Skill、Source code、Spine、Node.js、Stitchwork 或拉普兰德。GitHub 的绿色 Code 按钮下载的是开发工程。

## 第二步　找到游戏根目录

1. 在 Steam 库右键《空洞骑士：丝之歌》，选择「管理 → 浏览本地文件」。也可以从「属性 → 已安装文件 → 浏览」进入。
2. 找到 **Hollow Knight Silksong.exe**。同时能看到 `Hollow Knight Silksong_Data` 文件夹和 `UnityPlayer.dll` 的这一层就是根目录。不要进入 Data 文件夹。
3. 若 Windows 隐藏了扩展名，可在文件资源管理器打开「查看 → 显示 → 文件扩展名」。下文两个压缩包都先右键「全部解压」，不要直接在压缩包里运行程序。

## 第三步　安装前置

**已经用 BepInEx 5 正常加载其他插件的玩家可以跳到第四步。** 使用整合包或管理器时，先确认启动的是同一个游戏目录与配置，避免覆盖已有前置。

1. 打开解压后的前置文件夹，找到同一层的 `BepInEx` 文件夹、`winhttp.dll` 和 `doorstop_config.ini`。选中这一层的全部内容，一起复制到游戏根目录。不要把外层带版本号的文件夹一起拖进去。
2. 确认 `winhttp.dll` 与游戏 exe 并排，且存在 `BepInEx/core/BepInEx.dll`。
3. 正常启动一次游戏，到主菜单后退出。查看 `BepInEx/config/BepInEx.cfg` 和 `BepInEx/LogOutput.log`。首次启动会生成配置。看不到黑色控制台窗口也可能已正常加载。
4. 若配置和日志都没出现，先对照 [官方安装说明](https://docs.bepinex.dev/articles/user_guide/installation/index.html) 检查前置目录。前置未加载时，继续换角色包也不会生效。

## 第四步　安装祥子

1. 退出游戏。若正在用拉普兰德等会替换主角的 Mod，先通过原管理器停用。手动安装的旧角色插件请完整备份到游戏目录以外。仅把旧 DLL 改个文件夹名留在 plugins 里面，仍可能被加载。
2. 解压玩家安装包。打开其中的 `BepInEx → plugins`，复制整个 **SakikoMotion** 文件夹。
3. 粘贴到游戏目录的 `BepInEx → plugins` 下面。若前置已运行且没有 plugins，手动新建这个文件夹。也可以直接将玩家包里的 BepInEx 文件夹与根目录的同名文件夹合并。两种装法只选一种。
4. 按下图核对位置。最后两份文件必须在一起，不需要双击 DLL 或打开 SKR。

```text
Hollow Knight Silksong/
├── Hollow Knight Silksong.exe
├── Hollow Knight Silksong_Data/
├── winhttp.dll
├── doorstop_config.ini
└── BepInEx/
    ├── core/
    │   └── BepInEx.dll
    ├── config/
    │   └── BepInEx.cfg
    ├── LogOutput.log
    └── plugins/
        └── SakikoMotion/
            ├── SakikoMotion.dll
            └── Sakiko.skr
```

常见错误是多套了一层 `BepInEx/BepInEx`，或直接把 ZIP 放进 plugins。

## 第五步　确认生效

正常启动游戏。主菜单留意 SAKIKO 字样和坐在 O 上的小人。进入存档后看主角和血条头像。到长椅切换任意已获得的纹章体验白剑攻击。尚未解锁的玩家按游戏进度获得即可，模组不会解锁纹章。

找一块安静的平地，松开按键。站稳约 4.5 秒后祥子会用白剑轻点两拍，继续等到约 16.5 秒会提裙致意。走动、蓄力和剧情接管都会打断计时。

**F8** 切换角色外观。看到 HORNET 时，再按一次回到 SAKIKO。**F9** 是测试用无限丝线，默认关闭。出现 INF SILK 时再按一次关闭，已补的丝量仍会保留。

## 装了没效果怎么办

用记事本打开最近一次启动生成的 `BepInEx/LogOutput.log`，按 Ctrl+F 搜索下表关键词。

| 现象 | 怎么查 |
| --- | --- |
| 没有新日志和配置 | 检查 Steam 实际启动的目录、前置位数，以及 winhttp.dll 是否与游戏 exe 同级。已有配置也可能关闭文件日志。 |
| 有日志，找不到 `Sakiko Motion` | 按目录树检查 DLL 有没有解压、是否装到了管理器未启用的另一个目录。 |
| 找到插件但没有 `Sakiko rig ready` | 看紧邻的错误。重新下载同一版两份文件，确认 SKR 没改名、没单独放在别处。 |
| 进游戏还是原角色或重叠 | 进存档后搜 `Live player bound`。排查重复的角色插件与皮肤包。若只有特定过场出现原角色，请记录地点和前后动作。 |
| 只有部分攻击变回原角色 | 确认两份文件均来自 v2.7.3 并记录纹章与动作。预渲染影片保留原版。 |
| 换场景后插件意外失效 | 本项目使用的配置是 `BepInEx.cfg` 内 `HideManagerGameObject = true`。若已有该项且为 false，可退出游戏、备份配置后只改这一项再试。 |

仍有问题请到 [Issues](https://github.com/Yrainy721/Silksong-Sakiko/issues) 留言。附游戏和 Mod 版本、纹章、触发步骤、安装目录截图，以及插件报错前后几行。请遮挡用户名和私人路径，不需要上传存档。

## 升级、回退和卸载

退出游戏，先把整个旧 SakikoMotion 文件夹备份到游戏外，再放入新版。如需回退，移走新版，再恢复备份的完整文件夹。只卸载祥子时移走 `BepInEx/plugins/SakikoMotion` 即可，保留其他插件和共用前置。使用带校验功能的角色切换器时请通过原工具管理，手动覆盖可能使校验失效。

## 可选玩法插件 · [收割者「丰收」v0.2.9](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v2.7.3/ReaperHarvest-v0.2.9.zip)

**会改变战斗数值**，可单独使用。装备收割者后可积累碎丝、触发强化斩和三段真蓄力。第三段有霸体，首次有效受伤会额外扣一格血。只想换皮肤请跳过这个包。

- 两个包都只需 [BepInEx 5.4.23.4 Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip)。退出游戏，将所选包内的 BepInEx 文件夹合并到游戏根目录。丰收的详细玩法见包内 ReaperHarvest-README.md。
- **丰收默认开启**，仅装备收割者时生效。装好[可选配置管理器（BepInEx 5 版）](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases/download/v19.1/BepInEx.ConfigurationManager_BepInEx5_v19.1.zip)后按 **F1**，找到 Reaper Harvest → General → Enabled。
- 不装管理器也能切换。首次启动后退出游戏，打开 `BepInEx/config/local.silksong.reaperharvest.cfg`，在 `[General]` 下设 `Enabled = false` 关闭，改为 `true` 开启，保存后重启。只想关闭真蓄力就改 `[TrueCharge]` 下的 Enabled。关闭插件会清空丰收进度。
- **F8 和 F9 都不控制丰收**。切回大黄蜂后，丰收仍按自身设置生效。
