# Birdblob

**小小鸟团子，陪在你身边。**<br>
*Little blobs by your side.*

Birdblob 是一款 Windows 像素桌宠。写东西、画画或发呆的时候，桌面一角有几只小鸟走走停停。你可以伸手摸摸它们，拿根薯条逗一逗，也可以什么都不做，等夜师傅想起要跟你说句话。

**[下载 Windows x64 版](https://github.com/Seeingsprings/Birdblob/releases/download/v0.10.0-rc.15/Birdblob-Windows-x64-v0.10.0-rc.15.zip)** · [发行页](https://github.com/Seeingsprings/Birdblob/releases/tag/v0.10.0-rc.15)

![四只像素小鸟在同一行站着：小黑在看亮晶晶，夜师傅冒出关心你的气泡](docs/screenshots/desktop-birds.png)

<sub>四只桌宠和气泡均来自 Windows 实机窗口；这里把它们放在同一张底色上展示。</sub>

## 第一次打开

1. 下载 ZIP，解压后双击 `Birdblob.NativePreview.exe`。程序可离线运行，无需安装 .NET 或登录账号。
2. 小黑和夜师傅会先来。**左键**点一下打招呼，按住拖动就能给小鸟换个落脚点；**右键**打开它的菜单，可以喂食、摸摸、叫一声，也可以添加或移除小鸟。
3. 双击任务栏通知区域的夜鹭图标打开「鸟舍」。可以邀请同种的鸟，桌面最多住六只。暂时不想被打扰，可以在托盘里静音或隐藏小鸟。

## 认识四只小鸟

| 小鸟 | 它平时会做什么？ |
| --- | --- |
| **小黑 · 乌鸦** | 会追薯条，也喜欢把旧硬币、玻璃珠和其他亮晶晶带回收藏架。太阳一定是它收集到的最亮晶晶的宝物吧。 |
| **夜师傅 · 夜鹭** | 多半缩成一颗鸟团子。有时会忽然伸长脖子，看看你在做什么。 |
| **小鸥 · 海鸥** | 「去码头整点薯条。」只要看到薯条，就能一下子跑得很快。 |
| **咕咕咕 · 珠颈斑鸠** | 给它点一小段节奏，停一停，听它用咕咕声应和你。 |

![鸟舍左边列出四只小鸟，右边是小黑的立绘、陪伴天数和互动按钮](docs/screenshots/birdhouse.png)

鸟舍里可以改昵称、邀请新成员、召回小鸟，也能看到你们相识的第几天。拖动小鸟会改变它平时活动的中心，也可以在菜单里改成沿屏幕底边或在当前屏幕自由活动。

## 一起玩什么？

- **摸摸头。** 快速点同一只鸟三下，它会冒爱心和一句摸摸气泡。一直点到第六下，它就会冒一句抗议，往旁边躲一躲。
- **逗它们追薯条。** 右键小黑或小鸥，选「喂食 → 拿根薯条」。按住薯条拖动，看它们追过来；两只鸟都在追时松手，它们会抢同一根。右键那根薯条可以取消。
- **等小黑捡宝。** 小黑会自己发现亮晶晶，你也可以主动放一件给它。「小黑的收藏」有十六种宝物，可以重新排放位置。
- **收下说过的话。** 第一次见面或重新打开应用时，小鸟会和你打招呼。它们也会道早安、晚安，说今天是星期几，偶尔提醒你喝水、起身或放松眼睛。气泡图鉴按鸟种记录台词，没听过的条目会给提示；点已经听过的台词，可以请桌面上的同种小鸟重说一次。收齐一种鸟的台词，会得到一颗爱心。

| 小黑的收藏 | 气泡图鉴 |
| --- | --- |
| [![已收齐的十六种宝物，包括旧硬币、玻璃珠、星星碎片和小银勺](docs/screenshots/collection.png)](docs/screenshots/collection.png) | [![图鉴显示已听台词、重放入口和未听台词的触发提示](docs/screenshots/bubble-guide.png)](docs/screenshots/bubble-guide.png) |

## 按自己的节奏相处

在「设置 → 陪伴」里可以分别调食物和亮晶晶的出现频率，也可以全部关闭。小鸟意愿默认关闭；打开后，它们会偶尔表示想吃东西、被摸摸、出去走走或休息。不回应也没有惩罚。Birdblob 没有每日任务，离线也不扣进度。

[![陪伴设置：小鸟意愿、休息提醒，以及食物和亮晶晶的掉落频率](docs/screenshots/companion-settings.png)](docs/screenshots/companion-settings.png)

支持简体中文、繁體中文和 English，可以分别调整文字与小鸟的大小，通过设置试听四种鸟叫。昵称、落脚点、收藏和图鉴会自动保存在本机（`%LOCALAPPDATA%\Birdblob Native`）。想从头开始，可以在「设置 → 游戏进度」里选择「重置进度」。

<details>
<summary>从源码构建与反馈问题</summary>

Windows 原生版在 [`desktop/windows`](desktop/windows)，需要 Windows x64、.NET 10 SDK 和 PowerShell 7：

```powershell
./desktop/windows/publish-preview.ps1 -OutputDirectory output/native-local
```

Web 版和单文件离线版在 [`app`](app)，需要 Node.js 22.12+：

```powershell
cd app
npm ci
npm run dev
npm run build:offline
npm test
```

CI 检查原生自检、Web 构建和素材。更多构建与验证步骤见 [Windows 文档](desktop/windows/README.md) 和 [贡献说明](CONTRIBUTING.md)。反馈问题时请说明 Birdblob 版本、Windows 版本、缩放比例和复现步骤。

</details>

项目代码和自制素材按 [MIT](LICENSE) 提供。[素材来源](ASSETS.md) · [第三方许可](THIRD-PARTY-NOTICES.md)
