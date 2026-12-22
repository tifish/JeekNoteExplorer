# JeekNoteExplorer

[English](README.md) | 简体中文

轻量、键盘优先的 **Windows 笔记目录浏览器**：实时监控本地笔记文件夹，以可过滤的树形列表展示笔记，常驻系统托盘并通过全局热键（默认 ``Alt+` ``）一键呼出，在复制、移动和重命名时自动同步处理配套 `.assets` 资源目录。

**下载**：[Windows 一键安装 (install.cmd)](https://cnb.cool/tifish-dev/JeekNoteExplorer/-/releases/download/latest/install.cmd) | [Windows 便携版 (zip)](https://cnb.cool/tifish-dev/JeekNoteExplorer/-/releases/download/latest/JeekNoteExplorer-win-x64.zip)

## 核心特色

### 极速树形过滤与全键盘操作
- **全局热键，用完即隐**：常驻系统托盘，默认 ``Alt+` `` 呼出（可在 `Ctrl+Alt+S` 设置中修改）；`Esc` 清空过滤后隐藏窗口，关闭窗口自动收进托盘。
- **中英文与拼音首字母过滤**：输入文件名或中文拼音首字母即可即时过滤全树；取消勾选 **Filter all** 可仅过滤当前项同级节点。
- **高效快捷键操作**：方向键与 `PageUp`/`PageDown` 导航、`Enter` 打开文件或进入目录、`Ctrl+N` 新建笔记、`F7` 新建文件夹、`F2` 重命名、`Delete` 移至回收站、`Ctrl+C/X/V` 复制剪切粘贴、`F5`/`Ctrl+R` 重新扫描。

### 智能 Markdown 资源联动与模板
- **配套资源目录自动联动**：复制笔记时自动携带同级 `<同名>.assets` 目录；剪切时若资源目录归属该笔记则一并移动（若有其他同名文件共享资源，则移动笔记并复制共享资源）；重命名 Markdown 文件时自动更新对应资源目录与正文引用。
- **清爽目录视图**：自动隐藏点前缀隐藏项与 `.assets` / `_files` 配套目录，显示目录链接但不递归穿透目标。
- **新建文件模板**：在 `NewFiles/` 目录放置模板文件（如 `.md`、`.txt`），新建对应后缀笔记时自动套用。

### 原生 AOT、绿色便携与内置 MCP
- **免装运行库、灵活存储**：基于 Avalonia + Native AOT 编译，无需安装 .NET 运行时；支持默认（AppData）、便携（程序旁 `Config/`）与自定义配置目录，外部配置变更自动静默重载。
- **双源自动更新**：支持手动、启动时与定时检查更新，自动从腾讯 CNB / GitHub 双源校验并静默升级。
- **内置 MCP 接口**：随包提供 `JeekNoteExplorerMcp.exe`（`--surface product`），通过 Windows 命名管道暴露 `get_status`、`show_window` 与 `search_notes`。

## 开发与许可

需要 .NET 10 SDK、Visual Studio C++ 桌面开发工作负载与 Windows SDK。

```cmd
git clone --recurse-submodules https://github.com/tifish/JeekNoteExplorer.git
cd JeekNoteExplorer
Run.cmd Debug
Publish.cmd
```

许可证：[Apache-2.0](LICENSE)
