# Birdblob Windows 原生版

这是从 0.9.0 迁移出的独立 Windows x64 版本。在一个 Windows 进程里为每只鸟打开小型透明窗口。最多同时六只。零鸟时保留托盘，从鸟舍可以重新邀请。

从 `v0.10.0-rc.20` 升级时，如果存档里有 7–10 只鸟，启动后请选择要留下的六只。应用会在原存档旁保留一份 `birdblob-preview.v2.before-six-birds-*.json` 完整备份；退出选择不会修改存档。要回到十鸟版，先退出应用、备份当前进度，再用这份旧档替换 `birdblob-preview.v2.json`，并用 `rc.20` 打开。

正式发行版保留已验收的 `0.10.0-rc.15` EXE。归档中的 `Birdblob.NativePreview.exe` 为 117,065,962 字节，SHA-256 为 `667bb88914ab3a7dbf58843d3644ca9f8d696051135fc04e9e781827a48156ee`。其嵌入的 Git 标识来自当时的构建；之后提交了在工作区中用于该构建的源码。

## 开发记录

`0.10.0-rc.1` 包含鸟舍、状态、收藏和设置。右键前三项是喂食、摸摸和叫一声，活动范围、落脚点与其他管理入口放在分组里。鸟舍支持邀请、移除、切换鸟种、按鸟种改昵称、召回和批量设置附近活动。支持拖放和可调下落、四种鸟叫声、斑鸠节奏回声、夜鹭伸脖子、海鸥与乌鸦的薯条互动、乌鸦寻宝与送礼。收藏可以拖动、按按钮或 Alt + 左右方向键排序，还能在面板内看独立展示。意愿和温柔提醒可以分别开启，隐藏和退出时不累计离线时间。

`0.10.0-rc.2` 恢复奶油色和鼠尾草绿界面：鸟舍是带像素立绘的卡片，收藏是十格展示架，设置按声音、陪伴、外观和下落分组。圆角气泡有指向鸟头的尾巴，跟随夜鹭伸缩，在多鸟或屏幕边缘尽量避让。气泡是按需创建的独立小窗口，不接收鼠标输入。

`0.10.0-rc.4` 重做鸟舍。左侧名单选择小鸟，右侧显示像素立绘和操作；窄窗改用下拉名单。添加小鸟从同一个按钮直接选择鸟种，待收礼物显示在送礼小鸟的操作区；小黑的收藏留在鸟舍。右键与托盘使用 Windows 弹出菜单，喂食、摸摸、叫一声以及添加和移除都在右键第一级。移除前仍会确认具体的小鸟。设置使用更紧凑的字号和间距。气泡按文本加宽，保持单行；超出屏幕可用宽度时在末尾显示省略号。

`0.10.0-rc.5` 给鸟舍、收藏和右键菜单统一奶油纸、墨绿与鼠尾草绿配色，添加小鸟放在右上角主按钮。右键菜单没有静置倒计时；点击别处、选择菜单项或按 Esc 均可关闭。鸟舍显示默认昵称和专属介绍，已设置的昵称保留。乌鸦与夜鹭使用经过剪辑的实鸟录音，来源见 `assets/audio/PROVENANCE.md`。

`0.10.0-rc.6` 增加按鸟种收集的「气泡图鉴」，未听到的条目有触发提示，收齐后获得爱心。小黑的收藏扩为十六件，原有记录和排序保留；新发现不再写日期。选择「喂食 → 拿根薯条」，用左键拖动让小黑、小鸥追，松手争抢，也可以右键薯条取消。休息提醒默认开启，问候分早上 07:00–12:00、中午 12:00–14:00、晚上 19:00–24:00 三段，每段每天最多一只鸟问候。设置的「存档」可手动保存到现有档案；三种新叫声全部由项目合成。

`0.10.0-rc.7` 在右键顶部显示昵称，常用和特色动作放到第一级。鸟舍同页展开互动、活动和管理，相处指南也留在窗口内。移除单只鸟无需确认。设置继续自动保存；「重置进度」会确认清空养成并恢复小黑和夜师傅，保留设置。新鸟会介绍自己，重新打开时有一只鸟会打招呼。点图鉴中的已听台词可以在桌面重放。靠近的两只鸟（包括同种）会偶尔自动闲聊，也可以右键点名。

`0.10.0-rc.8` 取消两只鸟靠近时的自动闲聊。想听它们聊天，可以右键点名；原来的闲聊台词和图鉴进度都保留。四种鸟各新增六条陪伴台词，在日常问候、重逢、喝水提醒或空闲时轮换出现，并可在图鉴收集和重放。

