# 第三方许可

根目录 MIT 许可适用于 Birdblob 项目本身，不替换依赖自己的许可。

| 组成 | 用途 | 许可资料 |
|---|---|---|
| .NET 10 / Windows Forms | 自包含 Windows 版 | 发行包中的 `dotnet-licenses` 保留 .NET 运行时和 Windows Desktop 运行时附带的许可与声明 |
| Velopack | Windows 安装与更新 | MIT，发行包中的 `Velopack-LICENSE.txt` 保留许可全文 |
| lunar-csharp (6tail) | Windows 离线农历和节气 | MIT，发行包中的 `lunar-csharp-LICENSE.txt` 保留许可全文 |
| React / React DOM | Web 界面 | MIT，app/package-lock.json 锁定版本；React、React DOM 和 Scheduler 的相同许可全文保留在 app/licenses/React-LICENSE.txt |
| Vite / TypeScript / tsx | Web 开发和数据生成 | 仅开发工具，具体版本和传递依赖见 app/package-lock.json，各包许可保留 |
| sharp / libvips 及图像编解码依赖 | 素材开发工具 | sharp Apache-2.0；libvips LGPL-2.1-or-later；预编译包保留其 LICENSE/NOTICE，不随玩家应用作为运行依赖加载 |

当前版本的鸟叫和音效均由项目合成。历史版本 `0.10.0-rc.5` 的乌鸦和夜鹭曾分别使用 Charlie Farrell（iNaturalist 音频 83152）和 Patrascu Lucian-Marius（音频 269475）的 CC0 1.0 录音剪辑；这些片段不包含在当前版本中。

Windows 打包必须保留运行时的许可文件。源码依赖由 npm ci 安装；不要将 node_modules、开发缓存或本机工具链加入公开源码快照。
