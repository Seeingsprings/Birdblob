# 素材与来源

Birdblob 的项目代码、自制角色像素图、动作图集、图标、背景和合成音效按根目录 MIT 许可提供。第三方依赖保留各自许可，见 THIRD-PARTY-NOTICES.md。

- 四鸟角色使用 AI 辅助生成后，经调色、像素归一化、轮廓及动作程序加工。可编辑源图、生成提示和参数保存在 assets/birds/source、assets/birds/*.json。
- 海鸥、珠颈斑鸠修订曾参考用户提供的实鸟照片来讨论体态与羽色；照片原件不包含在公开源码或游戏内，MIT 许可不涵盖这些外部照片。
- 96×96 像素动作由 tools/build-game-assets.cjs 和 assets/animation-source 的可编辑关键轮廓导出；93张图集、532帧，二值透明、每帧最多18色。
- 夜鹭程序及托盘图标源为 assets/icon-source.json 和现有夜鹭角色，tools/build-icons.cjs 导出多尺寸图标。
- 十六款亮晶晶物品、可拖动的薯条和三种栖息地由项目代码绘制。
- 19 段 WAV 都由项目离线合成，无需实鸟录音。叫声设计与生成方法见 assets/audio/PROVENANCE.md。
- 界面使用系统字体，没有打包外部字体文件。

保留历史源图用于再次编辑；游戏运行只加载生成后的角色素材。生成工具需要开发依赖 sharp，正常玩家无需安装。

Windows 麻雀素材由透明站姿 `assets/birds/sparrow.png` 和同一画布上的像素分件制作，三段叫声为离线合成。运行 `node tools/build-game-assets.cjs --windows-sparrow` 可重建原生专用的 `assets/windows/sparrow`；这个选项只生成 Windows 素材。

Windows 斑鸠幼鸟的站姿、迈步和开心动作依据 `assets/birds/source/dove-chick-reference-v1.png` 与 `assets/animation-source/dove-chick-pose-study-v1.png`；飞行的扇形翅膀依据 `assets/animation-source/dove-chick-flight-study-v1.png`。运行 `node tools/build-game-assets.cjs --windows-dove` 可重建 `assets/windows/dove`；网页继续使用 `assets/game/dove`。

Windows 的黄色手掌指针、无声「67」和夜鹭的「蟑螂」背影由 `node tools/windows-special-assets.cjs` 生成到 `assets/windows/special`。向下冲的每一帧都是向上帧的上下镜像，保留相同的可见范围；向左冲时再做左右镜像。

Windows 圣诞帽在 `assets/windows/outfits` 下。`node tools/windows-outfit-assets.cjs` 从获选设计稿中的放大单帽重建硬边像素图，三种尺寸使用同一轮廓。`christmas-hat-anchors.json` 的坐标对应动作帧里的帽檐落点；同一帧在朝左时与小鸟一起镜像。

Birdblob 0.9.0 更新两张原创角色源稿：assets/birds/source/gull-smug-v1.png 为半眯眼的长身海鸥，dove-blank-stare-v1.png 为放空眼神的珠颈斑鸠。均为项目 AI 辅助源稿，经 tools/export-new-birds.cjs 处理为有限色、透明的逻辑像素图。现实鸟类照片仅用作设计参考，不进入项目素材。

像素修订在同一导出脚本中完成：在逻辑画布上直接绘制眼睛和成片的羽色，用连贯的像素簇表现叠羽、胸腹的明暗和尾羽。海鸥和斑鸠站姿各用 14 色；保留两鸟的原透明轮廓和脚底基线，角色源稿不改动。
