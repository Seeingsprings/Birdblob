# Bird.exe 0.6.0 验证记录 — 2026-11-27

基线94c5fdf，起始工作区干净；按确认方案分阶段本地提交，不推送。

阶段1提交3646a4c，阶段2 d0cf4ab，阶段3 fdc9d98，阶段4 339b895；最终阶段提交号和产物SHA-256见output/delivery-0.6.0.json。源码从最终HEAD归档，Web/离线/Windows均交付0.6.0，旧版本EXE保留。

- 阶段1：85/85测试、TypeScript、93图集532帧像素校验通过。新增海鸥走路/跑动/逃跑18帧脚部八邻域连接和至少一脚着地校验，定位并清掉旧站立脚轮廓碎片；腿根固定于腹部，脚掌交替。已查看左右朝向2×/3×/4×六帧接触表（output/art-review/gull-0.6.0-feet.png）。其他鸟图像和海鸥静态形象不变。
- 阶段2：88/88与类型/构建通过。新增能力拒绝无效动作/不添鸟、手动咕声不受自动叫声开关限制、旧模式保留/新增附近/批量切换及重启测试。隔离界面实测四鸟专属菜单、四项即时状态、食物过滤和附近投放、直接范围控制、批量/重启及无乌鸦提示通过。144组菜单边界（语言/大字/四角/小窗/展开收起）通过。
- 阶段3：92/92、类型/构建及隔离运行通过。验证无概率/90秒冷却/180 DIP限制、最近每种一只、乌鸦单独拾取、平局海鸥优先、忙碌/不可达/满额/中断唯一消费。发现1.2秒、胜负2.5秒保护，用户打断取消待发台词；极矮窗口顺序显示，顶部/边缘/大字双气泡不重叠。已查看实际乌鸦胜利与海鸥落败截图。隐藏释放会话与物品；原30分钟随机回归增加对共享争抢预订的严格检查。
- 阶段4：101/101、类型/构建和实际PNG校验通过；新增第19段原创WAV为0.85秒斑鸠长音，无削波，原18段声音保留。自动/手动两短一长及点按末音拖长，30/60/120 FPS声画/鼓胸保持与收回、长音预加载取消不复活、静音/隐藏/暂停/拖拽等中断通过。隔离运行实际WebAudio缓冲时长约0.18/0.18/0.85秒，已查看持续鼓胸姿态。
- 问候专项验证本地06:59→07:00、11:59→12:00、18:59→19:00、跨零点同夜、启动/重启去重、四鸟错开、互动/睡眠/隐藏等待、过期不补、气泡开关与三语言。每鸟保存最近已发早/晚日期，高水位拒绝回拨到已过日期时重复问候；不强制睡眠。v1/v2缺字段及无效日期清洗、身份/旧收藏保留通过。争抢单测固定注入下午时间，避免真实时钟问候影响确定性断言。
- 阶段5最终101/101及TypeScript通过；93图集532帧、19段声音、二值透明/调色板/脚部连接/完整飞行身体/夜鹭颈部验证通过。Web构建、单文件离线模块语法/CSP/全部图片和19段音频内嵌通过。新动作GIF由真实Engine和最终图集驱动，非窗口录屏（output/art-review/gull-0.6.0-motion.gif）。
- 最终Web、file://离线HTML、ASAR分别运行四鸟与新版互动专项：菜单/食物过滤/附近投放/驻留重启、不自动添乌鸦、双方争抢胜负及唯一消费、实际长短音和问候通过。Web/离线原有背景、大字、状态、框选截图/预览/实际PNG保存通过。收藏排序/历史数量/日期/独立预览、菜单144组、驻留/下落滑杆/跳跃专项重新运行通过，无复用旧版记录。共14份集成结果位于output/qa。
- 源码与最终ASAR真实main/preload/renderer集成通过：sandbox、透明、置顶切换、状态卡、截图取消和焦点状态。程序与便携启动器16/24/32/48/64/128/256像素夜鹭资源一致。最终Bird-0.6.0-Windows.exe为128510389字节，用专属测试存档实际启动、独立loopback renderer目标检查通过，随后仅结束该测试进程树。
- 默认Windows构建遇到工具下载网络解析失败；本地NSIS/资源包/7zip压缩档SHA-256逐项匹配已安装构建器的官方校验值。仅在构建进程设置ELECTRON_BUILDER_NSIS_DIR、ELECTRON_BUILDER_NSIS_RESOURCES_DIR、ELECTRON_BUILDER_7ZIP_PATH及压缩等级1后成功，不修改系统环境、缓存或新增运行依赖。

