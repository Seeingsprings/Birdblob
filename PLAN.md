# Birdblob 0.9.0：定稿鸟形象、鸟舍及轻量化

- 海鸥和珠颈斑鸠采用确认的形象，重新导出默认帧、缩略图及全套动作；乌鸦、夜鹭不变。
- 右键菜单固定显示鸟舍和移除当前鸟。鸟舍分可邀请和陪伴中，保留同种多只与六只上限。Windows 空鸟群从托盘恢复。
- Windows 托盘和偏好设置提供保存后重启，网页版及离线 HTML 对应保存后重新载入。偏好设置显示三语品牌标语。移除两端内置拍照。
- 保留 Electron 与原有沙箱和命中规则；Windows 使用局部画布，隐藏和空场景释放绘制缓冲。以 100 MB 为目标，按完整进程树实测，不改存档格式，也不发布远程。
- 验证顺序：像素与玩法回归 → 菜单和鸟舍 → 实际便携重启及 Web/离线重载 → Windows 内存对照与输入实测。结果记入 TEST-RESULTS.md。

实施记录：三种本地交付已生成；122 项测试、动作像素校验、最终包启动与重启回归通过。有效对照中两只、四只、六只鸟的中位内存均下降，整机应用进程树尚未达到 100 MB 目标。透明窗口对照收到用户通过反馈，原生日志未完整覆盖拖放；其他物理 DPI 和多屏未验收。

---

# Birdblob 0.8.0：稳定交互、可选需求与轻量原型

2026-11-29用户在完整方案后要求continue，进入实施。基线0d07f4d，工作区干净；保留已有历史、旧包及存档，每阶段测试/修复/记录并独立本地提交，不推送、不创建或公开远程仓库。正式名Birdblob（仅首字母B大写）。

## 最终确认方案

- 品牌：Little blobs by your side.／几颗小小的鸟团子，陪在你身边。／A cozy desktop bird companion. Windows与Web/离线HTML同步共享玩法，版本0.8.0，夜鹭图标保留。旧Windows bird-exe数据目录、内部存档键与应用标识保留；收藏、昵称、位置、设置不丢失。四鸟离线随包，首次仅乌鸦/夜鹭，其余按需启用；不做下载或补丁管理，不改美术或收藏规则。
- 输入：先复现透明窗口穿透、Chromium焦点、命中区域和指针捕获/取消的事件时序，默认关闭的诊断仅记录本应用；重点切换应用后的首次点击、快速拖动、菜单关闭、隐藏恢复。按具体原因修复，拖出轮廓仍拖动，释放/取消/失焦/隐藏/移除正确清理；保留空白穿透及用户前台焦点。无法复现时先报告证据/所缺路径，不按猜测修改架构。
- 移除：右键主菜单直接“移除这只鸟”，一击移除，可移除最后一只；删除桌面右上角Bird.exe按钮。Windows零鸟只留托盘，从托盘“小鸟们/添加小鸟”恢复；Web零鸟显示添加入口。空列表存档与首次运行区分，重启不补鸟，清理任务/预订/音频/气泡/素材引用，停无用绘制和调度；收藏及全局设置保留。
- 需求：needsEnabled全局、默认false（含旧v1/v2缺字段）。关闭时四项数值冻结保存，不参与动作权重，不显示需求条/请求/感谢，正常互动保留；开启沿用当前回归性格基准的轻意愿，不改为持续饥饿，不加离线变化、疾病、拒绝互动或惩罚。食物/亲近/探索/休息轻微影响自主行为，空闲清醒且无当前气泡/互动才表达相对较强需求。开启至少等60活动秒，全场请求间隔>=300秒，同鸟同类>=900秒；暂停隐藏不计时，不排队补发。实际吃完/有效抚摸/完成探索或休息后依据真实完成结果降低/反馈一次，中断/重复点击不刷感谢；用户帮助用感谢，自主满足用满意，关键台词和用户操作优先。四鸟简繁英文案齐全，与关心用户的careReminders独立。
- 原型：独立prototypes/windows-native，C#/.NET10、WinForms和Win32分层局部透明窗口；复用像素图集，独立数据，不读写正式档。含两鸟走跳飞/气泡/菜单/托盘/隐藏恢复/像素穿透及原生点击捕获拖拽；移动约30FPS、拖动最高60FPS、静止按变化刷新。预热1分钟后连续实测30分钟，两鸟完整应用进程树私有工作集P95<100000000字节；启动/稳态峰值与六鸟10分钟压力另报。独立采样从启动开始、单独运行，采样覆盖不足作废重测。通过只证明核心路线，不承诺完整游戏内存；正式迁移需原型数据与成本报告后另行讨论。
- 开源：MIT覆盖代码及自制素材，保留第三方许可，补素材来源、构建/使用/反馈/贡献说明及Windows CI。清理公开文件本机绝对路径、无用开发记录和不宜公开数据；保留本地Git历史，另产干净源码快照供未来新仓库首版，不改写当前历史。本轮只做本地准备。

## 阶段与进度

- [x] 基线检查与方案保存：0d07f4d，工作区干净。
- [x] 阶段1：修正快速关闭面板时原生focusable样式变更清除Chromium焦点、却被200ms重试节流挡住的问题；先变更样式并作废焦点缓存，再恢复输入。115/115、类型及桌宠20次隐藏/恢复集成通过。用户确认普通操作、关菜单立即操作、切换窗口后三项均正常；四鸟真实拖放33次（11/9/4/9），空白穿透按钮1次，默认关闭的隔离诊断已保存。完整每鸟20点击/20拖放及物理多屏矩阵仍留最终验收，未冒充全部完成。
- [x] 阶段2：Birdblob 0.8.0更名、主菜单直接移除/允许零鸟、去桌面右上角按钮、托盘添加入口及启动就绪握手完成。保留bird-exe用户目录/内部键/appId，空列表重启不补鸟、收藏设置保留、零鸟停止活动计时/无用绘制。117/117、类型、Web/实际桌面零鸟重载/添加专项和20次隐藏恢复通过。
- [x] 阶段3：默认关闭的全局轻意愿开关、数值冻结/恢复与条件权重、144条四鸟简繁英请求/感谢/自主满意接入。60秒预热、全场300秒/同鸟同类900秒请求、真实完成才结算、反馈60秒节流/20秒过期及交互/暂停清理完成。125/125、类型及实际WebAudio/需求开关/完成抚摸感谢、三语大字窄屏和144组菜单通过；需求与关心用户提醒独立。
- [x] 阶段4：独立原生原型、37854项动作/图集检查及用户真实输入确认完成；两鸟30分钟有效P95 33.94MB，六鸟10分钟有效P95 55.93MB，完整自身进程树/样本覆盖/峰值已记录。两轮无效采样保留并完整重测；迁移成本报告完成，正式运行时不迁移。独立提交。
- [x] 阶段5：125/125、类型/素材、26项Web/离线/最终ASAR/便携启动与布局检查通过；最终EXE额外20次截图/20次收藏开关，153个包内文件一致。MIT/第三方许可、CI及公开源码导出完成本地准备；空桌面释放画布，正式数据保留。用户确认最终透明四鸟点击拖拽正常，但逐鸟20/20计数日志不完整、物理多屏/DPI矩阵未全测，明确作为验收限制。独立提交后生成绑定HEAD的归档和哈希，不推送。

