# Unity 渲染与游戏联动

`SakikoMotion.cs` 是 BepInEx 插件入口。主角与场景替身可能使用不同的渲染器，定位问题时先确认画面中的对象。

- **工具切换**。`SceneActors.cs` 识别 Tool Hornet，`SceneView.cs` 绘制替身并在中断时恢复原对象。
- **剑与手**。`Stage.cs` 控制前后顺序。燧石板的空手位于衣服前、剑后，`FlintLight.cs` 与 `ToolInk.cs` 处理贴着剑身的火光。
- **收割者**。`HarvestLink.cs` 读取可选丰收插件的状态，`HarvestInk.cs` 绘制联动效果。丰收的伤害、霸体和开关见[玩法说明](../docs/REAPER.md)。
- **对照与排练**。`CompareView.cs` 处理 F8 和 F9，`Rehearsal.cs` 提供 F10 动作排练。

[动作层入口](../runtime/README.md) · [玩家反馈复盘](../docs/EXPERIENCE.md)
