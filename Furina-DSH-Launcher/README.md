# Furina Launcher · 芙宁娜启动器

[English](README.en.md) · [下载 Windows x64 版](https://github.com/mrzhang91vip-cyber/today-boat/releases/tag/furina-v1.0.0)

给 DeepSeek Harness 加一段深海主题的启动动画。冰蓝色线稿逐渐上色，水面光影与气泡持续流动。工作区准备好后，动画淡出，露出 DSH 主界面。

![芙宁娜启动动画，线稿上色后过渡到深海场景](assets/preview.gif)

## 使用

1. 在发行页面下载 **Furina-DSH-v1.0.0-win-x64.zip**，解压到希望长期保留的目录。需要 Windows x64、.NET Framework 4.8 和已安装的 DeepSeek Harness。
2. 双击 **Furina-DSH.exe**。启动器会查找开始菜单、桌面和常用安装目录。如果找不到，请选择本机已安装的 **DeepSeek Harness.exe**。
3. 可选运行 **Install.cmd** 创建独立桌面快捷方式。运行 **Uninstall.cmd** 可移除这个快捷方式。请先移除快捷方式再移动或删除解压目录。

启动器与 DSH 使用相同的任务栏分组标识。它不会替换已有固定项，也不会改写 DSH 安装文件。需要动画时请使用新入口。发行包没有代码签名，下载后可用发行页的 SHA-256 核对文件。

## 等待和跳过

通常约 8 秒。进度条只表示片头进度。满格后背景继续循环，直到窗口尺寸稳定且连续检测到可用的编辑框和按钮。此判断无法确认每项联网服务的状态。若停留在登录页、更新页或没有输入框的界面，请按 **Esc** 直接进入。鼠标点击不会跳过。

| 参数 | 用途 |
| --- | --- |
| `--preview` | 只看 14 秒预览 |
| `--choose` | 重新选择 DSH 程序 |
| `--check` | 在启动器旁写入本地诊断文件 check.txt |

启动器通过 Windows UI Automation 检查控件类型、尺寸和可用状态，不读取输入框内容。动画在本地播放。手动选择的安装路径和窗口尺寸保存在 `%LOCALAPPDATA%\Furina-DSH`，可在退出后删除。

## 构建与换图

在此目录打开 PowerShell。建议 Python 3.13 x64，Windows .NET Framework 4.8，使用独立 Python 环境。

```powershell
python -m pip install -r requirements.txt
.\build.ps1
.\dist\Furina-DSH.exe --preview
```

构建脚本渲染并校验 330 帧，再将画面和独立的透明标题图层打包。输出在 `dist`。构建不需要 FFmpeg。单独用 render.py 导出 MP4 时才需要它。

自定义主题时，使用你有权使用的图片替换 `assets/furina.png`。渲染范围为 1672×940，保留左侧标题、右侧人物的构图。根据图片调整 render.py 中的 restore_water、logos、progress 坐标和光效位置，然后重新构建。若修改帧率和循环区间，请同步更新 src/Launcher.cs 中的时间常量。

这是独立的非官方项目，与 DeepSeek 和《原神》官方无关联。主题图及演示素材与代码分开存放。角色、名称及商标归各自权利人所有。本项目不包含 DeepSeek Harness 客户端。
