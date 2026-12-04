# T-RAR

**简体中文** · [English](README.en.md)

JackyLau 出品的 Windows 桌面压缩工具，界面参考 360 压缩的操作布局，
默认使用 RAR5 原生压缩，兼容 ZIP / 7Z / TAR / GZ / BZ2 / XZ 等常用格式。

- 版权：© 2026 JackyLau 版权所有
- 版本：1.0.0
- 技术栈：C# / .NET Framework 4.8 / WinForms（无第三方运行时依赖）
- 引擎：7-Zip 26.06（随包分发，GNU LGPL）；librar5.dll（rars RAR5 编码器，Apache-2.0）

## 界面预览

![空状态与最近打开](docs/screenshots/01-empty.png)

![浏览压缩包](docs/screenshots/02-open-archive.png)

![新建压缩包](docs/screenshots/03-compress-dialog.png)

![安装程序](docs/screenshots/07-setup-welcome.png)

## 交付物

| 文件 | 说明 |
| --- | --- |
| dist/T-RAR-Setup-1.0.0.exe | 安装版（图形安装 / 静默安装 / 卸载） |
| dist/T-RAR-Portable-1.0.0.zip | 便携版（解压即用，配置写入 data 目录） |
| dist/T-RAR-Portable-1.0.0/ | 便携版解压后的目录（测试用） |

## 功能

- 打开 / 浏览 RAR、ZIP、7Z、TAR、GZ、TGZ、BZ2、XZ、CAB、ISO、ARJ、LZH、Z、ZST
- 解压全部、解压选中、一键解压到同名文件夹、拖拽打开/追加
- 新建 RAR（默认，原生压缩）、ZIP、7Z、TAR、GZ、BZ2、XZ
- RAR / ZIP / 7Z 压缩级别、分卷、密码、加密文件名、固实压缩、注释
- 向已有 ZIP / 7Z 追加、删除包内项目；RAR 暂不支持修改
- 完整性测试（RAR 修复暂不支持）
- 压缩包转换（RAR / ZIP / 7Z）
- 批量压缩、批量解压、信息面板、最近打开、搜索
- 图片批量压缩（JPG / PNG / BMP，质量与最长边可调）
- 文件 MD5 计算、复制与期望值比对
- RAR / ZIP / 7Z / TAR 使用 RAR 风格文件图标；右键二级菜单
- 安装版：桌面/开始菜单快捷方式、右键菜单、默认关联压缩包并显示 T-RAR 图标、标准卸载
- 便携版：portable.flag 检测、配置保存在 data\settings.ini、HKCU 右键菜单/图标注册

界面不包含云查杀、联网扫描、广告或遥测。

## 源码结构

    src/App/
      Program.cs                 入口、命令行、异常处理
      MainForm.cs                主窗口、打开/解压/压缩/删除/测试/转换等流程
      Theme.cs / VectorIcons.cs  主题、矢量图标、文件类型图标
      Controls/                  自绘列表、侧栏、空状态、路径栏、信息面板
      Dialogs/                   压缩、解压、转换、设置、关于
      Engine/                    7z 调用、librar5 P/Invoke、列表解析、配置
    src/Native/librar5/
      Cargo.toml                 librar5.dll（Rust cdylib）
      src/lib.rs                 CreateArchive() / RAR5 编码调用
    src/Setup/
      Setup.cs                   安装/卸载 UI、注册表、快捷方式、载荷解压
      setup.manifest             requireAdministrator
    build.ps1                    一键构建
    tests/EngineTests.cs         引擎集成测试（15 项）

## 系统兼容性

| 系统 | 支持 | 前置条件 |
|---|---|---|
| Windows 11 x64 | 支持 | .NET Framework 4.8 |
| Windows 10 x64 | 支持 | .NET Framework 4.8 |
| Windows 7 SP1 x64 | 兼容构建 | .NET 4.8、UCRT KB2999226、SHA-2 KB4474419/KB4490628 |
| Windows 7 32 位 | 不支持 | 仅提供 x64 |

- Windows 7 使用经典右键菜单；T-RAR 的二级菜单可用
- 7-Zip 26.06 官方支持 Windows 7
- librar5.dll 使用 Rust x86_64-win7-windows-gnu 目标构建，已去除 Win8+ 专用 API 依赖
- Windows 7 已停止官方支持，建议仅在受控内网/测试环境使用

## 构建

构建环境：Windows 10/11 x64、.NET Framework 4.8、
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe；
构建 librar5.dll 需要 Rust 1.89+ / cargo（已有 DLL 时可跳过）。

    cd D:\harness\T-RAR
    powershell -ExecutionPolicy Bypass -File .\build.ps1

构建过程：

1. 用 csc 编译主程序到 build/payload/
2. 复制 assets/engine（7z.exe、7z.dll、7-Zip 许可）
3. 生成 src/Setup/payload.zip 并作为资源嵌入安装程序
4. 编译 librar5.dll（或复用已有 DLL）
5. 编译 dist/T-RAR-Setup-1.0.0.exe
6. 生成便携版目录与 ZIP

## 测试

    csc /nologo /target:exe /codepage:65001 /out:build\EngineTests.exe ^
      /reference:System.dll /reference:System.Core.dll /reference:System.Security.dll ^
      tests\EngineTests.cs src\App\Engine\ArchiveModels.cs ^
      src\App\Engine\ProcessRunner.cs src\App\Engine\ArchiveEngine.cs ^
      src\App\Engine\Rar5Writer.cs src\App\Engine\Rar5Native.cs
    build\EngineTests.exe