## 验收与风险

四鸟各>=20次真实点击和20次真实拖放，覆盖切换应用、快速操作、轮廓外/边缘、菜单开关、隐藏恢复和取消，透明空白操作下方隔离窗口。默认需求关闭、冻结/恢复、真实完成/去重/中断、自动满意与用户感谢、暂停隐藏和三语言；最后一只移除/零鸟重启/托盘添加/引用释放/旧数据保留。原113项及新增、类型、素材、Web/离线/最终Windows、喂食抚摸争抢收藏飞行截图和音效完整回归。

原生输入工具无法可靠操作时，明确记录并请求独立窗口实测；模拟事件不替代真实鼠标，物理多屏/DPI缺少环境单列。修复若需要换现有窗口架构，或原型门槛失败，先提供证据与替代方案讨论，不擅自扩大范围。SDK/构建工具缺失先补隔离环境，下载/权限阻塞如实报告。结果更新TEST-RESULTS.md，旧包保留。

---

# Bird.exe 0.7.0：安静陪伴、菜单精简与内存优化

2026-11-28用户确认实施；基线c5c2f6a，开发前工作区干净。保留Web、离线HTML及Windows；每阶段测试、修复、更新记录并独立本地提交，只提交本任务，不推送，保留旧包。

## 最终确认方案

1. 声音：走路、跑动、搬运宝物、叼薯条逃跑移除脚步音；实际蹦跳落地每次最多一声，连续跳逐次计数，拖拽中断不补播，乌鸦发现宝物的小跳同样处理。保留振翅/进食/抚摸/发现/收藏声及音量/静音。强化乌鸦短促沙哑、夜鹭低沉、海鸥鼻音上扬的三种柔和合成变体，保留斑鸠两短一长与节奏模仿。自主鸣叫独立调度：每鸟90–180秒、全场至少间隔15秒，仅清醒空闲时触发，忙碌不积攒；设置四鸟试听，右键叫一声（斑鸠沿用咕咕回应）。关闭自动叫声仍可手动叫，总静音优先。
2. 温柔提醒：careReminders独立本机设置、默认关闭。开启后全场共用可见且未暂停的30分钟计时，每次最多一条，轮换喝水/起身/放松眼睛。只用气泡，无通知/响铃/强制确认/任务。空闲清醒鸟轮换，低于问候、争抢和用户互动；忙碌最多等2分钟，过期放弃。暂停/隐藏停止计时并清理待发，重启从零、不累计离线、不补发。每鸟每类至少三条，简繁英齐全；不声称检测用户身体状态，不新增摄像头或系统活动监测。旧v1/v2缺字段默认关闭，计时不入存档。
3. 菜单：顶部昵称+最高意愿一句话，并列沿现有顺序，四项均低显示现在挺悠闲。点击展开原四条，每次打开默认折叠；保留独立详情及原意愿机制，不加负担或惩罚。分组为陪它互动、活动与驻留、更多管理；保留专属项、食物过滤、键盘、读屏、大字和边缘避让。
4. 资源与刷新：鸟种按需加载、同种共享，素材准备成功后再显示新鸟/换鸟，失败保留可用状态并重试。收藏预览独立引用乌鸦素材，无引用30秒释放。紧凑逐帧命中数据、减少临时对象/重复IPC。分离引擎计时、绘制、UI刷新、命中更新：拖拽60FPS、走跳飞30FPS，静止按动画帧/气泡/内容变化绘制；隐藏停止绘制及无用轮询，恢复重置帧时间。截图关闭释放画布，关闭收藏取消循环，移除鸟清理声音与调度记录。保留高DPI清晰度、透明整屏窗口和输入架构，不加原生依赖、不迁移框架。
5. 内存：先优化Electron，100MB为目标而非事先保证。主要指标是整个Windows应用进程树私有工作集，含主/渲染/工具和存活便携启动器；100MB=100000000字节，同时标MiB，另报工作集及私有提交/峰值，不以单进程或JS堆代替总占用。同环境前后对比；未达标报告改善幅度、主要来源与后续选项，不擅自换框架或缩减鸟数量/截图/质量。

## 阶段与进度

- [x] 阶段1：方案已保存，建立实际便携EXE独立存档/进程树测量，默认2/4/6鸟各90秒及20次截图/20次收藏开关通过。DPR2、画布2880×1800，中位私有工作集162.5/169.1/182.3MiB。隐藏循环基线由代码确认仍运行；最终补隐藏恢复专项。
- [x] 阶段2：走/跑/搬运/逃跑去脚步音，蹦跳实际落地最多一声；三鸟合成音更鲜明，斑鸠节奏保留，90–180秒/全场15秒自主调度、手动叫与四鸟试听接入。104/104及类型/素材通过；隔离界面实际WebAudio四鸟试听及静音通过，原互动音效逐字节保留。
- [x] 阶段3：108条简繁英关心台词、默认关闭共享提醒，忙碌/过期/暂停/重启规则接入；菜单一句意愿、原四条按需展开，每次重开折叠并分组。109/109及类型通过，实际音频/提醒/三语言大字窄屏和144组菜单边界通过。
- [x] 阶段4：按鸟种共享加载、失败重试与30秒无引用回收（隐藏时仍有效）、紧凑命中/位置缓存、自适应30/60FPS与静止跳帧、减少重复IPC/UI刷新接入。截图按需单层画布/取消释放，收藏关闭停止循环；112/112及类型通过，资源实际31秒回收、四鸟/截图/叫声提醒和桌宠20次隐藏恢复通过。最终内存对比留阶段5。
- [x] 阶段5：0.7.0 Web/离线/Windows完成；113/113、类型、素材、14项原回归及声音提醒/资源专项、125%网页缩放通过。最终包实际启动、默认两鸟30分钟及四/六鸟10分钟完成；中位153.0/170.8/191.7MiB，100MB未达。旧版长对照两/四鸟仅1样本作废，六鸟对照新版约高3%，不宣称总体下降。测试记录和内存报告完整，源码归档/产物哈希在最终本地提交后生成；旧包保留，不推送。

