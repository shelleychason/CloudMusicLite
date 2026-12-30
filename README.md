# 轻听 · CloudMusicLite

**[下载最新版轻听（Windows x64 · EXE）](https://github.com/shelleychason/CloudMusicLite/releases/latest/download/CloudMusicLite.exe)**

轻听是一个 Windows x64 桌面播放器，通过 WebView2 打开网易云音乐网页版。轻听会记住窗口大小，播放时点击工具栏的「首页」可以继续听歌。

关闭窗口时选择「隐藏到托盘」即可后台播放。单击或右键点击托盘图标，可以播放、暂停、切换上一首和下一首。双击图标可恢复窗口。

## 运行

双击 `CloudMusicLite.exe`。目标电脑需要 .NET Framework 4.6.2 或更高版本，以及 Microsoft Edge WebView2 Runtime。分发时只需复制这一个 EXE。

登录状态和网页数据保存在当前 Windows 用户的 `%LOCALAPPDATA%\CloudMusicLite\WebView2`。轻听使用 Windows 加密文件系统（EFS）加密该目录，因此所在卷和 Windows 版本需要支持 EFS。窗口大小保存在 `HKCU\Software\CloudMusicLite`。

## 从源码构建

在 64 位 Windows 上，用 PowerShell 从项目根目录运行：

```powershell
.\build.ps1
```

脚本使用 Windows 的 .NET Framework x64 C# 编译器，从 NuGet 下载指定版本的 WebView2 SDK，校验 SHA-256 后生成 `dist\CloudMusicLite.exe`。若已下载同一版本的 NuGet 包，也可离线构建：

```powershell
.\build.ps1 -PackagePath .\Microsoft.Web.WebView2.1.0.3650.58.nupkg
```

## 第三方组件

轻听使用 Microsoft.Web.WebView2 1.0.3650.58。该组件的许可证和第三方声明保存在 [third-party/WebView2](third-party/WebView2/) 中，也随构建嵌入 EXE。