`0.10.0-rc.9` 移除双鸟闲聊和手动点名入口，相关台词也从气泡图鉴下架。小鸟对玩家的问候和陪伴气泡照常轮换；原有非闲聊台词进度和已获得的爱心保留。

`0.10.0-rc.10` 应用四只鸟的新台词。新增 58 条闲置台词和夜师傅的一句起身提醒，移除它的两句旧喝水提醒，并更新问候、休息提醒和小鸥、咕咕咕的好感奖励。图鉴共 359 条，改写的台词保留已听状态，已经获得的爱心也保留。

`0.10.0-rc.11` 在「设置 → 陪伴」独立调节食物和亮晶晶的自动掉落，食物默认关闭；快速连点同一只鸟会让它往旁边躲一下。小鸟每天可以发出一次星期问候；鸟舍显示从邀请日开始计算的「陪伴第 N 天」，原有小鸟从升级当天开始记录。托盘不再提供 Electron 存档导入，现有原生进度继续自动保存。

`0.10.0-rc.12` 重做夜师傅的三声合成叫声，保留低低的「呱」声，起音更清楚，尾音轻轻收住。

`0.10.0-rc.13` 左键快速点同一只鸟，第三下会摸摸并冒爱心；继续点到第六下，它会收起爱心并跳开。拖拽和斑鸠的双击应和仍可使用。

`0.10.0-rc.14` 修复小黑发现宝物后被拖到新落脚点，原来的宝物因为超出附近活动范围而无法拾取的问题。小黑会在落地后回去捡，随后回到新落脚点的活动范围。

`0.10.0-rc.15` 四种鸟在快速连点的第三下会用摸摸气泡回应，同时冒爱心；第六下躲开时会换成各自的小抗议。气泡图鉴条目和已收集记录保留。

`0.10.0-rc.16`（First Flight Preview 2）修复了同种小鸟共享昵称的问题。现在可以在鸟舍给每只小鸟单独起名，重新打开后仍会保留各自的昵称。Windows 版和离线网页 Demo 均包含此修复。

`0.10.0-rc.17`（First Flight Preview 3）在普通 Windows 版的鸟舍加入可邀请的麻雀「栗栗」。离线网页 Demo 暂无栗栗。Windows ZIP 继续手动更新；一键更新留给正式安装版。升级前请备份存档，`rc.16` 无法读取已有栗栗的存档。详见[发行说明](../../docs/releases/v0.10.0-rc.17.md)。

### 日常问候（开发中）

小鸟自己叫或回应你时会冒出像素音符，静音也能看到。在「设置 → 声音」可以单独关闭音符。

在「设置 → 陪伴 → 节日和节气问候」可以分别勾选中国节气、中国大陆假日和西方节日。问候按电脑日期离线计算，英文界面只提供西方节日。小鸟先问候，再说一句应景的话，例如「🎄 圣诞节快乐！树顶的星星够不着。」清明保留纯文字。同一天命中的节令各说一段，放在同一个气泡里，显示后一起解锁。这一册由所有鸟共享，不影响各鸟种的爱心奖励。

五种鸟都可在「鸟舍 → 装束」里单独戴上或摘下圣诞帽。尚未邀请的鸟也能在这里试戴，并在今后被邀请时戴上。「全部戴帽」和「全部摘帽」同时更新已入住的小鸟和以后邀请的装束。勾选「西方节日」后，12 月 25 日的圣诞问候出现时，桌面上的小鸟会临时戴上帽子；气泡结束后各自恢复原来的装束。

深夜问候默认开启，从 23:00 到次日 05:00 前每晚至多一次；小鸟只在电脑已解锁、最近两分钟有人操作时问候。相伴来到第 8 天后，07:00 到 12:00 前还可能收到一条会换行的「噩梦早安」，每个早晨最多一只鸟说，每只鸟至少间隔七个当地日历日。Birdblob 不读取输入内容，也不记录电脑的操作时间。

「气泡频率」调节全群平时自己说话的节奏：关闭、偶尔（3–5 分钟）、正常（90–150 秒，默认）、经常（30–60 秒）。手动互动和定时问候仍会回应；「显示气泡」可以关闭所有气泡。

### 桌面互动（开发中）

