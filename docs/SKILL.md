# 使用祥之歌制作 Skill

[下载 silksong-sakiko](https://github.com/Yrainy721/Silksong-Sakiko/releases/download/v4.4.1/silksong-sakiko-skill-v4.4.1.zip) · [在线阅读](../skills/silksong-sakiko/SKILL.md) · [查看源码构建方法](BUILD.md)

这是 V4.4.1 配套的制作指南和只读检查工具。旧版工具不适用于 V5.0.0 完整语音包。校验新版时请对照发布页上的 SHA256SUMS.txt。直接玩游戏只需回[首页](../README.md)下载玩家包。

## 安装

1. 解压 Skill 包，里面只有一个 `silksong-sakiko` 文件夹。
2. Windows 用户把整个文件夹放到 `%USERPROFILE%\.agents\skills\` 下，或放进项目根目录的 `.agents/skills/` 供该项目使用。已有同名版本时先备份旧版，避免两份同名技能同时加载。
3. 新开 Codex 会话，打开[祥子工程](https://github.com/Yrainy721/Silksong-Sakiko/tree/v4.4.1)。输入 `$silksong-sakiko` 并描述目标。改动角色需要源码，核对 ZIP 只需 Python 3.9+。

## 可以直接试的请求

> $silksong-sakiko 用工具时有几帧变回原角色。先区分当前播放的是主角还是工具替身，列出应该检查的文件，先别改。

> $silksong-sakiko 看这张朝右的截图，只改燧石板擦火手的前后遮挡，保留握剑角度、攻击时间和其他工具。编译后给我三条实机检查项，不启动游戏。

> $silksong-sakiko 核对这个整合包和同版 SHA256SUMS.txt，确认解压后文件位置正确。不要安装。

## 包内有什么

- `SKILL.md` 和 `agents/openai.yaml` 提供使用入口与工作流程。
- `references/actions.md` 把画面问题对应到源码。`references/tools.md` 记录念珠炮、燧石板和丰收联动的处理方法。
- `scripts/verify_package.py` 只读检查纯插件或整合包。它不会运行压缩包里的 DLL，也不会判定动作好不好看。

[阅读项目历程](STORY.md) · [查看玩家反馈复盘](EXPERIENCE.md)
