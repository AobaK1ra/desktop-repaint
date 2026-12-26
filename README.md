# DesktopRepaint

Windows 桌面图标悬停重绘辅助工具。鼠标在桌面移动时，它会请求 Explorer 绘制已经标记为待更新的桌面列表区域。

This is a Windows helper for delayed desktop icon repainting. When the pointer moves over the desktop icon list, it asks Explorer to paint regions that Explorer has already marked as needing an update.

## 发布版安装

从 GitHub Releases 下载 `DesktopRepaint-v1.0.0-Windows.zip` 并完整解压。右键解压目录中的 `install.ps1`，选择“使用 PowerShell 运行”，或在 PowerShell 中运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

安装到当前用户的 `%LOCALAPPDATA%\Programs\DesktopRepaint`，不需要管理员权限。安装脚本会启用登录时启动并立即运行程序。程序通过系统托盘运行。启动器会在工作进程意外退出后重新启动它，连续异常次数达到上限时停止重试。可右键托盘图标暂停、继续、退出，或关闭登录时启动。

卸载时在解压目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\uninstall.ps1
```

## 从源码构建

需要 Windows 自带的 .NET Framework C# 编译器：

```powershell
.\build.ps1
```

创建 Windows 发布 ZIP：

```powershell
.\package.ps1
```

脚本会在 `dist` 中生成发布包。`DesktopRepaint.exe` 被 `.gitignore` 忽略，GitHub Release ZIP 会包含该可执行文件。

## 范围和限制

程序不会修补或注入 Explorer。它只会在鼠标位于桌面图标列表窗口、没有按住鼠标按键，且 Explorer 已经标记了待绘制区域时调用 `UpdateWindow`。这是针对延迟重绘的辅助方案，并非通用的 Windows Explorer 修复。

现象和测试结果来自一台 Windows 10 22H2 电脑。其他 Windows 版本、桌面布局和 Shell 扩展上的表现可能不同。

## License

Licensed under [MIT + NO CLAUDE License (MITNC-1.0)](https://github.com/the-shop/mitnc/blob/main/versions/MITNC-1.0/LICENSE). See [`LICENSE`](LICENSE) for the full terms. This license reserves rights against Anthropic and the other defined Excluded Parties. Redistribution must retain the license notice and its Section 2 terms.
