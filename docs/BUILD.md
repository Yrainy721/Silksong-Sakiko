# 从源码构建

Windows 64 位，PowerShell 7，Node.js 24，系统 .NET Framework 4.x 编译器。先按[安装说明](INSTALL.md)准备游戏与 BepInEx。以下命令在仓库根目录运行，请换成实际的游戏路径。

    npm ci --ignore-scripts
    ./build.ps1 -GameRoot "D:/SteamLibrary/steamapps/common/Hollow Knight Silksong"
    ./tools/package.ps1

输出位于 output。重打包前先移走同名 ZIP。脚本不会安装到游戏。标题生成使用 Windows 自带的 Times New Roman Bold。只改 C# 时可把 v5.0.0 玩家包中的 Sakiko.skr 放进 build/BepInEx/plugins/SakikoMotion，跳过 npm 步骤并给 build.ps1 加 -UseExistingRig。

打包脚本生成纯插件。发行整合包另将纯插件与官方 BepInEx 5.4.23.4 Windows x64 原样合并，并包含第三方许可。增强整合包另含丰收插件与说明。制作 Skill 单独提供。

## 数据流

- tools/model.cjs 读取三套 Spine 数据，tools/export.cjs 生成 work/motion.json、图集和 Sakiko.skr。SAKI0240 是沿用的动作库格式标识。插件版本为 5.0.0。
- data/clips.json 保存片段、帧名和时序，pictures.json 保存场景定位，wanderer.json 保存漫游者轨迹测量。data/crests.json 保存另七枚纹章和变体的 154 条已校准轨迹。重写 JSON 时请保留浮点负零，以便逐字节复现发布动作库。tools/capture-index.json 用于受困动作。
- runtime 计算姿势，unity 负责游戏内渲染。更换游戏版本时须重新核对游戏程序集和动画索引。1023 条映射包括变体和场景片段，不能当作人工通过数。

## V5.0.0 的资源与工具

- 编译时嵌入 Special.skl、Nocturne.sui、Mutsumi.png 和 MutsumiEmblem.png。四者依次用于留声机动作、菜单与图标、小睦、飞虫工具图标。语音播放器使用游戏自带的 Unity 音频模块及 BepInEx 5 核心中的 0Harmony.dll，不需要额外音频插件。
- 语音目录工具在 tools/voice，独立于游戏与构建。下载源码后执行 python tools/voice/catalog.py 即可生成本地页面和两张表。旧版整理工具覆盖前 89 个位置。整理台可以直接打开。
- 构建和打包均不访问玩家的 Voices 目录。发布前核对[语音位和回退条件](VOICES.md)。V5.0.0 的语音和索引随完整整合包分发。自行编译后从同版本发布包复制 BepInEx/config/SakikoMotion/Voices。个人录音、存档和日志请勿提交。
