# ATRI Codex Launcher

**亚托莉 · 蓝色时刻**　|　Windows x64　|　v1.0.0-beta.2

![亚托莉启动动画，蓝色线稿渐变上色，海面反光与气泡持续流动](assets/preview.gif)

[下载 Windows 启动器](https://github.com/mrzhang91vip-cyber/today-boat/releases/download/atri-v1.0.0-beta.2/ATRI-Codex.exe) · [查看源码](src) · [English](#english)

这是一个独立的非官方启动器。仅在 Codex 桌面客户端完全退出时，启动器才会播放全屏动画并打开客户端。动画约 8.5 秒，工作台还未就绪时会继续播放。上方 GIF 仅展示动效。

## v1.0.0-beta.2 更新

- 客户端已打开或最小化时，直接切回工作台。窗口隐藏在托盘中或仅有应用工作进程运行时，跳过动画并请求 Windows 唤起客户端。
- 只检测当前 Windows 会话中的桌面应用及其自带的工作进程。单独安装的 Codex CLI 和常驻沙箱服务不会影响判断。
- 想随时观看动画，可使用 `--preview`。

## 使用

1. 确认电脑已安装 Microsoft Store 版桌面客户端，应用包名为 `OpenAI.Codex`。有些版本的开始菜单显示为 ChatGPT。
2. 将 `ATRI-Codex.exe` 保存到固定位置，双击启动。可以为它创建桌面快捷方式。
3. 按 **Esc** 跳过动画，按 **Win + T** 切换到任务栏。普通按键和鼠标点击不会跳过动画。

仅预览动画可在下载目录运行 `.\ATRI-Codex.exe --preview`。程序不设置 Windows 开机自启。关闭后可直接删除文件和快捷方式。

## 工作台检测与隐私

启动器通过 Windows UI 自动化检查编辑框和可用按钮，并在内存中检查客户端窗口的画面是否已绘制。检测会短暂处理窗口里的可见内容，不保存窗口截图，不读取输入框文本，不上传检测数据。进度条表示动画进度。验证通过后会再检查一次，然后淡出。

客户端版本、登录页、权限或特殊布局可能影响识别。如果一直停留在等待画面，请按 Esc 进入客户端。动画会全屏播放，普通客户端窗口会提前最大化到任务栏上方。此版本只在 Windows 11 x64 上进行过本地测试。

## 从源码构建

安装带有 .NET Framework 4.x 编译器和 WPF 组件的 Windows x64 环境。在本目录打开 PowerShell，运行以下命令。

```powershell
.\build.ps1
.\dist\ATRI-Codex.exe --preview
```

原画和图标会嵌入可执行文件。替换 `assets/ATRI.png` 和 `assets/ATRI.ico` 后可重新构建。光影坐标按当前原画设计。

仓库提供的 EXE 未签名。可以使用 `Get-FileHash .\dist\ATRI-Codex.exe` 核对 SHA-256。重新编译的文件可能因构建信息不同而产生不同的校验值。

```text
709C079729F76C26F340FC2180689B9EC9E95C9F3C454EA5588986B525EF5456
```

## English

An unofficial Windows x64 launcher with a fullscreen animated splash. The splash plays only on a cold start. If the desktop client or its bundled worker is running in the current Windows session, the launcher skips the splash and activates the app. Standalone CLI and sandbox service processes are ignored. **Esc** skips the splash. **Win + T** focuses the taskbar.

Run the standalone unsigned executable in [dist](dist) or build it with `build.ps1`. Use `--preview` to view the animation without opening the client. Readiness checks use Windows UI Automation and briefly analyze client-window pixels in memory. The launcher does not save or transmit window captures. If detection stalls on a login screen or an unsupported layout, press Esc.

## 声明

这是以《ATRI -My Dear Moments-》角色为主题的个人同人项目，与 OpenAI 和原作发行方没有官方关联。角色与商标归各自权利人所有。仓库未附带第三方角色素材的再授权。

