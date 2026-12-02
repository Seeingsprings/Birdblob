# Birdblob

**Little blobs by your side.**

小小鸟团子，陪在你身边。

*A cozy desktop bird companion.*

一款温暖治愈的鸟儿桌宠。默认乌鸦与夜鹭，另有薯条大盗海鸥、咕咕复读机珠颈斑鸠，可在应用内离线添加。没有账号、每日任务、离线消耗或惩罚。

## 使用

[下载 Windows x64 发行版](https://github.com/Seeingsprings/Birdblob/releases/tag/v0.10.0-rc.15)。解压后打开 `Birdblob.NativePreview.exe`，无需安装 .NET。正式发行保留原试用版 rc.15 的 EXE 文件名和版本号。通过夜鹭托盘图标打开「鸟舍」和设置；切换版本前先从托盘退出正在运行的 Birdblob。网页及单文件离线版可从同一份源码构建。

- 左键打招呼，拖动提起。快速连点同一只鸟三下会摸摸并冒爱心；继续点到第六下，小鸟会冒个抗议气泡，往旁边躲一下。右键可喂食、抚摸、调整活动范围或直接移除。
- 默认在驻留点附近活动，拖到哪里就以哪里为中心；也可选底部或全桌面（当前显示器）。没有真实窗口栖停或跨屏寻路。
- 右键可打开“鸟舍”或移除当前这只鸟。鸟舍分别列出可邀请的鸟种和已经在场的鸟，允许同种多只，最多 6 只。Windows 空鸟时只留托盘，从“鸟舍”恢复；网页显示添加入口。重启不会重新补鸟。
- 从偏好设置或 Windows 托盘可以重启 Birdblob；网页和离线 HTML 可重新载入。保存成功后才继续。
- 小鸟意愿默认关闭。开启后，小鸟会偶尔表示想吃东西、摸摸、探索或休息，不回应也没有惩罚。
- 原生版约每 30 分钟轮到一只小鸟提醒喝水、起身或放松眼睛。隐藏时暂停，关闭气泡时停止；网页仍保留独立提醒开关。
- 四种鸟可以分别试听；也可以关闭应用的声音。乌鸦、夜鹭和海鸥使用合成叫声，斑鸠保留原来的咕咕声。
- 在「设置 → 陪伴」可分别调整食物和亮晶晶自动掉落的频率。食物默认关闭，亮晶晶默认约 5–10 分钟触发一次。十六件宝物各留一件，展示架可以重新排序。
- 原生版对乌鸦或海鸥选择「喂食 → 拿根薯条」，可用左键拖着一根薯条让它们追。松手开始争抢，右键那根薯条可以取消。
- 斑鸠会应和连续点按的节奏；原生版按本地日期和时段问候，鸟舍显示每只鸟的陪伴天数。气泡图鉴记录已经见过的台词，可以点开重放，听齐后会送你一颗爱心。
- 原生版在「设置 → 存档」可立即保存进度。手动保存和自动保存共用一个存档。

支持简体中文、繁體中文和 English，可分别调整文字和鸟的大小。Windows 版沿用本机的原生存档（`%LOCALAPPDATA%\Birdblob Native`），继续保存昵称、位置、收藏和已听气泡。

## Windows 原生版

Windows 版在单个原生进程中给可见的鸟、道具和气泡创建小型透明窗口。原生构建方法和内存测量口径见 [Windows 文档](desktop/windows/README.md)。旧桌面版只保留在 Git 历史中；早期两鸟原型及其测量记录仍在 `prototypes/windows-native`。

## 源码开发

原生构建需要 Windows x64、.NET 10 SDK 和 PowerShell 7。从项目根目录运行：

```powershell
./desktop/windows/publish-preview.ps1 -OutputDirectory output/native-local
```

Web 开发需要 Node.js 22.12+ 和 npm：

```powershell
cd app
npm ci
npm run dev
npm run build
npm test
npm run check
npm run build:offline
```

从根目录运行素材校验：

```powershell
node tools/validate-game-assets.cjs
```

素材工具使用 `app` 中固定版本的 sharp，也可以用 `BIRD_IMAGE_MODULES` 指定离线模块目录。普通构建使用已有图集。运行时不联网下载鸟，不包含自动更新。

## 架构

`desktop/windows` 负责 Windows 透明窗口、托盘、交互、鸟舍和存档。`app/src` 包含 Web 引擎和界面，也是部分原生道具和三语台词数据的来源。`assets` 存放像素图、图集、图标和音频。

## 测试与反馈

Windows CI 构建原生版并运行其自检，同时检查 Web、离线 HTML 和素材。透明穿透、真实鼠标和混合 DPI 多屏仍需在交互桌面验证。

反馈时请提供版本、系统、缩放比例、显示器数量和复现步骤。无需分享私人桌面截图或个人存档。

## 许可

项目代码及自制素材按 MIT 提供，见 LICENSE、ASSETS.md、THIRD-PARTY-NOTICES.md。贡献说明见 CONTRIBUTING.md。