## 验收

声音：所有移动复用动作静音，实际跳跃单次落地声，中断不补播；静音/自动关/试听/加载取消、多鸟不重叠。提醒：30分钟、共享、延期/过期、暂停/隐藏/重启/语言/气泡开关。菜单：摘要与详情一致、专属项、键盘/大字/三语言/窄窗/屏幕边缘。资源：30/60/120Hz位移/长音同步，反复增删/换鸟/预览/截图无丢图错误命中或持续增长引用。

性能：最终默认两鸟实际挂机30分钟，四鸟及六鸟活动各10分钟，截图20次、菜单收藏反复开关、隐藏恢复20次；报告中位数/P95/峰值及回落。高DPI/可用显示环境单列。原生真实鼠标拖拽和透明穿透不以模拟事件替代，未完成项明确记录。

功能及资源生命周期稳定为必达条件；内存目标单列达到/未达到，未达时如实报告。

收尾（2026-11-29）：回归发现并修正提醒延迟发出后不足30分钟又发的问题，以及多鸟只在前两只轮换的问题；新增覆盖全四鸟与滚动间隔测试。原生鼠标辅助工具首拖报前台窗口无进程ID，重选时窗口已退出，未完成矩阵、不冒充通过。未更换框架或窗口架构。

---

# Bird.exe 0.6.2：珠颈斑鸠参考图调整

2026-11-28 用户要求身体与尾羽略长、珠颈更清楚、羽色接近新照片。基线c1d962c，开发前工作区干净；仅改斑鸠素材及对应动作导出，不改玩法、声音或存档。使用内置imagegen，保留旧图和旧版本。

- [x] 保存新源图和提示词；96×96、68×50轮廓、16色、1501不透明像素（旧1522）、脚底85。灰头、灰褐羽、淡粉灰胸口，黑底白色珠颈和长尾。
- [x] 适配眨眼、肩点、腿根与收脚，检查鼓胸、走路、跳跃、飞行；原101项和类型/素材校验通过。
- [x] Web、离线、最终ASAR四鸟/互动及原有菜单、收藏、驻留、截图、桌面集成共14项回归重新运行通过；Windows便携EXE隔离实际启动通过，图标核对通过。其他鸟/声音等108个二进制素材与基线一致。记录测试，单独本地提交，不推送，保留旧包；提交后源码归档和交付记录绑定最终HEAD。

---

# Bird.exe 0.6.1：海鸥参考图微调

2026-11-28 用户要求海鸥更接近新照片：身体、尾羽略长，眼睛可调整；延续上一条要求中得意、憨憨的性格。基线b656f28；本轮开始时仅有助手上一次未接入的表情候选图，无用户代码修改。候选保留在output/art-review，本轮不提交。

- [x] 使用内置imagegen，以原海鸥为编辑目标、用户照片为形态参考，保存新版源图与完整提示词。
- [x] 仅替换海鸥：较长的椭圆身体、黑白尾羽，小型金褐眼与高光；仍为96×96、脚底85、锚点48/86。按实际不透明面积控制尺寸（1362像素，旧版1361），允许尾部加宽而不拉伸身体。
- [x] 配套校准海鸥眨眼、肩部、腿根、收脚及叼薯条位置；保留其他鸟种、玩法和存档。
- [x] 原101/101、类型/构建及93图集532帧像素校验通过。检查2×/3×/4×左右朝向走路接触表、实际Engine走/跳/飞GIF及游戏内抢薯条画面；闭眼无残余虹膜，飞行/拖动保留长尾和腹部，18帧走/跑/逃跑脚部连通。其他鸟/声音等107个二进制素材与基线一致。
- [x] 0.6.1 Web、离线HTML及Windows便携版完成，14项集成结果全部重新运行通过，151项包内文件/元数据匹配，程序及启动器七尺寸夜鹭图标通过，128510334字节便携EXE实际隔离启动通过。驻留QA固定水平跳跃目标，解决原随机上界落点导致的零抬升误报，不修改游戏机制。更新测试记录；本轮单独本地提交、不推送，提交后源码归档及delivery-0.6.1.json锁定HEAD，旧包保留。

---

# Bird.exe 0.6.0：动作修复与双端互动优化

2026-11-27 用户确认实施；基线94c5fdf，开发前工作区干净。保留Web、离线HTML和Windows桌宠，共享引擎与界面，不更换透明窗口或引入原生依赖。当前阶段进入实施；每阶段测试、修复、记录并单独本地提交，仅提交本任务文件，不推送。

## 最终确认方案

- 海鸥走路第1、6帧脚部脱离身体：按腹部连接点固定腿根，脚掌交替移动/抬起，身体轻微起伏；同步修复走路、跑动、叼薯条逃跑，不改变形象、比例、调色板和站立基线。
- 右键顶部立即显示昵称/四意愿；通用喂食、抚摸、走跳蹲飞及活动范围；乌鸦放亮晶晶、海鸥放薯条、夜鹭伸脖子、斑鸠咕咕回应。右键食物仅当前鸟可吃且投放在其附近。亮晶晶不自动添鸟，无乌鸦时明确提示；次要管理项保留更多操作。
- 薯条取消25%概率和90秒冷却，每根选最近可达空闲的一鸥一鸦，不额外要求相距180 DIP。用户拖拽/抚摸/指令、睡眠和进食优先，飞行落地后再判断。先到先得、同时海鸥优先，叼走/短追逐/唯一消费；两鸟发现气泡至少1.2秒，胜者专属胜利、败者回应至少2.5秒，不被普通逃跑/进食台词覆盖，用户可打断。拖拽/移除/换鸟/缩放/隐藏中断时释放双方和物品。
- 现有珠颈斑鸠自主两短一长（约0.18/0.18/0.85秒），柔和原创合成音；2–6拍点按模仿保留、末拍拖长。鼓胸摆头同步，长音保持鼓胸再收回；静音/音量/自动叫声/取消规则保留，新输入替换旧回应，异步音频不能复活。
- 新鸟默认附近探索，拖放后驻留并在220 DIP内活动、重启恢复；旧鸟范围/位置不自动变，在小鸟们提供全部改为附近活动。保留底部和全桌面模式；Windows限当前显示器、Web限场景，不做窗口识别/栖停/跨屏寻路。
- 本地时间早安07:00–11:59，晚安19:00–次日06:59；对应时段启动或跨07/19时触发，中午下午无早安。每鸟每时段一次，重启去重、跨零点同一夜间。四鸟个性化三语言台词，夜鹭晚间开始活动、不强制睡眠；错开问候，等待互动/气泡，暂停隐藏睡眠不打断，不补已过时问候，遵循气泡开关。
- 复用争抢会话并加入可取消的气泡时序；通过鸟种能力配置统一菜单与行为权限；长短音事件及独立可注入时钟问候调度，问候标记为可选每鸟字段，兼容v1/v2。位置/范围继续原字段，收藏、昵称、意愿不重置。双鸟气泡避让覆盖顶部/边缘/大字，空间不足错开显示。

