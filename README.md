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

## 发布新版本

在要发布的提交上创建版本标签并推送到 GitHub。以 `V1.2.0` 为例：

```powershell
git tag V1.2.0
git push origin V1.2.0
```

标签格式为 `V主版本.次版本.修订号`，也支持小写 `v`。GitHub Actions 会在 Windows 上编译并检查单文件程序，然后创建正式 Release，上传 `CloudMusicLite.exe` 并标记为 Latest。页首的下载链接会自动指向该版本。

在 [Build and release](https://github.com/shelleychason/CloudMusicLite/actions/workflows/release.yml) 页面点击 **Run workflow** 可单独验证构建。手动运行只执行构建和检查。

## 第三方组件

轻听使用 Microsoft.Web.WebView2 1.0.3650.58。该组件的许可证和第三方声明保存在 [third-party/WebView2](third-party/WebView2/) 中，也随构建嵌入 EXE。
