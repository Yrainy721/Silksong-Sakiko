# 工具、图层与丰收联动

## 一个工具正常，另一个会变回大黄蜂

1. 在 `tools/skills.cjs` 核对动作名与分类。再查 `unity/SceneActors.cs` 的 BindToolBody、SceneCell。普通投掷可能沿主角路径播放，念珠炮、燧石板还要检查主角下的 `Tool Effects/Tool Hornet`。
2. 看已有日志中的 Tool Hornet bound 与 Tool Hornet active。前者只说明已找到对象，后者说明某一类片段至少接管成功一次。记录失败时的帧、贴图与片段名，不能把 62 段映射当成 62 项实测。
3. 只在替身网格成功绘制后隐藏对应原件。检查 `unity/SceneView.cs` 的 Hide、Dispose 和绘制失败路径。换图、F8、受击取消、对象池复用后都要归还自己接管的渲染器。避免隐藏整个角色树。

## 炮口火光对了，弹迹仍悬空

- `runtime/CombatTools.cs` 的 Shoot 控制肘腕，CannonPitch 解算角度。`unity/SceneActors.cs` 从原生 Rosary Cannon Point 取高度。先转到工具对象局部坐标，再按角色平面每世界单位 64 像素、Y 向下换算。扣除显示偏移，检查缩放。
- `unity/CombatProps.cs` 与 `unity/ToolInk.cs` 共用同一个炮口和后坐距离。只调火花会把炮身留在旧位置。保留弹道与判定，确认朝左时没有重复翻转。

## 正握白剑，另一只手往上擦火

- `runtime/IdleGestures.cs` 的 StudyGrip 已定义正握。调整空手时只改 `runtime/CombatTools.cs` 的 Spark 分支。先分清起手 Pt1 和擦火 Pt2。手腕、拇指、指尖和袖口一起检查。
- `unity/Stage.cs` 处理衣服 → 前臂和张开的手 → 火光 → 剑 → 握剑手的顺序。插入前先排除旧位置的重复绘制。图层编号属于本模型，移植时重新查插槽。
- `unity/FlintLight.cs` 识别原生 FlintUseEffects，`unity/ToolInk.cs` 用当帧 guard 到 tip 建立局部轴。擦火亮点从护手附近起，沿刃到尖。检查普通与毒变体。不要移动原版伤害对象或停用整个特效组件。

## 丰收联动

先确认问题在角色外观还是丰收玩法。`unity/HarvestLink.cs` 可选读取 Reaper Harvest 状态，`unity/HarvestInk.cs` 处理显示。未装、已关闭、未装备收割者时均应保留普通动作。F8 只对照外观，不能验证丰收已经关闭。按总开关和真蓄力分开对照。

单测一个问题，列出两三条能复现的操作。例「地面朝右擦火，观察指尖越过剑身时剑是否在前。朝左重试。出火时按 F8，看旧火光有无重复或消失。」让玩家确认后再记录结论。