## 阶段、测试和完成条件

1. 海鸥脚步：逐帧腿脚连接，左右朝向2×/3×/4×实际动画和像素校验通过。
2. 菜单/驻留：鸟种专属项、食物过滤、无自动添鸟、旧档保留、批量切换和位置重启恢复通过。
3. 薯条/气泡：单鸟/双鸟/多鸟、距离/平局/忙碌/不可达/连续投放/中断、双方可胜、可读气泡和唯一消费通过。
4. 咕声/问候：30/60/120 FPS声画同步、长音静音/暂停/隐藏/加载中取消；06:59→07:00、11:59→12:00、18:59→19:00、零点、重启、系统时间调整通过。
5. 全量/交付：原85项及新增测试、类型/素材、三语言/大字/窄窗口/边缘菜单/气泡，旧档和缩放/显示器位置，原喂食/抚摸/收藏/礼物/飞行/截图，Web/离线/Windows0.6.0成品验证。保留旧包，源码和哈希锁定最终HEAD。

每阶段修复当阶段问题、更新进度并独立Git提交。真实鼠标批量拖拽、透明穿透及多屏DPI单独记录，不以模拟事件代替；最终结果写TEST-RESULTS.md。勿扰预设、禁入区、更多双鸟小剧场仅为后续候选，本轮不加入。

## 进度

- [x] 基线检查、确认方案保存。
- [x] 阶段1：海鸥脚步。固定腿根、移除旧脚轮廓残片，走/跑/逃跑18帧连通性与着地脚验证通过；93图集532帧、85/85测试和类型检查通过。已查看左右朝向2×/3×/4×六帧接触表，未改其他鸟或静态形象。
- [x] 阶段2：菜单与驻留。能力配置统一专属动作/权限，右键食物过滤/附近投放、直接活动范围、批量附近和新鸟默认已接入；无乌鸦亮晶晶提示且不自动添鸟。88/88、类型/构建、隔离菜单/驻留/重启专项及144组边界菜单通过。
- [x] 阶段3：争抢与气泡。取消概率/冷却/额外鸟间距离，最近一鸥一鸦参加，乌鸦独自也走完整动作链；发现/胜负最短时长、极矮窗口错开、顶部边缘避让和隐藏清理接入。92/92、类型/构建及实际双胜负界面专项通过，旧随机回归补充验证争抢共享预订。
- [x] 阶段4：声音与早晚问候。自主两短一长/模仿末音延长、0.85秒原创长音和鼓胸保持已接入；问候按本地07/12/19边界、跨零点、互动等待、错开与v1/v2可选标记保存，日期高水位防止时钟回拨重播旧日。101/101、类型/构建、素材与隔离运行通过；实际WebAudio约0.18/0.18/0.85秒及长音姿态已验证。
- [x] 阶段5：双端回归与0.6.0交付。最终101/101、类型/93图集532帧/19音频校验，Web/离线/最终ASAR四鸟及新互动专项、背景/状态/截图、收藏/菜单144组/驻留物理、源码及包内桌面集成共14份记录通过。实际0.6.0便携EXE启动、两层七尺寸夜鹭资源通过；EXE128510389字节。网络下载受限后校验缓存工具哈希并通过构建器原有环境变量指定本地NSIS/7zip，压缩等级1，未改架构或增加依赖。旧包保留；阶段五提交后源码归档和delivery-0.6.0.json锁定该HEAD。不推送，原生鼠标/多屏DPI限制单列。

---

# Bird.exe 0.5.1：参考图海鸥形象修订

2026-11-27 用户要求海鸥借鉴新参考图，羽毛更白、比例自然、嘴喙突出，补足眼睛细节并保留可动像素翅膀、蹦跳。基线e8ae963，开发前工作区干净；本轮仅修改海鸥美术/动画及相关导出、校验和交付记录。

- [x] 内置imagegen生成白色海鸥，眼睛专项修订；源图、最终提示词、归一化参数已保存。
- [x] 96×96画布，50×50占位，16色二值透明，脚底85，眼内高光和突出黄嘴保留。
- [x] 重建海鸥全部动作；调整肩部、灰色像素羽片和蹼状脚步。实际Engine驱动的走/跳/起飞/飞行/落地GIF已生成；不修改其他鸟或玩法。
- [x] 85/85、类型检查、93图集532帧及新增白羽/眼睛/嘴喙/基线语义校验通过；0.5.1 Web/离线/Windows打包完成，150项包内文件/元数据匹配，夜鹭图标资源通过。旧0.5.0 EXE保留。
- [x] 新版隔离窗口验证通过：Web、单文件离线、最终ASAR四鸟专项及Web/离线界面回归；源码与最终ASAR桌面集成通过。实际0.5.1便携EXE用独立存档启动通过。此前审批服务额度阻塞已恢复，未绕过审批。
- [x] 本轮修改独立本地Git提交，不推送；提交后从HEAD生成output/Bird-0.5.1-source.zip，最终提交号与产物哈希写入output/delivery-0.5.1.json。原生批量拖拽、透明穿透及多屏DPI矩阵仍未完成，不以本轮自动化代替。

---

# Bird.exe 0.5.0：海鸥、珠颈斑鸠与有限收藏

2026-11-27 用户确认实施。基线 `41f975d`，工作区干净；60/60测试及类型检查通过。每阶段测试、修复、记录并独立本地提交；仅提交本任务文件，不推送。

## 最终确认方案

