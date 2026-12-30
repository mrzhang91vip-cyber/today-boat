# Furina Launcher for DeepSeek Harness

[简体中文](README.md) · [Windows x64 release](https://github.com/mrzhang91vip-cyber/today-boat/releases/tag/furina-v1.0.0)

![Line art turning into an underwater splash screen](assets/preview.gif)

Extract **Furina-DSH-v1.0.0-win-x64.zip** into a permanent folder. Run **Furina-DSH.exe** on Windows x64 with .NET Framework 4.8 and DeepSeek Harness installed. The launcher checks Start menu and desktop shortcuts and common installation folders. If prompted, select your installed DeepSeek Harness.exe.

Run **Install.cmd** to create a separate desktop shortcut. Run **Uninstall.cmd** before moving or deleting the folder. Existing pins and application files are left intact. This is an unsigned portable build.

The intro takes about eight seconds. At full progress, the light and bubbles keep moving until Windows UI Automation detects a stable window with a usable editor and a button. It checks control properties without reading editor contents. This cannot verify all network services. Press **Esc** to bypass login, updates or screens without an editor. Mouse clicks do not skip playback.

Use `--preview` for a 14-second preview, `--choose` to pick a new executable, or `--check` to enable a local check.txt log. Saved window bounds and a manually selected executable path live under `%LOCALAPPDATA%\Furina-DSH`.

## Build

Use a Python 3.13 x64 environment and Windows PowerShell in this directory.

```powershell
python -m pip install -r requirements.txt
.\build.ps1
.\dist\Furina-DSH.exe --preview
```

The build renders and validates 330 frames and packages them into an executable. To change themes, replace assets/furina.png with artwork you may use. Keep the 1672×940 composition with lettering on the left and the character on the right. Adjust the masks, title boxes, progress bar and lighting coordinates in render.py, then rebuild. FFmpeg is only needed for the separate MP4 export.

Unofficial fan project, unaffiliated with DeepSeek or Genshin Impact. Character and trademark rights belong to their respective owners. The theme artwork and preview are separate from the source code. DeepSeek Harness is not bundled.
