# DesktopRepaint

Windows 桌面图标悬停重绘辅助工具。鼠标在桌面移动时，它会请求 Explorer 绘制已经标记为待更新的桌面列表区域。

## 状态

这是针对一台 Windows 10 桌面行为的用户会话辅助工具。它不会修改鼠标轮询率、DPI、注册表或 Explorer 程序文件。程序通过 Win32 窗口发现和绘制 API 工作。请先在自己的系统上确认效果。如果出现异常，请从托盘菜单退出。

现象和测试结果来自一台 Windows 10 22H2 电脑。其他 Windows 版本、桌面布局和 Shell 扩展上的表现可能不同。

## 编译

需要 Windows 自带的 .NET Framework C# 编译器：

```powershell
.\build.ps1
```

脚本会生成当前目录中的 `DesktopRepaint.exe`。

## 使用

启动 `DesktopRepaint.exe`。程序会常驻系统托盘。右键蓝色托盘图标可以暂停或继续、退出本次运行、设置登录时启动或取消登录时启动。登录自启动快捷方式放在当前用户的 Windows“启动”文件夹中。

启动器会在工作进程异常退出后重启它，并限制连续重试次数。选择“退出本次运行”会正常关闭启动器和工作进程。

## 范围和限制

程序不会修补或注入 Explorer。它只会在鼠标位于桌面图标列表窗口、没有按住鼠标按键，且 Explorer 已经标记了待绘制区域时调用 `UpdateWindow`。这是针对延迟重绘的辅助方案，并非通用的 Windows Explorer 修复。

This is a user-session helper for delayed desktop icon repainting. It uses documented Win32 window-discovery and painting APIs and does not patch or inject into Explorer. Results were observed on one Windows 10 22H2 system, so behavior may vary on other Windows versions and configurations.

No license has been added. All rights remain with the author unless a license is added later.