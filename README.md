# Birdblob

**Little blobs by your side.**

小小鸟团子，陪在你身边。

*A cozy desktop bird companion.*

一款温暖治愈的鸟儿桌宠。默认乌鸦与夜鹭，另有薯条大盗海鸥、咕咕复读机珠颈斑鸠，可在应用内离线添加。没有账号、每日任务、离线消耗或惩罚。

## 使用

Windows x64 原生候选版运行 `output/native-dialogue/Birdblob.NativePreview.exe`。旧 Electron 版仍可从 `output/Birdblob-0.9.0-Feather-Balance-Windows.exe` 运行。通过夜鹭托盘图标打开“鸟舍”和偏好设置；切换版本前从托盘退出正在运行的 Birdblob。网页及单文件离线版可从同一份源码构建。

- 左键打招呼，拖动提起；右键提供喂食、抚摸、走跳蹲飞、活动范围和直接移除。
- 默认在驻留点附近活动，拖到哪里就以哪里为中心；也可选底部或全桌面（当前显示器）。没有真实窗口栖停或跨屏寻路。
- 右键可打开“鸟舍”或移除当前这只鸟。鸟舍分别列出可邀请的鸟种和已经在场的鸟，允许同种多只，最多 6 只。Windows 空鸟时只留托盘，从“鸟舍”恢复；网页显示添加入口。重启不会重新补鸟。
- 从偏好设置或 Windows 托盘可以重启 Birdblob；网页和离线 HTML 可重新载入。保存成功后才继续。
- 小鸟意愿默认关闭。开启后，小鸟会偶尔表示想吃东西、摸摸、探索或休息，不回应也没有惩罚。
- 原生版约每 30 分钟轮到一只小鸟提醒喝水、起身或放松眼睛。隐藏时暂停，关闭气泡时停止；网页仍保留独立提醒开关。
- 四种鸟可以分别试听或静音。原生候选版三种新叫声为合成的轻嘎、短咯和两声尖鸣，斑鸠保留原来的咕咕声。
- 乌鸦约每 5–10 分钟尝试寻宝。十六件宝物各留一件；旧记录和顺序保留，界面不再显示首次发现日期。展示架可以重新排序。
- 原生版对乌鸦或海鸥选择「喂食 → 拿根薯条」，可用左键拖着一根薯条让它们追。松手开始争抢，右键那根薯条可以取消。
- 斑鸠会应和连续点按的节奏；原生版按电脑本地时间轮流问候早上、中午和晚上。鸟舍的气泡图鉴记录已经见过的台词，每种鸟独立收集，听齐后会送你一颗爱心。
- 原生版在「设置 → 存档」可立即保存进度。手动保存和自动保存共用一个存档。

简体中文、繁體中文和 English，支持大字界面与独立鸟大小。旧 Bird.exe 存档目录、内部键和应用标识保留，改名不搬走已有收藏/位置/昵称。

## 轻量路线与测量范围

正式版目前仍使用 Electron，共享 Web 引擎和界面。按鸟种延迟加载、同种共享，无引用30秒回收；移动约30FPS、拖动最高60FPS、静止按变化绘制。Windows 只为可见场景元素分配小画布，隐藏或清空鸟群时释放；四鸟离线素材保留。

Windows 已有可本地运行的[原生完整功能候选版](desktop/windows/README.md)，包含四种鸟、鸟舍、互动、收藏和设置，使用独立存档。0.9.0 Electron 便携版仍是正式版本。原生版的发布门槛是 2 到 6 只及六鸟面板场景的整棵应用进程树私有驻留 P95 每轮都低于 100,000,000 字节，短测结果不能代替正式验收。早期两鸟原型及其记录保留在 `prototypes/windows-native`。

## 源码开发

Windows 开发环境：Node.js 22.12+、npm。玩家运行便携 EXE 无需 Node.js。

```powershell
cd app
npm ci
npm run dev
npm run build
npm test
npm run check
npm run build:offline
npm run desktop:build
```

从根目录运行素材校验：

```powershell
node tools/validate-game-assets.cjs
```

素材工具使用 app 中固定版本的 sharp 开发依赖，也可用 BIRD_IMAGE_MODULES 指定离线模块目录。普通构建使用现有图集，不必重新生成角色图。Electron 保留 sandbox、contextIsolation、CSP，渲染器没有 Node 权限；运行时不联网下载鸟、不包含自动更新。

原生原型需要 Windows 与 .NET 10 SDK，构建与实测命令见 prototypes/windows-native/README.md。它使用独立数据，不读取正式存档；当前不是正式游戏的替代版本。

## 架构

app/src/core 负责互动、动作、轻意愿及调度；dialogue 为三语台词与优先级；animation 为共享图集和像素命中；scene 为背景、气泡和 Windows 局部绘制；ui 为菜单和面板；storage 为兼容存档；electron 为透明窗口、托盘和受限桥接。assets 保留像素源图及导出结果。

## 测试与反馈

npm test、类型检查、实际素材校验和独立窗口集成检查覆盖共享逻辑。透明穿透、真实鼠标和物理多屏/DPI需要单列实机结果，不能用渲染器模拟事件冒充。当前范围及尚未实测的组合见 TEST-RESULTS.md。

反馈时提供版本、系统、缩放/显示器数量和复现步骤。输入问题可使用 --input-diagnostics 在自己的数据目录记录本应用鼠标/焦点时序，默认不记录；无需分享私人桌面截图或个人存档。

## 许可与公开准备

项目代码及自制素材按 MIT 提供，见 LICENSE、ASSETS.md、THIRD-PARTY-NOTICES.md。贡献说明见 CONTRIBUTING.md。

本轮只准备本地公开源码快照和 Windows CI，不创建或推送远程仓库。tools/export-public-source.cjs 导出不带本地 Git 历史的干净源码，去掉旧开发记录和本机路径，保留原工作仓库的全部历史。未来发布到新 GitHub 仓库前可检查该快照；不要上传 output、依赖、缓存或私人存档。
