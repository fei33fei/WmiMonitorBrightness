# WmiMonitorBrightness

一个 Windows 屏幕亮度调节小工具，单文件免安装，双击即用。

![图标](亮度图标.jpg)

## 作用

- 通过 Windows 的 WMI 亮度接口（`root\wmi\WmiMonitorBrightness`）直接调节屏幕亮度
- 提供亮度滑块，附带「更暗 -10」「更亮 +10」「50%」「100%」快捷按钮
- 显示当前系统亮度值，以及系统实际使用的显示通道（通道名、是否活动显示器）
- 一键打开「显示设置」和「NVIDIA App」
- 无需安装、无需管理员权限、不联网

## 下载方式

**方式一（推荐）：Releases 下载**

打开 [Releases 页面](https://github.com/fei33fei/WmiMonitorBrightness/releases)，下载最新版本的 `WmiMonitorBrightness.exe`。

直链：[v1.0.0 · WmiMonitorBrightness.exe](https://github.com/fei33fei/WmiMonitorBrightness/releases/download/v1.0.0/WmiMonitorBrightness.exe)

**方式二：直接下载仓库里的 exe**

[点击下载 亮度调节器.exe](https://github.com/fei33fei/WmiMonitorBrightness/raw/refs/heads/main/%E4%BA%AE%E5%BA%A6%E8%B0%83%E8%8A%82%E5%99%A8.exe)

两种方式拿到的是同一个程序，文件内容一致。

下载后双击运行即可。若 Windows 弹出「Windows 已保护你的电脑 / 未知发布者」，点「更多信息」→「仍要运行」。

## 运行环境

- Windows 10 / 11（x64）
- .NET Framework 4.x（Win10 / 11 系统自带，无需额外安装）
- 显示器需要通过 WMI 暴露亮度接口；若当前显示输出未暴露该接口，程序会提示「不可用」，此时改用显卡驱动自带的亮度调节（如 NVIDIA App → 系统 → 调整视频图像）

## 从源码编译

```powershell
powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
powershell -ExecutionPolicy Bypass -File tools\build.ps1
```

- `tools\make-icon.ps1`：把 `亮度图标.jpg` 转成多尺寸 `亮度图标.ico`（16 / 24 / 32 / 48 / 64 / 128 / 256）
- `tools\build.ps1`：调用 .NET Framework 的 `csc.exe` 编译 `亮度调节器.cs`，并把 `亮度图标.ico` 作为程序图标嵌入

## 源码说明

| 文件 | 说明 |
| --- | --- |
| `亮度调节器.cs` | 全部源码，WinForms + WMI，单文件无依赖 |
| `亮度调节器.exe` | 编译好的成品，已嵌入图标，与 Releases 附件内容一致 |
| `亮度图标.jpg` | 原始图标位图 |
| `亮度图标.ico` | 多尺寸图标，嵌入 exe 使用 |
| `tools/` | 图标生成与编译脚本 |
