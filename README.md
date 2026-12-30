<div align="center">
  <img src="docs/logo.svg" width="96" height="96" alt="503token 工作站状态提示 logo">
</div>

<h1 align="center">503token 工作站状态提示</h1>

<p align="center">一个给 Windows 工作站用的常驻桌面小挂件：用醒目的文字告诉经过电脑前的人，现在能不能关机、能不能动这台机器。</p>

## 下载

**[⬇️ 下载 Windows 可执行文件 503token-status-widget.exe](https://github.com/OFLIANG/WorkstationStatusWidget/releases/latest/download/503token-status-widget.exe)**

单文件便携版，下载后直接双击运行即可（Windows x64，需要 .NET Framework 4.x）。更多版本见 [Releases](https://github.com/OFLIANG/WorkstationStatusWidget/releases)。

## 三种显示状态

<table align="center">
  <tr>
    <td align="center"><img src="docs/preview-idle.svg" width="250" alt="空闲中或可关机"><br><sub><b>空闲中或可关机</b> · 默认 / 绿色</sub></td>
    <td align="center"><img src="docs/preview-available.svg" width="250" alt="工作中 - 可用 - 但请勿关机！"><br><sub><b>工作中 · 可用</b> · 琥珀色</sub></td>
    <td align="center"><img src="docs/preview-locked.svg" width="250" alt="工作中-请勿动！勿关机！"><br><sub><b>工作中 · 勿动</b> · 红色</sub></td>
  </tr>
</table>

## 功能

- **三种状态文字**（点击下方按钮切换）：
  - `工作中 · 可用` → **工作中 - 可用 - 但请勿关机！**（琥珀色）
  - `空闲 · 可关机` → **空闲中或可关机**（绿色，默认）
  - `工作中 · 勿动` → **工作中-请勿动！勿关机！**（红色）
- 每次启动默认选中 **空闲中或可关机**。
- 三个状态按钮下方居中提示：`↑ 点击上方三个按钮可切换状态`。
- 顶部两个复选框：
  - **置顶显示**（默认勾选）：窗口始终保持最前；取消后像普通窗口一样可被其他窗口遮挡，并会在任务栏显示按钮，方便找回来。
  - **开机自启动**（默认勾选）：勾选后随当前 Windows 用户登录自动运行；取消后移除自启项。
- 两个复选框的选项会保存到 `%LOCALAPPDATA%\503token-status-widget\settings.ini`，**下次启动按上次的记录恢复**。
- 可拖动窗口；位置保存在同目录 `position.ini`，下次启动恢复，并保证窗口完整落在工作区内。
- 右上角 `×` 退出前会弹出确认框，默认按钮为“否”，防误关；Windows 关机/重启不会被拦截。
- 单实例运行。
- 无定时器、无网络请求、无后台轮询；仅点击/重绘时工作，启动后会释放一次空闲工作集。
- 控件使用系统默认箭头鼠标。

## 环境与使用

- Windows 10 / 11 x64，.NET Framework 4.x（WinForms）。
- 无需管理员权限；不自带安装程序，直接运行 exe 即可。
- 建议把 exe 放在固定位置（如桌面）再运行；自启项指向当前运行的 exe 路径，移动 exe 后重新运行并勾选一次“开机自启动”即可更新。
- 设置文件目录：`%LOCALAPPDATA%\503token-status-widget\`
- 自启注册表项：`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`，值名 `503token状态提示`。

## 从源码构建

需要：

- Windows
- .NET Framework 4.x 自带 `csc.exe`
- Python 3.9+，仅用于生成图标；依赖见 `requirements.txt`（Pillow、numpy）

```powershell
python -m pip install -r requirements.txt
./build.ps1
```

`build.ps1` 会调用 `make_logo.py` 生成 `app.ico` 等图标文件，然后用 Windows 自带的 C# 编译器构建：

```text
build\503token-status-widget.exe
```

也可以手动执行关键命令：

```powershell
python make_logo.py

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /debug- /platform:anycpu `
  "/out:build\503token-status-widget.exe" `
  "/win32manifest:app.manifest" "/win32icon:app.ico" `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  StatusWidget.cs
```

GitHub Actions 会在推送和 PR 时自动构建，并把 exe 作为 artifact 上传（见 `.github/workflows/build.yml`）；主分支构建完成后还会自动发布到 Releases。

## Logo

`docs/logo.svg` 为矢量 logo；`make_logo.py` 会生成 1024×1024 的 `logo.png`、`logo-preview.png` 和带 16–256px 多分辨率的 `app.ico`。

设计元素：深午夜蓝圆角底、青绿渐变描边、粗体 `503` 字标，以及琥珀 / 翠绿 / 红三颗状态灯。

## 设置文件

```ini
pin=1
autostart=1
```

- `pin=1`：置顶显示开启；`pin=0`：允许被其他窗口遮挡。
- `autostart=1`：写入当前用户 Run 自启项；`autostart=0`：删除该项。
- 状态文字选择不落盘；重启程序后回到默认的“空闲中或可关机”。

## 文件结构

```text
StatusWidget.cs   主程序（WinForms，单文件）
app.manifest      DPI-aware manifest
app.ico           生成的图标（不提交，由 make_logo.py 生成）
make_logo.py      Pillow 图标生成脚本
logo.png          生成的主图
build.ps1         一键构建脚本
requirements.txt  Python 依赖
docs/             README 用的 SVG 资源（logo、三种状态示意图）
```

## License

MIT © 2026 OFLIANG. 详见 [LICENSE](LICENSE)。