右键小鸟选「摸摸」，鼠标移到鸟身上会变成小小的黄色手掌。轻点或按住左键，小鸟会哼一声、冒爱心，再说一句撒娇的话。按满 3 秒，或快速轻点同一只鸟三下，都会播放原来的摸摸音效。按满 3 秒后，等上一句说完，手还在鸟身上才会接一句。松手离开后，刚被摸过的那只鸟会在自己的活动范围内跟过来，最多追 6 秒，停下时只求摸一次。音效遵守应用音量和静音设置，互动台词遵守「显示气泡」。再次右键选「结束摸摸」可恢复点击和拖动，托盘也能开关这个模式。

托盘里的「静音」只关闭声音。「专注模式」把小鸟临时放在屏幕底边，暂停主动气泡、鸣叫、移动和掉落，手动互动仍可用。结束专注或重开应用后，小鸟恢复原来的活动范围和落脚点。

鸟舍把昵称、换鸟种和移除收在「管理」里。气泡图鉴默认显示已听到的台词，本次运行的新台词排在前面。「未听到」显示触发提示；切到「全部台词」后，点击台词就让桌面上的小鸟预演。预演不解锁台词、不增加亲密度，也不改问候记录。

在「设置 → 移动与下落」可开启「小鸟避开鼠标」。鼠标在鸟身旁停留半秒时，小鸟会在原来的活动范围内挪开一点；摸摸、手动互动、打开面板或专注时会暂停避让。

「小鸟避开输入光标」是另一个默认关闭的选项。它避让文字插入点，不是鼠标的工字形指针。触发后，小鸟在原来的活动范围内尽量让出约两个身宽，站稳后可能冒一句「好鸟不挡路！」。多只鸟共用 30 秒的气泡间隔；气泡没有安全位置或已关闭时只让路。仅使用前台应用报告的光标位置，不读取输入内容；无法可靠定位时，小鸟照常活动。两个选项都开且同时触发时，优先避让输入光标。

白天空闲时，小鸟会偶尔冒出「67！」并在原地扭两下：正常档间隔 8–15 分钟，偶尔档 16–30 分钟，经常档 4–8 分钟。夜师傅只有在右键选择「蟑螂」时才会冲角：它背对你斜冲，到当前屏幕的角落就停下。「附近」模式会在新落脚点附近活动；「底部」模式冲到上角后会留在那里，直到你移动它或重开应用。简体中文界面的星期四问候会变成「V我50粒小米？」。语言有简体中文和 English；旧繁体存档会改用简体中文，昵称和进度照常保留。

普通模式快速点三下会摸摸；第六下小鸟会等撒娇气泡说完，再在原地俏皮地回一句。栗栗的回跳表演可以从右键「躲猫猫」手动触发。

本地测试版可以右键托盘图标，选「预览问候」查看圣诞节、春节和「你醒啦？」。圣诞节预览也会临时戴帽。预览不改变日期、装束设置或图鉴进度。

### `v0.10.0`：First Flight

首个正式版通过 Windows x64 ZIP 和离线网页 Demo 分发。解压到新目录即可手动升级，存档沿用 `%LOCALAPPDATA%\Birdblob Native`。详见[发行说明](../../docs/releases/v0.10.0.md)。

### 安装版更新（后续版本）

Windows x64 正式安装版在「设置 → 更新」显示当前版本，可手动检查或关闭自动检查。发现新版本后，只有选择「更新并重启」才会下载和安装。现有 ZIP 用户需要手动换装一次：先退出旧版，再运行安装程序。新版继续读取 `%LOCALAPPDATA%\Birdblob Native`，无需搬动存档。

在 Windows PowerShell 7（pwsh）中使用 .NET 10 SDK 和与应用一致的 Velopack CLI 版本。从项目根目录执行本地验收：

```powershell
dotnet tool install vpk --tool-path output/toolchains/vpk --version 1.2.161
$vpk = './output/toolchains/vpk/vpk.exe'
./desktop/windows/pack-update.ps1 -Version 0.10.0 -Vpk $vpk -LocalTest
./desktop/windows/pack-update.ps1 -Version 0.10.1 -Vpk $vpk -LocalTest
./desktop/windows/test-update.ps1 -BasePackage output/updates/Birdblob.UpdateQA/0.10.0 -NextPackage output/updates/Birdblob.UpdateQA/0.10.1
```

测试包是独立应用 `Birdblob.UpdateQA`，只读本地测试源，测试脚本使用临时测试存档，报告保存在 `output/updates`。重新打包同一版本时，请用 `-OutputDirectory` 指定新的输出目录。