- 新增海鸥（默认昵称小鸥）与珠颈斑鸠（默认昵称咕咕），不自动添加到旧档，保持最多六只。支持原有走、跳、蹲、飞、拖拽、抚摸、睡觉、意愿及每鸟活动范围；换鸟明确选择品种。
- 两鸟原创96×96像素素材，透明、12–18色、脚底基线85、锚点48/86，完整腹部、尾部及收脚；新增跑动叼薯条、鼓胸摆头动作。保留旧鸟造型和夜鹭图标。
- 海鸥可吃鱼/虾/虚拟薯条；乌鸦也能吃薯条，斑鸠吃新增谷粒。食物支持多鸟种。
- 薯条打断自主走动/发呆/理羽，不打断睡眠、进食、用户拖拽/抚摸/手动指令；飞行完成安全落地后判断。快速接近→叼起→范围内跑开→吃掉；无空间原地炫耀后吃掉。
- 清醒空闲、可到达薯条的乌鸦在180 DIP内时，25%概率触发双鸟小剧场，全场共享90秒活动时间冷却。最多一鸥一鸦；先到先得，同时到达海鸥优先；另一只短暂追赶和气泡回应，不反复易手，不影响关系/收藏。中断清理双方与食物，唯一消费。
- 斑鸠自主短节奏鸣叫，沿用自动叫声设置/冷却。连续2–6次点击、最长3秒，停手0.7秒后模仿间隔；限制极端间隔。单击照常回应，新输入替换旧节奏，不累积队列。鼓胸/摆头与声音同步；多鸟自动节奏不叠加；静音保留动画，暂停/隐藏/拖拽/移除/换鸟取消声音和序列。使用原创柔和合成音。
- 用户提供的20句简体专属台词完整保留，按触发事件分配，补齐繁体和英文。
- 保留旧八款标识、收藏与顺序，新增戒指/宝石共十款，统一重绘像素物品，主要四种轮廓可辨。收藏架显示已发现X/10、未知占位、排序、独立预览和首次日期。
- 每款只收藏一件；重复拾取/炫耀保留但不累加数量或修改日期。旧数量保留为历史记录；新版本停止增长。手动投放与临时礼物继续可用。
- 自主寻宝仍共用每300–600活动秒一次，无离线累积，未发现款权重2、已发现款1，集齐后继续重复互动。不新增收藏层级/稀有度/货币/每日任务/背景或原生依赖，不更换透明窗口及输入架构。

## 阶段与完成门槛

1. 配置与兼容：四鸟配置、明确换鸟、食物兼容、旧档数量/日期/顺序/意愿/位置不丢失。
2. 素材与基础互动：新鸟完整动作和实际尺寸检查，像素/基线/腹部完整校验通过。
3. 海鸥薯条：抢食、追逐、边界、用户优先、中断和唯一消费测试通过。
4. 斑鸠节奏：模仿、同步、冷却、静音、取消与多鸟并发测试通过。
5. 有限收藏与交付：十款重绘、重复不增、加权抽样、迁移/排序/预览，Web/离线/Windows 0.5.0构建与成品回归通过。

每阶段运行相关测试并修复，更新本页并创建独立Git commit。最终运行全量测试、类型检查、素材校验、界面与成品集成。测试双鸟抢同物品、满额、拖拽、移除、换鸟、暂停、重启；30/60/120 FPS节奏；旧v1/v2存档与三语言/大字/窄窗口。回归喂食、抚摸、意愿、飞行、跳跃、临时礼物、背景、截图和Windows输入。未实测原生矩阵单独记录，不用模拟代替。

## 进度

- [x] 基线检查：工作区干净，60/60及类型检查通过；方案已保存。
- [x] 阶段1：四鸟配置、多鸟种食物、明确换鸟与三语言台词已接入；64/64测试及类型检查通过。旧鸟身份、意愿、位置、收藏历史与顺序迁移/回存通过；保持六鸟上限。新鸟图集在阶段2补齐。
- [x] 阶段2：用户已确认最终海鸥/斑鸠造型。四鸟93图集532帧及18个原创合成音导出；新鸟走/跳/蹲/飞/吃/睡/抚摸/拖拽及专用跑动、叼取、鼓胸帧齐全。66/66测试、类型检查、实际PNG像素校验通过；飞行保留完整腹部/尾部、12帧振翅。已查看动作预览。旧鸟图像保留；拒绝的草图移入output归档。
- [x] 阶段3：薯条抢食/叼走/逃跑/进食及双鸟追逐完成，72/72与类型检查通过。测试先到先得/海鸥平局优先、共享90秒冷却、用户/睡眠/食物优先、暂停、拖拽/换鸟/移除/缩放中断、范围边界和16物品上限；不重复消费、不影响收藏。
- [x] 阶段4：斑鸠节奏互动完成，80/80测试及类型检查通过。验证30/60/120 FPS间隔与声画同步、最多六拍/最长三秒输入、单击回应、新输入替换、多鸟互斥、自动鸣叫开关、静音保留动画，以及暂停/隐藏/拖拽/抚摸/移除/换鸟/缩放取消；音频异步加载后也不会复活已取消的叫声。
- [x] 阶段5：十款像素宝物与有限收藏完成，85/85、类型及93图集532帧实际像素校验通过。未发现款2倍权重、重复不增、旧数量/日期/排序保留、十格整理与独立预览验证通过。Web/单文件离线/最终ASAR四鸟专项均通过；三语言、大字、窄屏、七种食物、节奏音频、薯条动作、满额提示及原有背景/状态/截图PNG保存回归通过。菜单144组、范围/物理、源码与包内桌面集成通过；实际0.5.0便携EXE独立存档启动及两层EXE七尺寸夜鹭资源验证通过。最终包128464572字节，旧0.4.0包保留。源码与Web归档、delivery.json在本阶段提交后生成锁定HEAD，不推送。
- 原生验收限制沿用并单独记录：各鸟种批量真实鼠标拖拽、透明空白穿透、物理多显示器/DPI未完成完整实测；不以renderer指针事件、离屏截图、ASAR集成或EXE启动smoke替代。

---

# Bird.exe 0.4.0：自由活动与动作手感优化

2026-11-26 用户确认实施；基线 a6fa217，工作区干净，45项测试通过。按阶段测试、修复、记录并独立提交；不推送。

## 确认方案

- 每鸟独立选择底部散步、附近探索（停留点220 DIP范围）、全桌面，与活动频率分开；当前选中显示器内，不跨屏、不识别其他窗口。
- 旧档/新增鸟默认底部。自由模式松手轻落约12 DIP，底部模式落至任务栏上方；拖动后更新停留点。保存模式和归一化稳定停留点，重启不恢复中间动作。
- 全局下落力度/落地回弹滑杆，默认中等力度/低回弹，支持独立试落和恢复默认；不甩飞。固定小步长积分，平面位置与离地高度分离。
- 右键顶部立即显示昵称和四项意愿，常用操作在下，次要操作折叠；按实测尺寸调整展开方向，限制可见范围，内部滚动、状态区可见。增加回到桌边，保留自由度。
- 食物/亮晶晶放在对应鸟附近，二维寻路、预订、释放和唯一入账复用原流程；礼物位于同一平面。
- 跳跃有预蹲、蹬地、腾空、落地和真实位移；乌鸦自主1–3连跳、夜鹭偶尔小跳；右键蹦一下只一次。跳跃/飞行不受拖拽下落力度影响。
- 飞行修复腹部/尾部截断，独立收脚，起飞/空中/落地衔接；保留造型和现有翅膀风格。
- 统一渲染/命中/气泡/拖拽/截图坐标。显示器/缩放/鸟大小变化后夹回可见区域，取消旧轨迹平稳站稳。
- BirdProfile新增每鸟范围和停留点，Settings新增下落参数；兼容v1/v2，收藏/日期/意愿不变；保留透明窗口、沙箱、焦点修复。
- 不做鼠标避让、禁入区、窗口栖停、货币或养成扩展；若需改窗口架构或引入原生依赖，暂停讨论。

