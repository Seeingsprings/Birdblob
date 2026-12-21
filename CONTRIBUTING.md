# 参与 Birdblob

本项目的目标是安静、轻量、没有养成压力的陪伴。Windows 正式版位于 `desktop/windows`；共享数据、生成脚本和测试位于 `app`。

1. 改 Windows 时按 [Windows 文档](desktop/windows/README.md) 构建到独立目录，再运行自检。改共享数据时在 `app` 运行 `npm ci`、`npm test`、`npm run check` 和 `node --import tsx tools/export-native-items.mts --check`。
2. 改素材时运行 node tools/validate-game-assets.cjs；保持像素网格、色数、透明度和基线。
3. 新交互覆盖中断、隐藏、移除鸟、旧存档和三种语言；不擅自增加惩罚、每日任务或离线消耗。
4. 用独立测试存档测试透明穿透与真实点击；渲染器事件不能代替 Windows 原生鼠标测试。
5. 一个提交处理一个目的，描述玩家能观察到的变化和实际验证结果。新文案同时提供简体、繁体、英文。

报告问题请提供应用和 Windows 版本、缩放和显示器数量、操作步骤、预期及实际结果。不需要提供个人存档或桌面截图。

EXE 和临时输出不进 Git；面向玩家的包放在 GitHub Releases，包里保留项目和运行时许可。