**原生实测范围：** 各鸟种批量真实鼠标拖拽、透明空白真实点击穿透和物理多显示器/DPI矩阵仍未完成完整实测。本轮没有用renderer事件、隔离窗口截图、ASAR集成或EXE启动检查冒充原生鼠标验收。所有界面截图只取自本项目隔离窗口，不读取其他应用或生产存档。

复核命令沿用下方历史记录，新增专项：

    cd app
    node node_modules/electron/cli.js tools/interaction-qa.cjs
    node node_modules/electron/cli.js tools/interaction-qa.cjs --packaged
    node --import tsx ../tools/build-motion-preview.cjs

离线专项在独立测试进程设置BIRD_QA_URL=file:///D:/Documents/ChatGPT/Bird/output/Bird-0.6.0-Web-Demo.html，再运行interaction-qa、four-birds-qa和browser-qa。Windows网络受限时可按上述构建器支持的环境变量指定已校验本地工具，再运行node node_modules/electron-builder/cli.js --win portable --publish never。

---

# Bird.exe 0.5.1 海鸥美术验证 — 2026-11-27

基线e8ae963。白色海鸥使用内置imagegen生成并做眼睛修订，提示词见assets/birds/new-bird-prompts.json，主图源文件source/gull-white-reference-v2.png。逻辑PNG为50×50占位、96×96画布、16色、二值透明、脚底85；白羽、眼内高光及突出黄嘴的实际像素语义校验通过。

- 85/85测试、TypeScript检查通过。93图集532帧PNG边缘/透明/调色板/飞行腹部/夜鹭颈部校验通过。
- 海鸥全套动作重新导出，肩点和灰翼羽片适配新形象，走路为有厚度的蹼状小脚。输出GIF使用真实Engine与最终图集，包含走路、跳跃、起飞、飞行、落地；跳跃最高约18 DIP，飞行110 DIP，未裁切。GIF为程序生成动作预览，不是原生游戏窗口录屏。
- Web构建、单文件离线结构/CSP/93图集/18段音频验证通过。其他三种鸟、音频及玩法代码未改变。
- Windows0.5.1便携包已生成，149个dist/electron文件和package元数据共150项逐字节一致；程序和便携启动器七尺寸夜鹭图标验证通过。旧0.5.0 EXE保留。

- 新版Web、file://单文件离线与最终ASAR四鸟专项通过：新海鸥显示、薯条叼取/逃跑/消费、斑鸠节奏及四鸟互动正常。Web/离线原有背景、状态、大字、菜单、框选截图与PNG保存回归通过；源码与最终ASAR桌面主进程/preload集成通过。
- 最终output/Bird-0.5.1-Windows.exe（128477491字节）使用独立测试存档实际启动通过，自身loopback renderer目标正常。此前自动审批服务额度阻塞已恢复，测试按正常审批执行。
- 其他三种鸟及音频共95个文件与e8ae963逐字节一致，玩法/UI源码未改。收藏专项、菜单144组及活动/下落UI采用0.5.0已通过的基线记录，没有冒充本轮重跑；本轮重新运行的测试在最终交付记录中分别列出。

