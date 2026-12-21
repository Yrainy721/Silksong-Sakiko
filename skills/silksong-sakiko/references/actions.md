# 从画面定位动作

| 反馈 | 先读 | 判断依据 |
| --- | --- | --- |
| 晃动、起步滑行 | runtime/Locomotion.cs、Balance.cs、Inertia.cs | 定位支撑脚，跟随髋部调整腰和胸。换向沿用同一只承重脚。 |
| 刀光和剑尖不同步 | unity/Wanderer.cs、tools/wanderer-cuts.cjs、runtime/DirectedCut.cs | 第一刀是 SlashAlt，第二刀是 Slash。跑打人物 18 帧每秒，刀光 25 帧每秒。比较同一时刻的实际帧，注意高低两种方向。 |
| 手腕扭转或穿模 | runtime/Solve.cs、Posture.cs、GuardCel.cs、unity/Stage.cs | 持剑手沿肩肘腕检查连通，提裙手核对指尖和布边。原图缺掌心时分层补画，避免翻转整条手臂。 |
| 空中整圈旋转 | tools/skills.cjs、tools/export.cjs、runtime/HighLeap.cs | Fast Travel Leap 与 Hop To Somersault 走 Launch。只针对乘车改映射，保留主动翻身。 |
| 待机抢动作 | runtime/Cadenza.cs、unity/SakikoMotion.cs | 由可操控的主角计时，待机片段循环不能重置计时。离开时清除残留音符与闭眼。 |
| 过场变回原角色 | unity/SceneActors.cs、SceneView.cs | 分清主角、场景替身和视频。只隐藏已匹配且替换成功的对象。 |
| 血格只在失血时变化 | unity/Keyboard.cs | 满血时也要观察子节点显示状态。 |
| 修改角色模型 | tools/model.cjs、tools/export.cjs、runtime/Rig.cs | 先核对 Spine 版本、骨骼名、插槽编号、图集与绑定，分开检查正面、背面和基建。 |

## 反馈样例

漫游者，朝左，空中普攻第二刀接二段跳。剑尖在起跳首帧绕到身后。注明是否装备长钉，附前后几帧或短视频。记录哪次修改由玩家复测确认。