从准备发行的同一份干净源码构建正式安装版。将 Velopack 支持的签名配置（如 `VPK_AZURE_TRUSTED_SIGN_FILE`，或使用证书存储的 `VPK_SIGN_PARAMS`）放在发布环境中：

```powershell
./desktop/windows/pack-update.ps1 -Version 0.10.0 -Vpk $vpk
```

脚本只在本机生成文件。后续发行安装版时，用 GitHub Release 草稿上传 `assets` 中的 `Birdblob-win-x64-Setup.exe`、`releases.win-x64.json` 和对应的 `*-full.nupkg`。正式版不标记为 pre-release。不要上传 QA 包或替换已经发布的更新包。

运行自包含 Windows x64 `Birdblob.exe`，不用安装 .NET。存档沿用 `%LOCALAPPDATA%\Birdblob Native`。双击托盘图标打开鸟舍。

### 便携版更新

新版便携程序读取 `main` 上的 `updates/windows-portable-v2.json`，不查询 GitHub Releases API。检查不会下载，也不会打开浏览器；只有确认「下载并更新」后，才下载同一份供用户手动下载的便携 ZIP。校验大小、SHA256 和程序版本后，从 ZIP 中取出 `Birdblob.exe`，只替换当前可执行文件，保留它的文件名和路径，不解压覆盖其他文件。新进程未能启动时恢复旧程序；安装版继续使用 Velopack。

从正式构建生成唯一的便携 ZIP：

```powershell
./desktop/windows/publish-preview.ps1 -Version 0.10.5 -OutputDirectory output/native-local
./desktop/windows/pack-portable.ps1 -Version 0.10.5 -Published output/native-local -OutputDirectory output/portable-release
```

v0.10.4 及更早的便携用户需要手动迁移一次：从托盘退出旧版，把正式便携 ZIP 解压到新目录，运行 `Birdblob.exe`。新版会读取原存档，不需要搬迁或导入。旧发布附件及 `updates/windows-portable.json` 保持原样；不要让旧清单指向新版的 ZIP。

先上传并校验 `-portable.zip` 和 `SHA256SUMS.txt`，再用本地生成的 `windows-portable-v2.json` 更新 `main` 上的同名清单。清单记录的是这个 ZIP 的版本、字节数和 SHA256；不要让它指向草稿、预发布或尚未公开的附件。安装版不使用这个清单，README 只需列出供用户下载的便携 ZIP 和已签名的安装程序。

打包时传入 `-ReleaseNotes <更新说明文件>`，新版客户端就会在「设置 → 更新」显示本次更新内容。便携版打包也可传 `-ReleaseNotesEnglish <英文说明文件>`；两个说明随静态清单一起提供，不额外访问 API。便携清单须保持在 4096 字节以内以兼容旧客户端，较长的说明可放在 GitHub 发布页。安装版使用 Velopack 包中的 Markdown 更新说明，以纯文本显示。

可以在本机用两个 `-UpdateQa` 构建验证，不需要 GitHub 发布或访问日常存档：

```powershell
./desktop/windows/publish-preview.ps1 -UpdateQa -Version 0.10.5 -OutputDirectory output/portable-qa/base
./desktop/windows/publish-preview.ps1 -UpdateQa -Version 0.10.6 -OutputDirectory output/portable-qa/next
./desktop/windows/test-portable-update.ps1 -Base output/portable-qa/base -Next output/portable-qa/next -LockTarget
```

脚本使用仅绑定 `127.0.0.1` 的测试源，记录真实下载、程序替换、重启和失败回退。它需要 Node.js，测试结果保存在 `output/portable-upgrade-*`。

## 构建和验证

需要 Windows x64、.NET 10 SDK 和 PowerShell 7。从项目根目录执行：

```powershell
./desktop/windows/publish-preview.ps1 -OutputDirectory output/native-local
./desktop/windows/measure-preview.ps1 -Run companion-frequent -Executable output/native-local/Birdblob.exe -BirdCounts 6 -Warmup 20 -Seconds 320 -FrequentDrops
./desktop/windows/measure-full.ps1 -Run candidate-full -Executable output/native-local/Birdblob.exe -IncludeBubbleGuide
./desktop/windows/measure-preview.ps1 -Run panel-cycle -Executable output/native-local/Birdblob.exe -BirdCounts 6 -Warmup 8 -Seconds 132 -CyclePanels
```

要双击测试功能并使用独立存档，可构建本地版：