本轮成果独立本地提交，不推送。源码归档output/Bird-0.5.1-source.zip从最终HEAD生成；output/delivery-0.5.1.json记录提交号、实际产物SHA-256及验证范围。早期pending归档仅为历史工作树快照。

**原生验收限制：** 各鸟种批量真实鼠标拖拽、透明空白真实点击穿透、物理多显示器和DPI组合尚未完成完整验收。上述画布事件、隔离窗口截图、ASAR集成和便携启动检查均不替代操作系统鼠标验收。截图只来自本项目隔离窗口，未读取其他应用或生产存档。

---

# Bird.exe 0.5.0 验证记录 — 2026-11-27

本轮基线41f975d，起始工作区干净。阶段1 c07f8a4、阶段2 76d4ea1、阶段3 f9b5aea、阶段4 97d607e；第五阶段提交与最终产物哈希见 output/delivery.json。各阶段单独本地提交，不推送。

- 最终85/85测试及TypeScript检查通过。旧60项随十款有限收藏规则更新重复计数断言，其余现有行为保留；新增四鸟配置/迁移、素材动作、抢薯条、节奏与有限收藏测试。
- 素材实际PNG验证93张图集532帧，96×96、二值透明、最多16个实际色（限制18色）、边缘无裁切。新鸟静态15色、脚底基线85，比例和眼睛采用用户最后确认的定稿。已查看四鸟同场、专属动作及收藏画面；乌鸦/夜鹭原图保留。18段WAV为原创合成音。
- 四鸟各自走、跳、蹲、飞、抚摸、喂食、睡觉、拖拽通过引擎测试；六鸟混合四品种30模拟分钟保持边界/任务/数量合法。原六鸟及混合活动范围两个30模拟分钟回归保留。这些是模拟时长，不是实际挂机时长。
- 薯条先到先得、同时到达海鸥优先、25%触发/全场90秒活动冷却、暂停、180 DIP参与范围、附近逃跑边界、用户指令/睡觉/已有食物优先通过。拖拽/换鸟/移除/缩放中断释放双方任务和物品；唯一消费，没有收藏/关系奖励。实际图集叼取、逃跑与消费已在Web、离线和最终ASAR验证。
- 斑鸠2–6拍输入、3秒窗口、0.7秒停手、相对间隔、极短间隔限制、新输入替换、单击正常回应通过。30/60/120 FPS声画触发同步；自动鸣叫互斥/冷却和开关、静音保留动画、拖拽/抚摸/暂停/隐藏/换鸟/移除/缩放取消通过。异步解码结束后不会复活已取消音频；实际画布点击的三拍回应对应3次WebAudio播放。
- 十种宝物像素轮廓和整数像素绘制通过；戒指/水晶/硬币/宝石可区分。未发现权重2、已发现1；集齐仍可重复拾取/展示，但不增加数量或改日期。v1/v2旧37次等历史记录、日期和原八款顺序保留，新增两款补在末尾。中断后的重复拾取、十格上限、未知占位、拖动/按钮/键盘排序、重启和独立预览无奖励通过。
- Web与file://单文件离线原有背景切换、大字、状态、菜单、反向框选、预览、实际PNG保存、失焦取消和窄屏英文通过。新四鸟头像/93图集/18段音频全部内嵌；修复了旧离线头像白名单遗漏新鸟的情况。七种食物兼容标签、六鸟/16物品满额提示、三语言大字窄屏通过。
- 原菜单144组边界检查与活动范围/下落滑杆/独立试落/跳跃UI回归通过；原临时礼物、意愿和夜鹭伸颈测试通过。
- 源码和最终ASAR实际main/preload/renderer集成通过：透明、sandbox、置顶反复切换、状态、截图取消及输入焦点清理。最终ASAR额外运行完整四鸟专项；149个dist/electron文件及package元数据共150项与当前构建一致。0.5.0便携EXE128464572字节，独立测试存档实际启动通过；启动器和程序七种尺寸夜鹭资源逐字节一致。旧0.4.0 EXE保留；本轮没有新增原生依赖或修改窗口/输入架构。

