# 骨骼导出与打包工具

完整构建请从仓库根目录按[构建指南](../docs/BUILD.md)操作。下面列出单独排查时常用的工具。

| 工具 | 做什么 |
| --- | --- |
| `model.cjs` | 读取正面、背面与基建模型 |
| `listening.cjs` | 将基建 Special 动作写入 `assets/Special.skl`，用于留声机待机 |
| `skills.cjs`、`scenes.cjs` | 匹配技能与场景动作 |
| `guard-cels.cjs`、`keyboard.cjs` | 生成格挡手型和界面素材 |
| `export.cjs` | 导出角色动作库及 `work/motion.json` |
| `package.ps1` | 将同一版本的 DLL 与动作库打成纯插件包 |

完整构建时先导出留声机，再导出角色动作库。只改 C# 时，可用同版动作库配合 `-UseExistingRig`。纯插件包不含游戏文件、BepInEx 核心或丰收。

## 本地语音

[voice](voice) 中的语音整理台负责剪辑自己的录音。更新目录脚本只读取 Haneoka 角色页的分组、角色标注和时长，生成离线 HTML 与 CSV。插件不运行这些脚本。详见[语音使用说明](../docs/VOICES.md)。