```powershell
./desktop/windows/publish-preview.ps1 -LocalTest -Version 0.10.0-dev.feather-talk -OutputDirectory output/qa/local-feather-talk
```

此 EXE 使用同目录的 `Birdblob-Test-Data/profile`，并按电脑的实际时间触发问候。正式构建不带 `BirdblobLocalPreview` 参数。

正式验收复制并固定一个 EXE，串行完成 14 轮：2 至 6 只鸟各做两次桌面长测，每轮采样 30 分钟；六只鸟分别打开设置、鸟舍、已填满的收藏和气泡图鉴，各测 10 分钟。每轮先预热 60 秒，每 2 秒取样，总计约 5 小时 54 分钟。结果汇总在 `output/qa/native-release/<Run>/summary.json`，内有各轮详细日志路径。整个应用进程树的私有驻留 P95 每轮都必须严格小于 100,000,000 字节，采样覆盖至少 95%，首样和最大间隔不得超过 6 秒。短测只验证运行和测量流程，不能替代长测。

受测鸟在桌面保持可见、照常运动，鼠标会穿过这些测试窗口，避免意外改变固定鸟群。托盘标为「内存测试」，可在此结束当前受测实例；一般启动时仍可正常操作。

诊断状态追加到 `state.ndjson`；采样器只读取最后一个完整记录。诊断暂时无法写入不会关闭预览；超过 6 秒的心跳使本轮无效。`./desktop/windows/test-preview-diagnostics.ps1` 会实际验证这两种情况。

```powershell
$qa = Join-Path $PWD 'output/qa/native-preview-self-test'
$exe = (Resolve-Path output/native-local/Birdblob.exe).Path
$test = Start-Process $exe -ArgumentList @('--self-test', ('"--diagnostics-dir=' + $qa + '"')) -Wait -PassThru
$test.ExitCode
Get-Content (Join-Path $qa 'self-test-results.json')
```

自检覆盖嵌入图集、四鸟动作、存档往返、图鉴点击重放、薯条追逐、同种鸟移除、重置确认和写入失败、初见与重逢，以及旧版闲聊记录不再展示或重放。自检目录包含窄窗、展开动作、相处指南、图鉴和 100% / 200% 缩放下的单行陪伴气泡截图。真实鼠标手感和混合 DPI 多屏仍需在交互桌面验证。视觉诊断 `--visual-check` 可组合 `--narrow-ui`、`--large-ui` 或 `--settings-section=0..4`（指定一个编号）。

输入光标实测可用 `desktop/windows/test-caret-desktop.ps1 -OutputDirectory <新目录>` 打开带唯一标记的记事本、Chrome、Edge 和 Word 测试文件。对每个测试窗口，用脚本返回的句柄和独立诊断目录启动本地 EXE：

```powershell
Start-Process $exe -ArgumentList @("--caret-smoke=$handle", ('"--diagnostics-dir=' + $qa + '"')) -WindowStyle Hidden
```

将测试窗口置于前台，点入测试文字并移开鼠标。出现 `caret-smoke-ready.json` 后只按方向键，保持窗口在前台，查看 `$qa/caret-smoke.json` 的移动、开关与焦点结果。空框可加 `--caret-smoke-stationary`，用静止的插入点测试。窗口不提供可靠坐标时测试不会通过；这个流程只写诊断目录里的存档。

`preview.2` 的 2–6 只鸟有效稳态 P95 分别是 52.4、32.1、37.2、41.8、46.5 MB，采样日志位于 `output/qa/native-preview/preview-measurement-2` 和 `preview-measurement-2-retest`。这些数字仅适用于该版二进制。新一轮自检另外覆盖原版 WAV、叫声触发、拖拽取消、斑鸠回声及夜鹭伸缩周期；不同声音设备仍需实际试听。

预览试用时重点检查：切换到其他应用后点击鸟；把鸟拖出轮廓再松手；右键关闭后立即拖动；点击透明空白是否仍能操作下方窗口；从托盘隐藏、恢复；移除最后一只并从托盘邀请；若有两台缩放比例不同的显示器，切换显示器并观察鸟的像素和可拖范围。上述动作不会访问旧版存档。

桌面食物、宝物像素图和相关台词保存在 `app` 的共享源码中。更新原始数据后在 `app` 下运行 `node --import tsx tools/export-native-items.mts`。加 `--check` 验证嵌入数据是否与来源一致。构建独立 .NET 预览时直接读取已生成的 JSON，不需要 Node。
