T-RAR 1.0.0
Copyright © 2026 JackyLau 版权所有

一款由 JackyLau 出品的 Windows 桌面压缩工具。界面参考 360 压缩的布局与操作习惯，
默认使用 RAR5 原生压缩，兼容 ZIP / 7Z / TAR / GZ / BZ2 / XZ 等常用格式。

主要功能
--------
· 打开并浏览 RAR、ZIP、7Z、TAR、GZ、TGZ、BZ2、XZ、CAB、ISO、ARJ、LZH、Z、ZST 等格式
· 解压全部 / 解压选中项目 / 一键解压到同名文件夹
· 新建 RAR（默认，原生压缩）、ZIP、7Z、TAR、GZ、BZ2、XZ 压缩包
· RAR / ZIP / 7Z 支持压缩级别、分卷、密码、加密文件名、固实压缩、注释
· 向已有 ZIP / 7Z 追加文件，删除 ZIP / 7Z 内项目（RAR 暂不支持修改）
· 完整性测试（RAR 修复暂不支持）
· 压缩包转换（RAR / ZIP / 7Z 之间一键转换）
· 拖拽打开 / 拖拽追加，资源管理器右键菜单：
    T-RAR 压缩 → 添加到压缩文件…、添加到同名压缩包
    T-RAR 解压 → 解压文件…、解压到当前文件夹、解压到同名文件夹、测试压缩文件
· RAR / ZIP / 7Z / TAR / GZ / BZ2 / XZ / ISO 使用 New7z 独立格式图标（MIT，安装时默认关联）
· 批量压缩、批量解压、压缩包信息面板
· 图片批量压缩（JPG / PNG / BMP，质量与尺寸可调）
· 文件 MD5 计算与比对
· 便携版与安装版，配置自动保存在对应位置

RAR 引擎说明（重要）
----------------------
T-RAR 通过自带的 librar5.dll 提供 RAR5 写入与压缩，不依赖 WinRAR，
也不需要 rar.exe。

  · librar5.dll 导出 CreateArchive()，由 T-RAR 调用
  · 使用 rars 0.13.2（Apache-2.0）RAR5 编码器
  · 生成标准 RAR5，WinRAR / 7-Zip 均可正常打开
  · 支持压缩级别 0-5、密码、加密文件名、分卷、恢复记录、固实压缩、注释
  · 支持中文路径与空文件夹
  · 暂不支持直接向已有 RAR 追加、删除包内项目或修复 RAR

RAR 是 RARLAB 的商标与专有格式。RARLAB 曾表示逆向实现 RAR 压缩
可能违反其许可协议；rars 是独立的 Apache-2.0 实现，分发前请由
自行确认 RARLAB 的授权要求。本软件不包含 WinRAR / rar.exe。

7-Zip 以 GNU LGPL 分发，版权归 Igor Pavlov 所有。
压缩文件图标来自 New7z（MIT，Copyright © 2026 王国梁）。详见 LICENSES 目录。

## 常见问题：RAR 压缩率显示 0.0%

1. 确认安装目录中存在 `librar5.dll`（约 10.8 MB）。旧版 1.46 MB 安装包是存储模式，不会压缩。
2. 压缩级别不能选“存储（不压缩）”，请选择“标准”或更高。
3. 已压缩过的文件（JPG / PNG / MP4 / DOCX / XLSX / ZIP / 7Z）再压缩通常就是 0.0%，这是正常的。
4. 用 7-Zip 查看实际方法：

      7z l -slt 你的文件.rar

   - `Method = v6:...:m0`：存储，未压缩
   - `Method = v6:...:m3`：RAR5 压缩；此时 0.0% 说明源文件不可压缩

5. 旧版设置可能把 `Level=0` 写入 `%APPDATA%\JackyLau\T-RAR\settings.ini`；当前版本会自动迁移为 3。若仍为 0，删除该配置文件后重启。

### 便携版/安装后图标不显示

Windows 11 的 .zip 默认应用通常是“CompressedFolder”（黄色拉链文件夹图标），
用户级 UserChoice 会覆盖 T-RAR 写入的图标。便携版默认不写注册表，也不会
修改 UserChoice。要显示 New7z 的 T-RAR 图标：

1. 右键 .zip / .rar → 打开方式 → 选择 T-RAR → 始终使用；
2. 或在 Windows 设置 → 默认应用 中把 .zip / .rar 设为 T-RAR；
3. 设置 → “注册/修复图标与菜单”会注册 HKCU 菜单和类，但不能绕过 Windows 的
   UserChoice。

.rar 如果默认程序是 WinRAR，同理需改为 T-RAR。

### Windows 11 右键菜单没有 T-RAR 子菜单

Windows 11 新版右键菜单不加载注册表级联菜单（SubCommands / ExtendedSubCommandsKey），
这是系统限制，不是 T-RAR 菜单写错。两种方式：

1. 临时：右键 → **显示更多选项**，在经典菜单中可看到 T-RAR 压缩/解压子菜单；
2. 永久：T-RAR 设置 → 勾选 **使用经典右键菜单**，重启资源管理器后生效。
   便携版首次启动也会询问是否启用；会改变所有文件的右键菜单样式，可随时关闭。

安装版
------
安装程序支持：
  T-RAR-Setup-1.0.0.exe             图形安装
  T-RAR-Setup-1.0.0.exe /S          静默安装
  T-RAR-Setup-1.0.0.exe /S /DIR=D:\Tools\JackyLau  指定目录
卸载：
  “设置 → 应用 → 已安装的应用”中卸载，或运行安装目录中的 Uninstall.exe

便携版
------
便携版目录中包含 portable.flag，程序会把配置和最近记录保存在 data\settings.ini，
不写入注册表，不创建快捷方式。可直接复制到 U 盘或任意目录运行。
如需为当前用户注册右键菜单，可运行：
  T-RAR.exe --register-shell
移除：
  T-RAR.exe --unregister-shell

命令行
------
  T-RAR.exe "D:\path\archive.rar"     打开压缩包
  T-RAR.exe --add "D:\path\file.txt"   打开新建压缩包对话框
  T-RAR.exe --quick-add "D:\path\file" 直接创建同名压缩包（默认 RAR）
  T-RAR.exe --extract "D:\path\a.rar"  直接解压到同名文件夹
  T-RAR.exe --extract-here "D:\path\a.rar"  解压到压缩包所在目录
  T-RAR.exe --extract-ui "D:\path\a.rar"    打开解压选项对话框
  T-RAR.exe --test "D:\path\a.rar"     测试压缩包
  T-RAR.exe --convert "D:\path\a.rar" 打开压缩包转换对话框
  T-RAR.exe --settings                 打开设置
  T-RAR.exe --version                  显示版本

系统要求
--------
Windows 11 / Windows 10 x64：.NET Framework 4.8。
Windows 7 SP1 x64：需 .NET 4.8、UCRT KB2999226、SHA-2 KB4474419/KB4490628；仅支持 x64。
显示分辨率建议 1280×720 以上。

数据与隐私
----------
本软件不包含云查杀、联网扫描、广告或遥测功能。所有压缩/解压操作均在本机完成。
