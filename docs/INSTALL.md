# 祥之歌 V5.0.0 安装说明

[下载完整语音整合包 · Windows x64](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v5.0.0/Sakiko-v5.0.0-Voice-ReaperHarvest-Windows-x64-Full.zip) · [发布页](https://github.com/Yrainy721/Silksong-Sakiko/releases/tag/v5.0.0) · [BepInEx 5.4.23.4 官方前置](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.4/BepInEx_win_x64_5.4.23.4.zip)

整合包已经包含前置。在发布页的 Assets 中下载名字以 Full.zip 结尾的文件。绿色 Code 按钮和 Source code 提供开发工程，里面没有配音。

**首次安装**　退出游戏，在 Steam 库右键《丝之歌》，选择「管理 → 浏览本地文件」。将压缩包内容解压到 `Hollow Knight Silksong.exe` 所在目录。确认 `winhttp.dll` 与游戏程序同级。

**已有 BepInEx 5**　先把旧的祥子插件和个人语音移到游戏外备份。只合并包内的 `BepInEx/plugins` 与 `BepInEx/config/SakikoMotion/Voices`，保留自己的前置和配置。使用管理器时请认准当前启用的游戏配置目录。

**收割者增强「丰收」默认开启**，会改变收割者的战斗数值。只想用祥子和语音，安装时跳过 `BepInEx/plugins/ReaperHarvest`。如果之前装过，退出游戏后将该文件夹移出游戏目录即可。

## 确认目录

解压软件如默认创建一个与 ZIP 同名的子目录，请取消该选项。下面列出关键文件，其他前置文件保留原样。

```text
Hollow Knight Silksong.exe
winhttp.dll
doorstop_config.ini
BepInEx/
├── core/BepInEx.dll
├── config/SakikoMotion/Voices/
│   ├── A1.wav 等 120 个文件
│   └── Story/
│       ├── index.tsv
│       └── 740 个 WAV 文件
└── plugins/
    ├── SakikoMotion/
    │   ├── SakikoMotion.dll
    │   └── Sakiko.skr
    └── ReaperHarvest/ReaperHarvest.dll
```

## 确认生效

正常启动游戏。主菜单查看 SAKISONG v5.0.0。进入存档后看主角和血条头像。到长椅切换任意已获得的纹章体验白剑攻击。尚未解锁的玩家按游戏进度获得即可，模组不会解锁纹章。

在安全平地站稳，按 **F10** 开关动作排练。选择分类后按 1–9 播放当前页片段，按 0 停止。游戏不会暂停。

**F10 → 语音** 应载入 120 条常规语音。剧情配音按需读取，不计入面板总数。常规语音正常、对话无声时，检查 Story 文件夹与「场景语音」音量。参见[语音说明](VOICES.md)。

**F8** 切换角色，切回原版会停止本地语音，已识别的原主角人声仍静音。看到 HORNET 时，再按一次回到 SAKIKO。**F9** 是测试用无限丝线，默认关闭。出现 INF SILK 时再按一次关闭，已补的丝量仍会保留。

## 装了没效果怎么办

用记事本打开最近一次启动生成的 `BepInEx/LogOutput.log`，按 Ctrl+F 搜索下表关键词。

| 现象 | 怎么查 |
| --- | --- |
| 没有新日志和配置 | 检查 Steam 实际启动的目录、前置位数，以及 winhttp.dll 是否与游戏 exe 同级。已有配置也可能关闭文件日志。 |
| 有日志，找不到 `Sakiko Motion` | 按目录树检查 DLL 有没有解压、是否装到了管理器未启用的另一个目录。 |
| 找到插件但没有 `Sakiko rig ready` | 看紧邻的错误。重新下载同一版两份文件，确认 SKR 没改名、没单独放在别处。 |
| 进游戏还是原角色或重叠 | 进存档后搜 `Live player bound`。排查重复的角色插件与皮肤包。若只有特定过场出现原角色，请记录地点和前后动作。 |
| 只有部分攻击变回原角色 | 确认两份文件均来自 v5.0.0 并记录纹章与动作。预渲染影片保留原版。 |
| 换场景后插件意外失效 | 本项目使用的配置是 `BepInEx.cfg` 内 `HideManagerGameObject = true`。若已有该项且为 false，可退出游戏、备份配置后只改这一项再试。 |

仍有问题请到 [Issues](https://github.com/Yrainy721/Silksong-Sakiko/issues) 留言。附游戏和 Mod 版本、纹章、触发步骤、安装目录截图，以及插件报错前后几行。请遮挡用户名和私人路径，不需要上传存档。

## 升级、回退和卸载

退出游戏，先把整个旧 SakikoMotion 文件夹备份到游戏外，再放入新版。如需回退，移走新版，再恢复备份的完整文件夹。只卸载祥子时移走 `BepInEx/plugins/SakikoMotion` 即可，保留其他插件和共用前置。使用带校验功能的角色切换器时请通过原工具管理，手动覆盖可能使校验失效。

如需一并移除语音，将 `BepInEx/config/SakikoMotion/Voices` 移到游戏外。丰收可独立卸载。保留其他模组和共用的 BepInEx 目录。

## 可选 · 收割者增强

[丰收 v0.2.14](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v4.4.1/ReaperHarvest-v0.2.14.zip) 会改变战斗数值。增强包已包含它，无需重复安装。已装标准版的玩家可以单独补装。详见[安装、关闭、碎丝与真蓄力](REAPER.md)。F8 切换外观不会关闭丰收。