**原生实测范围：** 各鸟种批量真实鼠标拖拽、透明空白真实点击穿透、物理多显示器和DPI组合尚未完成完整验收。早期用户确认的切换窗口修复是定位验证。本轮画布事件、独立离屏截图、ASAR集成和便携启动smoke均不能替代操作系统鼠标验收。所有截图只来自本项目隔离窗口，没有读取其他应用画面或生产存档。

主要复核命令：

    cd app
    node --import tsx --test --test-reporter=tap tests/*.test.ts
    node node_modules/typescript/bin/tsc --noEmit
    node tools/build-offline.mjs
    node --experimental-vm-modules tools/check-offline.mjs
    node node_modules/electron/cli.js tools/four-birds-qa.cjs
    node node_modules/electron/cli.js tools/four-birds-qa.cjs --packaged
    node node_modules/electron/cli.js tools/browser-qa.cjs
    node node_modules/electron/cli.js tools/collection-qa.cjs
    node node_modules/electron/cli.js tools/menu-qa.cjs
    node node_modules/electron/cli.js tools/roaming-qa.cjs
    node node_modules/electron/cli.js tools/desktop-qa.cjs --packaged

离线界面测试在本地进程环境中设置 BIRD_QA_URL=file:///D:/Documents/ChatGPT/Bird/output/Bird.exe-Web-Demo.html，再运行browser-qa与four-birds-qa。测试窗口为隔离内存分区；桌面/便携测试使用output/qa专属存档。

    cd ..
    node tools/validate-game-assets.cjs
    node tools/check-exe-icons.cjs app/release/win-unpacked/Bird.exe output/Bird-0.5.0-Windows.exe
    ./tools/package-smoke.ps1

最终构建后保留原生矩阵限制；源码/Web归档与delivery.json在最后本地提交后生成，记录该HEAD与SHA-256。

---

# Bird.exe 0.4.0 验证记录 — 2026-11-26

## 0.4.0 本轮结果

起始工作区干净，基线 a6fa217。方案保存在 PLAN.md；阶段一4de11e5，阶段二ea44b96，阶段三06e5e0f，均为独立本地提交，不推送。

- 60/60测试及TypeScript通过；原45项全部保留。原六鸟30模拟分钟与新增六鸟混合活动范围30模拟分钟均通过，不是实际挂机时长。
- 菜单144组独立界面检查：四角、标准/大字、简繁英、展开/收起，以及1280×960、390×844、320×360；顶部立即显示四项状态，整体不越出屏幕。
- 每鸟范围独立、220 DIP边界、二维走动与高处拾取、拖拽/切换/移除释放、唯一收藏提交、旧v1/v2迁移、稳定位置重启恢复和缩放夹取通过。
- 固定1/120秒步长下落在30/60/120 FPS采样一致；力度/回弹极值、暂停、重拖、抚摸中断、排队指令、缩放清理通过。设置变化不改变飞行/跳跃节奏。
- UI实际操作验证两个滑杆、独立动画试落、恢复默认、预览不改变真实鸟/收藏、自由模式附近落地和附近食物拾取。
- 两鸟真实跳跃高度与位移通过；手动指令只一次，自主乌鸦至多3连跳。飞行像素增加腹部语义校验，实际50图集286帧、二值透明、最多16实际色、夜鹭颈部底部保持一致。已查看两鸟2×动作网格和实际跳跃/试落截图。
- Web及直接file://离线HTML通过背景、大字、右键、意愿卡、反向框选、预览、实际PNG下载、失焦取消、窄屏英文。收藏专项覆盖排序、重载、数量/首次日期、三语言及无乌鸦。
- 源码和最终ASAR的主进程/preload/renderer测试通过，验证透明、sandbox、置顶开关、面板、截图取消及焦点清理。最终便携EXE使用独立存档启动，只查询自身loopback目标列表；这是启动smoke，不等于原生鼠标验收。
- EXE与便携启动器七种夜鹭图标资源逐字节验证；包内文件与最终构建、归档提交、SHA-256见output/delivery.json。旧0.3.0包保留，新交付0.4.0另名，压缩等级1。

修复了恢复位置过早按初始化视口夹取、附近活动范围缩放后超距、预览坐标残留、移除目标/托盘打开面板时的旧菜单输入状态。最终像素测量发现展开翅膀超出旧30像素边距，统一调整为34逻辑像素并重建验证；无需窗口架构或原生依赖变更。

**原生验收限制：** 本轮未完成两鸟各20次真实鼠标拖拽、透明空白真实点击穿透和物理多显示器/DPI矩阵。0.3.0的用户定位性确认不能作为0.4.0完整实机验收；历史原生捕获工具曾返回非目标窗口，本轮没有继续用它读取其他应用。截图证据均来自本项目独立窗口的capturePage。

专项命令：

    cd app
    node --import tsx --test tests/*.test.ts
    node node_modules/typescript/bin/tsc --noEmit
    node node_modules/electron/cli.js tools/menu-qa.cjs
    node node_modules/electron/cli.js tools/roaming-qa.cjs
    node node_modules/electron/cli.js tools/collection-qa.cjs
    node node_modules/electron/cli.js tools/browser-qa.cjs
    node node_modules/electron/cli.js tools/desktop-qa.cjs --packaged

    cd ..
    node tools/validate-game-assets.cjs
    node tools/check-exe-icons.cjs
    ./tools/package-smoke.ps1

---

# 0.3.0 历史验证记录

## 0.3.0 本轮结果

基线为 61e357c，工作区开始时干净。方案保存在 PLAN.md；阶段一 c5cade5 修复输入，阶段二 2c611bc 接入图标，阶段三 47a41c7 加入寻宝与收藏，均为本地提交，未推送。

| 检查 | 结果 |
| --- | --- |
| 全部单元/引擎测试 | 45/45，通过；TAP 记录 output/qa/unit-tests.tap |
| TypeScript | tsc --noEmit 通过 |
| 像素素材 | 50 图集/286 帧；二值透明、最多18色、边缘与夜鹭底部验证通过；本轮未修改身体/翅膀/脖子 |
| Web 构建与界面 | Vite 通过；背景、大字、右键、意愿卡、反向框选、实际 PNG 下载、失焦取消、窄屏英文通过 |
| 单文件离线版 | 内嵌资源/CSP/语法通过；直接打开 file:// HTML，在隔离 Electron Chromium 完成上述界面和截图检查 |
| 收藏专项 | 八格、拖动/按钮/键盘排序、重载顺序、旧数量与日期、独立预览不改真实数据、简繁英和窄屏通过 |
| 桌面集成 | 源码与实际打包 ASAR 分别通过主进程/preload/renderer 检查；透明像素、sandbox、反复置顶开关、面板/截图焦点清理与飞行命令通过 |
| 图标 | ICO 七个尺寸16/24/32/48/64/128/256，与实际 EXE 资源逐字节核对；专用24/48托盘；不清理系统缓存 |
| 最终便携包 | 实际 output/Bird-0.3.0-Windows.exe 以独立存档启动，通过其独立 loopback 端点确认 Bird 页面；只属启动 smoke，完整 renderer 断言另在最终 ASAR 运行 |
| 交付一致性 | 97 项包内文件/元数据与最终源码构建一致；便携 EXE 128289248 字节；归档、提交和 SHA-256 见 delivery.json |

自主寻宝测试覆盖 300–600 秒随机区间、全体乌鸦共用时钟、关闭/隐藏/暂停/无乌鸦冻结、物品满额和忙碌延期、不堆积机会、八种等概率区间、旁边存在食物时优先预订新宝物、拖拽/切换/移除后重新拾取、唯一入账及重启无离线补发。既有六鸟30模拟分钟、喂食、抚摸、飞行、意愿、临时礼物、v1迁移和截图测试全部保留通过。

定位发现：用户明确复现“刚启动正常，切换窗口后左键失效，右键仍可用”。仅恢复 Chromium 网页输入焦点后，用户已确认“先点击/拖动→切换其他窗口→再点击/拖动”成功。保留透明窗口、软件渲染、Electron 43.8.13 和沙箱，不引入原生依赖。透明窗口显示后 floating 层级在当前环境不能保持置顶，实际对比后使用 pop-up-menu 并跳过重复设置；反复开关及面板开关均通过。图集缓存重载的 decode 等待问题也经实际重载修复验证。

**尚未完成的原生验收：** 两种鸟各20次真实系统拖拽、快速按下/屏幕边缘完整矩阵、透明空白区域真实点击穿透、物理多显示器和完整DPI组合。用户确认的定位性成功不能代替这套批量验收。全透明截图被自动审批拒绝，原因是可能包含下方私人应用；之后在已证明全不透明的自有测试幕布上，原生捕获工具仍返回非目标窗口，故停止该工具的截图/点击，不继续尝试，不把 renderer 模拟事件算成原生验收。应用自己的 capturePage 仅用于独立页面证据。

可复现本轮专项命令：

    cd app
    node --import tsx --test tests/*.test.ts
    node node_modules/typescript/bin/tsc --noEmit
    node node_modules/vite/bin/vite.js build
    node tools/build-offline.mjs
    node --experimental-vm-modules tools/check-offline.mjs
    node node_modules/electron/cli.js tools/browser-qa.cjs
    node node_modules/electron/cli.js tools/collection-qa.cjs
    node node_modules/electron/cli.js tools/desktop-qa.cjs
    node node_modules/electron/cli.js tools/desktop-qa.cjs --packaged

    cd ..
    node tools/validate-game-assets.cjs
    node tools/build-icons.cjs
    node tools/check-exe-icons.cjs

最终产物校验、源码提交与包内文件一致性见 output/delivery.json。便携包采用 ELECTRON_BUILDER_COMPRESSION_LEVEL=1；较高压缩尝试已停止，没有用未完成文件作为交付。

---

# 0.2.0 历史验证记录

## 分阶段记录

| 阶段 | 检查结果 |
| --- | --- |
| 1 基础与存档 | 类型检查、15项测试通过；保留v1备份，每鸟独立身份，独立暂停原因 |
| 2 字体与台词 | 类型检查、18项测试通过；三语言事件齐全、近期去重与延迟取消 |
| 3 动作 | 类型检查、21项测试通过；已查看两物种动作预览；50图集/258帧、粗颈固定底部 |
| 4 意愿与礼物 | 类型检查、24项测试通过；离线不变，礼物点击/过期/冷却不改变收藏 |
| 5 场景与截图 | 27项测试、Web与离线构建通过；独立Chromium页面完成实际PNG下载 |
| 6 最终回归 | 类型检查、30/30测试通过；最终页面/桌面集成通过，Windows 0.2.0打包成功；产物核对见output/delivery.json |

## 最终自动化覆盖

现有功能、v1迁移、损坏存档、写入失败、独立暂停、台词优先级和去重、夜鹭延迟取消、语言事件完整、脚步/蹲下/飞行完整链、空中指令、拖拽中断、安全曲线、意愿反馈、无离线衰减、展示礼物生命周期、反向选区、DPR裁切、气泡换行、窗口缩放时旧飞行路径取消、收藏声音恰好一次。

六只鸟运行30个模拟分钟，并持续加入食物/亮晶晶、抚摸、拖拽、动作指令和收礼操作；检查坐标、意愿范围、物品预订、事件队列和礼物数量。模拟并非30分钟真实挂机。

素材校验读取实际PNG像素，检查50张图集258帧的尺寸、色数、透明度、边缘，以及夜鹭伸颈第62行起的像素一致性。离线校验检查内联模块语法、CSP哈希、图集、声音和角色资源。

## 独立Chromium实测

使用本项目专属Electron Chromium窗口、内存会话和本地静态服务器，未读取现有Chrome页面或生产存档。通过背景切换、大字模式、实际鸟像素右键菜单、四项状态、反向框选、预览、PNG真实下载、失焦取消、390×844无横向溢出、英文界面截图。保存证据到output/qa。

视觉回归发现并修复窄屏缩放后画布沿用旧尺寸导致短暂压窄；补充ResizeObserver立即重绘。另修复空中缩放的旧轨迹、Esc拖拽清理，增加截图Tab焦点约束，移开遮挡鸟的帮助文字。

## 实际桌面主进程测试

通过真正的electron/main.cjs和preload加载bird://app，使用独立测试存档。验证renderer无require、页面/画布透明、置顶、状态卡、截图激活/取消后焦点恢复、飞行菜单。实际capturePage的透明像素多于不透明像素；结果见output/qa/desktop-results.json。

原生鼠标穿透：本轮窗口捕获工具返回不可靠画面，停止原生点击测试，没有读写其他应用，也没有将模拟renderer输入称为OS穿透实测。旧版本曾通过的结果不作为本轮重新验证。多物理显示器和完整DPI矩阵尚未实测。

现有Chrome窗口接入被自动审批拒绝，原因是它包含私人页面。之后采用独立项目测试窗口完成页面测试。未绕过审批读取私人页面。

## 可复现命令

    cd app
    npm run check
    npm test
    npm run build:offline
    node --experimental-vm-modules tools/check-offline.mjs
    node node_modules/electron/cli.js tools/browser-qa.cjs
    node node_modules/electron/cli.js tools/desktop-qa.cjs

    cd ..
    node tools/validate-game-assets.cjs

Windows工具测试需要可用的交互桌面及本地Electron。界面测试截图不代表所有浏览器和DPI组合。离线file协议尚未逐浏览器人工回归。

最终便携包采用压缩等级1，避免默认最高压缩等级在本机长时间占用资源。第一次压缩已主动取消，重新从最终构建成功打包。压缩繁忙时页面下载检查曾超时，增加等待上限后对最终构建完整重测通过。新版实际文件约122 MiB，SHA-256及包内文件一致性检查记录在delivery.json。

最终包核对通过：94项文件/元数据与最终构建一致。交付校验脚本已修正Windows ASAR路径分隔符处理；此前报错属于校验脚本定位问题，实际包内WAV和其他资源均存在。

## 气泡与振翅修订

工作区起始干净。本次仅修改气泡轮廓、伸缩颈时气泡跟随、翅膀像素源与派生图集及相关测试。气泡圆角和弧形尾巴由场景与截图共用；伸缩颈使用连续插值，消除状态入口跳位。两种鸟的振翅采用原角色色板/纹理与圆钝羽片，12个不同帧、12FPS，起飞/落地衔接并保留拖拽时脚部。

33/33测试通过（新增圆角绘制、颈部跟随连续性、振翅循环检查）；类型检查和实际PNG像素验证通过。现为50张图集286帧，二值透明、色板合规、伸颈底部保持一致。

本次隔离页面回归与PNG下载通过，已检查圆角气泡实图；发言时隐藏重叠的操作提示，避免遮挡气泡。桌面主进程测试首次置顶断言短暂失败，未更改置顶逻辑，复测通过。
本次最终 Web/离线构建、离线结构检查、隔离页面回归和 Windows 便携版重打包均通过。Git 提交仅包含本次视觉修订、派生素材和对应测试/说明。
