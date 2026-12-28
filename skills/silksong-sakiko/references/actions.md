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
| 工具动作变回原角色 | unity/SceneActors.cs、SceneView.cs、runtime/CombatTools.cs | 区分主角、独立 Tool Hornet、道具与原版弹道。 |
| 擦火手被衣服遮住 | unity/Stage.cs、FlintLight.cs、ToolInk.cs | 衣服、张开的手、火光和剑分层。 |
| 移动攻击脚步静止 | runtime/GroundCuts.cs、CrestCombat.cs、CrestTransitions.cs | 下肢跟随速度与步相，剑路跟随攻击进度。 |
| 待机、风场和长椅 | runtime/IdleGestures.cs、EnvironmentMotion.cs、Bench.cs、unity/Rehearsal.cs | 平地 F10 预览只核对姿势，另查自然触发和打断。 |
| 丰收联动 | unity/HarvestLink.cs、HarvestInk.cs | 区分插件开关、装备纹章、霸体起点和真蓄满。 |
| 逐帧和角色细节 | runtime/Repertoire.cs、RehearsalTrack.cs、LivingPose.cs、unity/Rehearsal.cs | 区分原帧和细分帧，观察中断后有无残留。 |
| 存档界面与图标 | unity/ScoreMenu.cs、Insignia.cs、MainVersion.cs、Nocturne.cs | 鼠标沿存档行切换，核对选中、详情、手柄焦点一致。 |
| 小睦跟随与明暗 | unity/Mutsumi.cs、MutsumiFlight.cs | 追敌、长椅、听琴与换房分别检查。 |
| 本地语音与对答 | unity/VoiceRules.cs、VoiceHooks.cs、VoiceDuet.cs、VoicePlayback.cs | 先确认原版发声来源、姿态、冷却与中断，再检查音量。 |
| 进档、V 与锯齿环 | unity/VoiceWelcome.cs、VoiceGestures.cs、Circlet.cs | 继续已有存档才登记问候。挑衅与剧情迎战分开。锯齿环只看真实环刃。 |
| 技能、丰收和工具 | unity/VoicePhrasing.cs、VoiceEvents.cs、VoiceTravel.cs、VoiceScenes.cs | 确认释放、反击成功或强化命中，处理同帧事件与公共上限。 |
| 受击、死亡与原声 | unity/VoiceInjury.cs、VoiceGate.cs、HornetBank.cs | 受击结算后分级。检查死亡和跌落，确保音效与其他角色语音不受影响。 |
| 编号不亮或重复 | unity/VoicePanel.cs、VoiceLibrary.cs、VoiceSamples.cs | F10 重读，检查扩展名、大小、静音裁剪与组内上限。 |

## 反馈样例

漫游者，朝左，空中普攻第二刀接二段跳。剑尖在起跳首帧绕到身后。注明是否装备长钉，附前后几帧或短视频。记录哪次修改由玩家复测确认。
