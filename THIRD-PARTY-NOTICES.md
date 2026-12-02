# 第三方许可

根目录 MIT 许可适用于 Birdblob 项目本身，不替换依赖自己的许可。

| 组成 | 用途 | 许可资料 |
|---|---|---|
| Electron / Chromium | Windows 正式版运行时 | Electron MIT；发行目录自带 LICENSE.electron.txt 和 LICENSES.chromium.html，包含 Chromium 及其组件的许可 |
| React / React DOM | 共享界面 | MIT，app/package-lock.json 锁定版本；React、React DOM 和 Scheduler 的相同许可全文保留在 app/electron/licenses/React-LICENSE.txt |
| .NET / Windows Forms | 独立原生原型 | 按所安装 .NET 运行时附带的许可；原型当前需要 .NET 10 Desktop Runtime，未重新许可运行时 |
| Vite / TypeScript / tsx / electron-builder | 开发与打包 | 仅开发工具，具体版本和传递依赖见 app/package-lock.json，各包许可保留 |
| sharp / libvips 及图像编解码依赖 | 素材开发工具 | sharp Apache-2.0；libvips LGPL-2.1-or-later；预编译包保留其 LICENSE/NOTICE，不随玩家应用作为运行依赖加载 |

当前版本的鸟叫和音效均由项目合成。历史版本 `0.10.0-rc.5` 的乌鸦和夜鹭曾分别使用 Charlie Farrell（iNaturalist 音频 83152）和 Patrascu Lucian-Marius（音频 269475）的 CC0 1.0 录音剪辑；这些片段不包含在当前版本中。

Windows 打包必须保留运行时的许可文件。源码依赖由 npm ci 安装；不要将 node_modules、开发缓存或本机工具链加入公开源码快照。
