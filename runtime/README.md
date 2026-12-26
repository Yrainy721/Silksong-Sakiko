# 角色动作与骨骼解算

`Motion.cs` 接收当前动作和帧内进度。查某一帧的姿势时，先从对应动作文件入手，再看 `Posture.cs` 与 `Solve.cs` 如何放置肩、肘、腕、裙摆和武器。

| 想调整的部分 | 入口 |
| --- | --- |
| 步态、起跳与转向 | `Locomotion.cs`、`JumpMotion.cs`、`Inertia.cs` |
| 八纹章的挥砍、连击和收招 | `CrestCombat.cs`、`BladeFlow.cs`、`CrestTransitions.cs` |
| 丝技能和战斗工具 | `SilkSkills.cs`、`CombatTools.cs` |
| 待机、风场、休息 | `IdleGestures.cs`、`EnvironmentMotion.cs`、`Bench.cs` |

角色平面以向前为 X 正方向、向下为 Y 正方向。遇到剑路正确但手被衣服挡住的情况，先看 [Unity 绘制顺序](../unity/README.md)，避免为了调整遮挡改动关节。