## 阶段和验收

1. 菜单与状态：四角、大字、简繁英、窄窗口、更多操作无裁切。
2. 二维活动与存档：每鸟范围、位置恢复、附近投放、任务；旧档/中断/唯一入账通过。
3. 运动与素材：下落/跳跃/完整飞行身体，两鸟预览检查；30/60/120 FPS、暂停、边界和中断验证。
4. 回归交付：原45项和新增测试、类型、素材、Web/离线/Windows 0.4.0成品；旧包保留，新包另名。

原生鼠标与多显示器/DPI验收单独记录，未完成不宣称通过；每阶段仅提交本任务文件。

## 进度

- [x] 基线检查和方案保存。
- [x] 阶段1：菜单与即时状态。实测尺寸定位、紧凑四项意愿、可滚动操作/更多；类型、定位测试与144组独立界面检查通过（四角、简繁英、标准/大字、展开/收起、1280/390/320宽及360高）。既有页面/截图回归通过。
- [x] 阶段2：二维活动与兼容存档。52/52及类型检查通过；范围独立、220 DIP边界、二维走动/高处拾取、中断唯一入账、旧档和稳定点恢复通过；修复初始化视口过早夹取恢复点。活动范围与收藏专项UI通过。回到桌边后更新附近活动中心，保留自由度。
- [x] 阶段3：下落、跳跃与飞行素材。60/60、类型和50图集286帧像素验证通过；补充腹部语义校验。30/60/120 FPS固定步长一致，力度/回弹两端、暂停、中断、排队指令通过；两鸟跳跃真实位移/高度，重力设置不影响跳/飞。六鸟混合范围30模拟分钟通过。已查看两鸟2×网格动作预览和实际场景/独立试落截图，滑杆/恢复默认/独立预览不动真实鸟验证通过。
- [x] 阶段4：自动回归与本地交付。最终60/60、类型、素材、Web/离线、菜单144组、活动/下落和收藏UI、源码/最终ASAR桌面集成通过；实际0.4.0便携EXE独立存档启动通过。97项包内文件/元数据与最终构建一致，最终EXE128299040字节。新增34逻辑像素边距避免宽翼裁切；清理移除目标/托盘操作后的菜单状态。归档和delivery.json在最终提交后重新生成锁定HEAD，不推送。
- [ ] 原生完整验收保留：两鸟各20次真实拖拽、空白点击穿透、物理多显示器/DPI矩阵；没有用模拟事件、独立窗口截图或启动smoke替代原生验收。

---

# Bird.exe 0.3.0：Windows 拖拽修复、夜鹭图标与收藏玩法

用户于 2026-11-26 确认实施。基线 61e357c，开始时 Git 工作区干净。仅本地开发与提交，不推送远程。

## 已确认目标与边界

- 修复 Windows 真实鼠标拖拽；保持点击、摸摸模式、右键菜单的区别，松手后落回任务栏上方。
- 拖动离开鸟轮廓仍继续；取消、失焦、隐藏、移除后清理拖拽并恢复鼠标穿透。面板关闭或恢复后仍能拖动。
- 软件、窗口和托盘图标改为现有缩颈圆团子夜鹭；分别适配小尺寸，验证实际 EXE。
- 小黑自主寻宝默认开启，可关闭；每 300–600 秒活动时间一次，所有乌鸦共用计时器。
- 隐藏、暂停、无乌鸦时不累计；重新启动不补发离线发现。到期等清醒、在地面且空闲的乌鸦，忙碌延期，不堆积机会。
- 附近出现微光宝物，复用发现→走近→叼起→炫耀→收藏；八种宝物等概率，允许重复，自动收纳并保留首次发现时间。
- 每次发现后重抽间隔；中断复用物品释放/重新拾取，不重复入账；保留手动投放。
- 收藏界面八格展示架，未知占位；已发现宝物可拖动和用按钮/键盘排序，本机保存。
- 点击查看数量、首次日期和描述，在独立预览区观看小黑展示；不改变真实鸟位置、不生成图片、不消耗收藏或增加奖励。
- 无乌鸦仍可整理查看，展示提示添加乌鸦。新增文字覆盖简/繁/英，声音遵循静音。
- 不改造其他界面，不新增捕鱼、窗口栖停、货币、每日任务，不修改身体、翅膀和夜鹭脖子素材。

## 技术实现与兼容

- 先记录真实按下、捕获、穿透、焦点和释放并复现根因，再修正 Electron 主进程、受限桥接和 React 指针生命周期。保留透明窗口架构、sandbox、contextIsolation。
- 新增独立活动时间寻宝调度模块，复用现有预订、拾取和唯一收藏提交。
- 抽出收藏组件，独立预览不参与引擎任务、意愿或奖励。
- 存储新增自主寻宝开关及展示顺序；旧 v1/v2 默认兼容，清理无效/重复顺序并补齐八种宝物。
- 更新可复现图标生成流程、图标源和打包配置；版本 0.3.0。
- 回归喂食、抚摸、意愿、礼物、背景、截图、收藏和手动亮晶晶。

## 阶段与完成门槛

1. Windows 拖拽：找到具体触发原因，清理测试及真实系统鼠标拖拽通过。
2. 夜鹭图标：多尺寸素材、托盘、运行窗口与实际打包 EXE 检查通过。
3. 寻宝/收藏：调度、入账、中断、存档、排序、独立展示和三语言界面通过。
4. 完整回归/交付：Web、离线、Windows 成品通过，更新测试记录。

每阶段修复问题、运行相关测试、更新本节进度、创建独立 commit。只暂存本次文件，保留其他修改，不推送。

## 验收与风险处置