安装/卸载测试：

    dist\T-RAR-Setup-1.0.0.exe /S /DIR=D:\Tools\JackyLau
    "D:\Tools\JackyLau\Uninstall.exe" /S

详见 docs/TEST-REPORT.md。

## RAR 引擎与许可（重要）

T-RAR 通过 **librar5.dll** 提供 RAR5 写入与压缩：

- 导出 `CreateArchive()`，T-RAR 通过 P/Invoke 调用
- 基于 [rars](https://github.com/bitplane/rars) 0.13.2（Apache-2.0）RAR5 编码器
- 支持压缩级别 0-5、密码、加密文件名、分卷、恢复记录、固实压缩、注释
- 不依赖 WinRAR，不调用、不包含 rar.exe
- RAR 暂不支持直接追加、删除、修复；需要修改时请解压后重建

RAR 是 RARLAB 的商标与专有格式。RARLAB 曾公开表示，逆向实现 RAR
压缩格式可能违反其许可协议。rars 是独立的 Apache-2.0 实现，但分发
RAR 压缩功能前，请自行确认 RARLAB 的授权要求。

7-Zip 以 GNU LGPL 分发，版权归 Igor Pavlov 所有；详见包内 LICENSES 目录。
rars 许可证全文见 `LICENSES/rars-Apache-2.0.txt`。

## 常见问题：RAR 压缩率显示 0.0%

1. 确认安装目录中存在 `librar5.dll`（约 10.8 MB）。旧版 1.46 MB 安装包是存储模式，不会压缩。
2. 压缩级别不能选“存储（不压缩）”，请选择“标准”或更高。
3. 已压缩过的文件（JPG / PNG / MP4 / DOCX / XLSX / ZIP / 7Z）再压缩通常就是 0.0%，这是正常的。
4. 用 7-Zip 查看实际方法：

      7z l -slt 你的文件.rar

   - `Method = v6:...:m0`：存储，未压缩
   - `Method = v6:...:m3`：RAR5 压缩；此时 0.0% 说明源文件不可压缩

5. 旧版设置可能把 `Level=0` 写入 `%APPDATA%\JackyLau\T-RAR\settings.ini`；当前版本会自动迁移为 3。若仍为 0，删除该配置文件后重启。

## 文件图标

.rar / .zip / .7z / .tar / .gz / .bz2 / .xz / .iso 使用 [New7z](https://github.com/outsideoftime/new-7z)
的独立格式图标（MIT，Copyright © 2026 王国梁），安装时注册到对应关联，
程序内的压缩包列表/信息面板/最近打开也使用同一套图标。

New7z 图标许可证见 `LICENSES/New7z-MIT.txt`，归属说明见
`LICENSES/New7z-Icon-Notice.txt`。New7z 与本软件无隶属关系。

#### Windows 11 右键菜单没有 T-RAR 子菜单

Windows 11 新版右键菜单不加载注册表级联菜单（SubCommands / ExtendedSubCommandsKey），
这是系统限制，不是 T-RAR 菜单写错。两种方式：

1. 临时：右键 → **显示更多选项**，在经典菜单中可看到 T-RAR 压缩/解压子菜单；
2. 永久：T-RAR 设置 → 勾选 **使用经典右键菜单**，重启资源管理器后生效。
   便携版首次启动也会询问是否启用；会改变所有文件的右键菜单样式，可随时关闭。

## 便携版/安装后图标不显示

Windows 11 的 .zip 默认应用通常是“CompressedFolder”（黄色拉链文件夹图标），
用户级 UserChoice 会覆盖 T-RAR 写入的图标。便携版默认不写注册表，也不会
修改 UserChoice。要显示 New7z 的 T-RAR 图标：

1. 右键 .zip / .rar → 打开方式 → 选择 T-RAR → 始终使用；
2. 或在 Windows 设置 → 默认应用 中把 .zip / .rar 设为 T-RAR；
3. 设置 → “注册/修复图标与菜单”会注册 HKCU 菜单和类，但不能绕过 Windows 的
   UserChoice。

.rar 如果默认程序是 WinRAR，同理需改为 T-RAR。

## 便携版

portable.flag 存在时：

- 配置目录：程序目录\data
- 不写 HKLM，不创建快捷方式
- 可手动执行 T-RAR.exe --register-shell 注册当前用户右键菜单（HKCU）
- 执行 --unregister-shell 移除

## 已知限制

- 未做代码签名，Windows SmartScreen 可能提示“未知发布者”
- 安装程序需要管理员权限（写 Program Files 与 HKLM）
- 仅提供 x64 构建；Windows 7 需 SP1 与上述补丁
- 分卷压缩包需从第一卷（.part1.rar / .001）打开
- RAR 暂不支持直接追加、删除、修复；RAR 格式授权请遵循 RARLAB 许可

## 版权

© 2026 JackyLau 版权所有。

本软件由 JackyLau 独立开发与维护。未经版权所有者书面许可，不得对外销售
或用于商业用途。第三方组件遵循各自许可：

- 7-Zip（7z.exe / 7z.dll）：GNU LGPL，Copyright © Igor Pavlov
- rars 0.13.2（RAR5 编码器）：Apache-2.0
- New7z 压缩文件图标：MIT，Copyright © 2026 王国梁

“RAR”和“WinRAR”是 RARLAB 的商标，本软件与 RARLAB 无隶属关系。
