# 向日葵远程辅助程序

基于 C# + WPF 的向日葵远程控制辅助工具，深色界面与向日葵客户端保持一致。

## 功能

- 设备管理：名称、识别码、验证码（按需求明文保存）、备注、上次远控时间；默认按上次远控时间倒序；右键可编辑或隐藏设备。
- 手动输入：在辅助窗口顶部的识别码/验证码输入框中填写后，点击“连接”或按 Enter，会先保存到设备列表，再填入向日葵窗口并点击向日葵的“连接”。识别码中的空格会在输入或粘贴时自动移除；此按钮会强制点击连接，不受设置中“自动连接”开关影响；验证码为空时只填入，不点击连接。输入过程中不会自动同步到向日葵。
- 双击设备：自动切换到向日葵“远程协助”页，填入识别码和验证码；是否点击“连接”遵循设置中的“自动连接”开关，验证码为空时始终只填入。
- 选中设备行：会把该设备的识别码和验证码回填到顶部输入框，便于修改后重新连接。
- 历史同步：读取 `fsCodeData\config`、`shell*.log` 以及旧版 `AweSunRemote\config.ini` 中明文保存的验证码；启用后启动时导入，并通过 `FileSystemWatcher` 监听配置、日志和账号目录变化，变化后 500ms 防抖同步。历史记录不自动补名称，名称留空。手动输入过的设备会以“手动+历史”标识保留来源。
- 隐藏设备：“隐藏”按钮仅将设备标记为隐藏，直到该设备出现新的远控时间才重新显示，避免同步后立即恢复。
- 窗口跟随：仅识别 `AweSun.exe` 主窗口标题并缓存 PID/句柄，忽略远程设备窗口；通过 `WinEventHook` 响应移动/缩放、最小化/恢复、前台切换和窗口关闭/显示，另有 1 秒低频兜底检查；自动吸附到向日葵主窗口右侧并保持相同高度，主窗口最小化、关闭或未打开时辅助窗口隐藏，主窗口重新打开时恢复显示（手动隐藏除外）。状态文字、窗口位置、高度和置顶状态只在变化时写入；点击向日葵或辅助工具任一方时，会把另一方同步置前。窗口宽度可拖拽调整，默认无间隙贴合。
- 托盘图标：双击显示/隐藏，右键可退出。
- 开机自启：在“设置”中勾选，写入当前用户的 `HKCU\...\Run`；安装包也提供可选的自启任务。

## 限制

- 当前版本向日葵历史中的 `checkCode` 可能为空，新版加密字段 `visitCode` / `key` 不尝试解密；这类验证码请通过顶部手动输入框录入，或从仍以明文保存的旧配置导入。
- 按需求，验证码不加密，明文保存在本地 JSON 文件中。

## 构建与发布

### 自动发布到 GitHub Release

推送形如 `v1.0.0` 的 tag 即可自动触发 `.github/workflows/release.yml`，生成 Release 并附带三类资产：

- `SunloginHelper-<版本>-source.zip`：源码压缩包
- `SunloginHelper-<版本>-setup.exe`：非自包含安装包（需目标电脑已安装 .NET 8 Desktop Runtime，约 2 MB）
- `SunloginHelper-<版本>-setup-selfcontained.exe`：自包含安装包（不依赖运行时，约 63 MB）

```bash
git tag v1.0.0
git push origin v1.0.0
```

也可在 Actions 页面手动运行 `Release` 工作流并填写 tag；tag 不存在时会自动创建。工作流使用内置的 `GITHUB_TOKEN`，无需额外配置密钥。

### 本地构建

本机已安装 Inno Setup 6 和 .NET 8 SDK 时，直接运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Version 1.0.0
```

生成依赖 .NET 8 桌面运行时的非自包含安装包：

```
setup\SunloginHelper-1.0.0-setup.exe
```

如需不依赖运行时的自包含版，加 `-SelfContained`；`-InstallerSuffix` 可避免与上面同名：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Version 1.0.0 -SelfContained -InstallerSuffix "-selfcontained"
```

生成：

```
setup\SunloginHelper-1.0.0-setup-selfcontained.exe
```

中文安装界面所需的 `ChineseSimplified.isl` 已放在 `Installer\Languages\`，不依赖本机或 GitHub Runner 的 Inno Setup 是否自带该语言包。

## 数据与配置

- 设备数据：`%APPDATA%\SunloginHelper\devices.json`
- 应用设置：`%APPDATA%\SunloginHelper\settings.json`
- 异常日志：`%APPDATA%\SunloginHelper\error.log`

默认自动化坐标对应向日葵经典界面：识别码 `(310,340)`、验证码 `(500,340)`、连接按钮 `(672,340)`、左侧“远程协助” `(88,125)`。若客户端版本界面变化，可在“设置”中调整。