- 两种鸟各至少 20 次真实鼠标提起/移动/释放；快速按下、拖出轮廓、边缘、面板、失焦、取消；透明空白点击穿透到隔离测试窗口。
- 测试可用缩放/显示器，明确未实测组合；渲染器模拟不能代替原生鼠标验收。
- 可控随机数验证 300–600 秒、暂停、无乌鸦、多鸟共享、忙碌延期、物品满额及中断/移除/切换后不重复入账。
- 收藏重启排序、旧计数/首次日期、无奖励预览、大字、三语言、窄窗口。
- 运行全部测试、类型检查、素材验证和各版本构建，直接验证最终 Windows 包。
- 无法复现先与用户核对实际包及操作路径，不猜测修改；若需更换窗口架构或新增原生依赖，暂停讨论。不清理系统图标缓存。

## 0.3.0 开发进度

- [x] 基线检查：工作区干净；33 项测试及类型检查通过（规划阶段）。
- [x] 阶段 1实现：恢复 Chromium 输入焦点，统一指针会话；用户确认切换窗口后成功。原生 20×2 批量/穿透验收尚未完成，见下方限制。
- [x] 阶段 2：夜鹭图标；16/24/32/48/64/128/256 ICO 与专用 24/48 托盘 PNG 已生成，实际 win-unpacked/Bird.exe 七种资源逐字节核对通过。系统缓存显示未强制清理。
- [x] 阶段 3：自主寻宝、兼容存档、八格排序及独立展示；45/45 测试、类型检查、收藏专项与既有界面集成通过。
- [x] 阶段 4 实现及自动回归：45/45、类型/素材/Web/离线/收藏/源码桌面/最终 ASAR 集成通过，0.3.0 便携包实际启动检查通过；97 项包内文件/元数据与最终构建一致。
- [ ] 原生完整验收仍待补充：两种鸟各20次、真实空白穿透及物理多显示器/DPI矩阵。工具限制已记录，不以自动回归替代。

### 2026-11-26 定位记录

- 已建立独立原生输入测试窗口/存档与事件日志；正式拖拽处理尚未改动。
- 用户确认：旧 0.2.0 左键点击/拖拽失败、右键可用；不透明测试底色下成功；恢复全透明后失败。
- 全透明日志出现 pointerup/按住移动却没有 pointerdown，命中遮罩已切为接收输入。不能归因为单纯轮询延迟。
- 命中时允许获得焦点、增加 1/255 alpha 底层，两种独立测试均被用户确认未解决；试验未进入生产代码。
- 透明全屏截图被自动审批拒绝（可能包含下方私人应用）。后续只对逐像素证明全不透明的测试遮布截图；透明测试只记录应用事件与用户反馈。
- 后续用户缩小触发条件：0.2.0 刚启动可操作，切换其他窗口后失效。恢复 WebContents 输入焦点的独立测试已由用户确认成功；不需要更换软/硬件渲染、运行时或窗口架构。
- 等待反馈期间已准备独立夜鹭图标源/导出、多尺寸 PNG/ICO，以及自主寻宝、收藏排序、独立预览、兼容存储。新增玩法相关 6 项测试与基线共 39/39 通过，类型检查通过。界面、EXE 资源与交付未验收，不标记阶段完成。
- 指针会话清理已接入 App：窗口级释放兜底、捕获失败兜底、取消/隐藏/失焦/移除及模式切换清理。输入层 4 项专项测试与类型检查通过，既有隔离界面回归通过。
- 主进程仅恢复网页输入焦点，不调用系统窗口 focus 来处理鸟的鼠标交互；切换、隐藏、重载后重新应用穿透状态。
- 原生工具即使在像素验证完全不透明的测试幕布上也返回了非目标窗口画面，已停止使用它继续截图/点击。每种鸟 20 次与真实空白穿透不能据此标记通过；保留为最终验收限制。
- 当前准备逐阶段独立提交；没有发布或推送，没有将测试包冒充全部验收通过的成品。
- 阶段 2 验证：图标生成检查和实际 EXE 资源检查通过；输入专项 5/5 通过。发现并复现透明窗口显示后 floating 层级无法保持置顶，改用受支持的 pop-up-menu 层级，避免重复写入并在焦点属性变更后应用；真实主进程集成的置顶反复开关、状态面板、截图取消与焦点清理通过。保留透明窗口及原运行时，无新增依赖。
- 阶段 3 验证：共用活动时钟、关闭/暂停/无乌鸦冻结、满额与忙碌延期、中断重新拾取、八种等概率区间和唯一入账通过；新增宝物优先复用原拾取流程，避免旁边食物抢走寻宝目标。旧数量/日期与 v1/v2 兼容保留。排序支持拖动、按钮、Alt+左右，重载保持；展示仅计算独立姿态。简/繁/英、大字与 390px 窄屏检查通过，并复核独立应用截图。
- 收藏重载检查发现 Electron 缓存图集的 image.decode() 可持续等待；改为先注册 onload/onerror、加载完成后 canvas 解码读取，实际重载验证通过。未改变任何角色或动作素材。
- 阶段 4：最终 Web 与 file:// 单文件离线界面均通过实际 PNG 保存；最终 ASAR 独立存档集成通过。实际 portable EXE 使用专属 --user-data-dir 启动，仅查询该新进程 loopback 调试目标列表以确认 Bird 页面，随后结束自身进程树；这是启动 smoke，不是原生拖拽验收。NSIS 不可靠地转发子进程 stdout，启动探针改查独立端点；页面标题按实际 Bird.exe 标题匹配。
- Windows 0.3.0 便携包 128289248 字节，压缩等级1；最终 EXE 与程序 EXE 的七尺寸夜鹭资源均通过。output 中保留旧0.2.0包，新包另名，不覆盖用户存档。源码/网页归档和 delivery.json 在最终本地提交后重新生成以锁定提交及哈希；不推送。

---

# Bird.exe 0.2.0 历史确认方案与进度

Confirmed by the user on 2026-11-26. Work remains local; no public deployment is included.

## Approved product decisions

