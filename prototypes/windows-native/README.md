# Birdblob Windows 原生轻量原型

独立可运行的技术验证，不是正式游戏的替代品。C#/.NET 10、WinForms 与 Win32 每鸟局部分层透明窗口，复用乌鸦/夜鹭原图集和夜鹭图标。只含走跳飞、左键气泡、原生捕获拖放、右键菜单、托盘、隐藏恢复；没有正式收藏、需求、音频、截图、存档迁移或多屏寻路。

从项目根目录（需要 Windows 与 .NET 10 SDK）：

```powershell
dotnet build prototypes/windows-native/Birdblob.NativePrototype.csproj -c Release -o output/native-prototype
dotnet output/native-prototype/Birdblob.NativePrototype.dll
dotnet output/native-prototype/Birdblob.NativePrototype.dll --self-test
```

运行当前产物需要 .NET 10 Desktop Runtime。不会访问正式 bird-exe 数据目录或浏览器存档；仅在显式传入 --diagnostics-dir 时向该独立目录写入自身状态/事件和首帧图。退出请用标为 native prototype 的托盘菜单，避免与正式版混淆。

默认两鸟，--birds=6 可做压力测试；--exit-after=15 可作启动检查。程序只使用当前主显示器，不注册全局键盘钩子。透明像素使用分层窗口 alpha 穿透；鼠标捕获保证离开鸟轮廓后仍能拖动，失去捕获/隐藏/退出会结束手势。

内存验收（分别预热60秒，再依次测两鸟30分钟、六鸟10分钟）：

```powershell
./prototypes/windows-native/measure-memory.ps1
```

脚本启动自己的隔离实例并只结束自己启动的进程。通过 Toolhelp 跟踪整个自身进程树，QueryWorkingSet 统计 Shared 位未设置的驻留页，另报总工作集和私有提交。启动即开始每2秒采样；稳定段样本覆盖不足95%、最大间隔超过6秒、隐藏或鸟数量不符均视为无效。两鸟 P95 门槛是100000000字节，不能用JS堆、单个进程或总工作集替代。

状态文件与采样器是独立进程，读取遇到写入竞争会短暂重试；缺失或过期状态直接停止，不填充伪造样本。某一场无效时保留原记录并重新完整测量，可用 -BirdCounts 6 只重测六鸟；不会改写已有效的两鸟记录。完成后运行 node prototypes/windows-native/report-memory.cjs 生成含MB/MiB、峰值和采样范围的报告。

--self-test 验证动作在30/60/120 FPS的完成、位置及真实图集帧，不代表原生鼠标通过。真实输入和性能结果见根目录 TEST-RESULTS.md 及交付内存报告；原型过线也不能推定完整功能迁移后仍过线。

完整迁移的功能缺口、维护代价及工程估计见 MIGRATION.md。本轮没有批准或执行正式运行时迁移。