- Improve readable typography: 16px body/bubbles, 14–16px controls, useful secondary text >=12px; standard/large UI independent of bird scale.
- Use the user's crow/night-heron dialogue libraries; contextual events, three-line recent history, priority, cancelable heron response delays, matching food/time, all three languages.
- Clearly animated alternating feet, crouch/stand, anticipation, spread wings, flight, landing; preserve 96x96 logical sprites, limited palettes, binary alpha, thick heron neck and fixed neck-animation base.
- Both species act autonomously and expose Walk / Crouch / Fly commands. Airborne ground commands land first; sleeping birds wake first; drag cancels tasks and releases reservations.
- Four lightweight intentions (food, closeness, exploration, rest), species preferences, independent horizontal indicators, mild idle-weight effects. No chores, refusal, health/death, offline decay or punishment. Save each bird's state with stable identity; preserve species-shared nicknames.
- Three visual habitats: current simple scene, wetland, woodland. No terrain navigation, perch physics, species restrictions or automatic habitat switching. Separate habitat from UI palette. Desktop stays transparent.
- Replace sprite/card export with a frozen game-scene rectangle screenshot: drag/reverse drag, adjust/reselect, optional bubbles, preview, PNG, Escape cancellation. Include birds/items/effects/background, exclude controls. Desktop captures only app content with transparent empty space, never other apps.
- Crow display gift: after showoff, 15% chance, 180 active-second cooldown, one scene gift, expires after 60 active seconds. Click acknowledges; never subtract/add collection or reward. Clean on owner removal/switch.

## Architecture and files

Retain React/TypeScript/Vite + Canvas + sandboxed Electron. Engine owns transitions; manifest owns animation playback metadata. Extract only modules needed by these features.

Modify core/types.ts, core/engine.ts, characters/config.ts; add core/motion.ts and core/motivation.ts. Expand dialogue/index.ts, language files; add dialogue/controller.ts. Modify animation/renderer.ts; add scene/config.ts, renderer.ts and bubbleLayout.ts; add capture/snapshot.ts. Modify ui/App.tsx, style.css, Icon.tsx; add components for status, context menu, habitat picker and capture overlay. Modify storage/store.ts; add migrations.ts. Adjust desktop bridge only if required for interaction. Add editable animation-source and habitat assets; modify generation/copy/offline scripts and validation. Add focused tests and update README/TEST-RESULTS.

## Compatibility and risks

Preserve collection counts/first dates, six-bird limit, preferences, food species, input behavior, night-heron neck chains, audio controls, mouse passthrough, offline packaging. Migrate v1 without overwriting its backup. Temporary gifts never enter collectible-item logic. Use shared scene/bubble layout for screenshot consistency; account for DPR and clipping. Restore input/pause on every capture exit. Dynamic sprite bounds prevent wing/head clipping. Frame preview is a visual quality gate; valid state tests alone do not prove good animation. New source frames must not be overwritten by export scripts.

## Stages and acceptance

1. Foundation: typed data/events, stable bird profiles, v1 migration, independent pause reasons. Existing 12 tests and new migration/pause tests pass.
2. UI/dialogue: larger accessible controls, three-language event libraries, contextual/history/priority/delay rules. Typecheck and dialogue tests pass; responsive review.
3. Motion: editable pixel keyframes and previews; crouch/takeoff/fly/landing/feet; commands, safe paths and interruptions. Motion/asset tests and visual review pass.
4. Intentions/gifts: status card, per-bird snapshots, mild behavior weights, temporary gift interaction. Persistence, no-offline-decay and no-duplicate-collection tests pass.
5. Habitats/capture: shared scene render, wetland/woodland, rectangle selection/adjustment/bubbles/preview/PNG. Geometry and pause/input restoration tests; real browser verification.
6. Regression/delivery: full tests, typecheck, Web/offline builds, Windows rebuild and practical checks, source/build version correspondence and documentation.

After EVERY stage: run relevant checks, fix issues, update progress below, create an independent Git commit. Pause for major technical decisions, unsolved blockers or scope changes. Ordinary implementation details are delegated to the assistant.

## Test matrix

Retain original tests; cover motion completion/interruption, food/dialogue conditions and canceled delays, legal intention ranges and offline invariance, temporary gift lifecycle, migration corruption/write failure, six birds, neck-base pixel identity, palette/alpha/edge checks, screenshot reverse drag/DPR/bubbles/control exclusion/cleanup, language and large text at 390x844, desktop transparency/passthrough. Run six birds for 30 simulated minutes with deterministic varied input; explicitly distinguish simulation from real desktop/manual tests. Physical multi-monitor/DPI and subjective art quality need practical review.

## Progress

- Baseline: 12/12 tests and TypeScript check passed during analysis. Clean tracked working tree; baseline commit 1975b70.
- [x] Stage 1 — foundation: v2 migration preserves v1 backup, stable per-bird profiles and independent pause reasons. Typecheck passed; 15/15 tests passed (original 12 plus migration/pause coverage).
- [x] Stage 2 — UI/dialogue: standard/large typography independent of sprites; contextual CN/TW/EN banks, recent history, priority and cancelable heron delays. Typecheck passed; 18/18 tests passed. Browser layout review is scheduled with final integration.
- [x] Stage 3 — motion: editable species wing outlines, distinct feet/crouch/flight/landing; safe curved flight and manual/autonomous commands. Reviewed motion contact sheets; 50 sheets / 258 frames, <=16 colors, binary alpha, neck base locked. Typecheck and 21 tests passed.
- [x] Stage 4 — intentions/gifts: per-bird status card, mild intention weights, active-time snapshots, click-once temporary gifts with cooldown/expiry and owner cleanup. Typecheck passed; 24/24 tests passed, including offline invariance and unchanged collection.
- [x] Stage 5 — habitats/capture: shared pixel scenes/bubble layout, visual wetland/woodland, frozen reverse-drag/move/corner-adjust/preview/PNG capture with optional bubbles and cleanup. 27/27 tests; Web/offline build and offline structure passed. Isolated Electron Chromium integration passed: habitat, large UI, real sprite menu, status card, reverse selection, PNG download, blur cleanup, 390px layout and English capture. Evidence in output/qa. Existing private Chrome was not accessed after review rejection.
- [x] Stage 6 — regression/delivery: TypeScript and all 30 tests passed; six birds ran 30 simulated minutes. Actual PNG pixel validation, Web/offline builds, offline structure, final isolated Chromium and real main/preload integration passed. Fixed resize redraw/path cleanup, focus trapping and duplicate collection sound. Windows 0.2.0 portable built with compression level 1; packaged-file verification and commit-based source archive are recorded in output/delivery.json. Native OS passthrough recheck was stopped because the capture tool returned an unreliable target image; physical multi-monitor/DPI and file-protocol browser matrix remain explicitly unverified.

## Commit milestones

- Plan: 482751e
- Stage 1: aa8747a
- Stage 2: 0fb0642
- Stage 3: 10a7c6f
- Stage 4: 74e57d6
- Stage 5: fa75f1a
- Stage 6: final regression/delivery commit (git log; archive uses this HEAD).

Final artifact verification: 94 packaged files/metadata matched the final build; Windows ASAR lookup uses native path separators. Verification script correction is committed separately after Stage 6. Final source ZIP is generated directly from the final Git HEAD.
