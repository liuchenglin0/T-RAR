# T-RAR 1.0.0 测试报告

测试日期：2026-12-02
测试环境：Windows 11 企业版 26100 / x64 / 2048×1152
运行时：.NET Framework 4.8
自带引擎：7-Zip 26.06（GNU LGPL）
RAR 引擎：librar5.dll（rars 0.13.2，Apache-2.0）

## 1. 引擎集成测试

命令：build\EngineTests.exe（源码 tests/EngineTests.cs）

结果：15 项全部通过

覆盖：

- 原生 RAR5 创建（中文路径、空文件夹、空文件），校验 8 字节 RAR5 签名
- 原生 RAR5 压缩：200 KB 可压缩数据生成约 571 B 压缩包，Method = v6:m3
- 原生 RAR5 列表、文件/文件夹计数、中文条目名
- 原生 RAR5 解压及 SHA-256 比对
- 原生 RAR5 完整性测试（7-Zip 校验）
- 仅解压勾选的单个文件 / 勾选的文件夹
- 原生 RAR5 加密：密码 + 加密文件名，列表/测试/解压均需密码
- 原生 RAR5 分卷：生成 .part01.rar，7-Zip 测试通过
- 原生 RAR5 拒绝追加模式（当前版本不支持直接修改）
- ZIP / 7Z / TAR 创建、列出、解压、测试
- GZ 单文件创建、解压
- ZIP 追加文件、删除条目

    PASSED: 15   FAILED: 0

## 2. librar5.dll 架构

- 原生 DLL：src/Native/librar5/target/release/librar5.dll，约 10.8 MB
- 导出函数：
  - CreateArchive(manifestPath, ProgressCallback, user)
  - TRarGetLastError(buffer, capacity)
- T-RAR 通过 P/Invoke 调用；清单为二进制，包含压缩包路径、级别、密码、分卷、恢复记录、固实、注释和逐项文件
- DLL 内部使用 rars 0.13.2（Apache-2.0）RAR5 编码器，写入 RAR5 文件头、压缩数据、CRC32 与结束头
- 不依赖 WinRAR，不调用、不包含 rar.exe

## 3. 界面与原生 RAR 测试

| 场景 | 结果 |
| --- | --- |
| 启动 / 空状态 / 侧栏“librar5.dll · 原生压缩”状态 | 通过 |
| 新建压缩包对话框：RAR 级别/分卷/恢复/密码/固实/注释均可用 | 通过 |
| 通过 quick-add 创建 RAR（压缩测试 330,000 B → 228 B） | 通过，Method = v6:m3:512K |
| 通过 quick-add 创建中文文件夹 RAR，空文件夹保留 | 通过，7-Zip 测试无错误 |
| 打开 RAR，列表、信息面板、压缩率、状态栏 | 通过 |
| 一键解压 RAR | 通过，SHA-256 一致 |
| RAR 密码、加密文件名、分卷、恢复记录、固实、注释 | 通过（引擎测试） |
| RAR 追加/删除/修复入口 | 按设计提示暂不支持，不会误操作 |
| 设置对话框：librar5.dll 说明、7-Zip 路径 | 通过 |
| 关于对话框：RAR5/librar5 与第三方许可说明 | 通过 |

## 4. 文件图标与右键菜单

安装程序默认勾选“关联压缩包并使用 T-RAR 图标”。

- 图标方案：采用 New7z（outsideoftime/new-7z，MIT）8 种独立格式图标
- 图标文件：icons\archive-{rar,zip,7z,tar,gz,bz2,xz,iso}.ico，程序内使用 icons\new7z\*.png
- 注册位置：
  - HKLM\SOFTWARE\Classes\TRAR.{Rar,Zip,SevenZip,Tar,GZip,BZip2,Xz,Iso}\DefaultIcon
  - HKLM\SOFTWARE\Classes\.{rar,zip,7z,tar,gz,bz2,xz,iso}\DefaultIcon
  - HKLM\SOFTWARE\Classes\SystemFileAssociations\.{rar,zip,7z,tar,gz,bz2,xz,iso}\DefaultIcon
- SHGetFileInfo 验证 .rar 显示 New7z 红色 RAR 图标；.gz/.iso 等关联已注册
- 使用 SHGetFileInfo 验证 .rar 文件图标为紫色 RAR 风格层叠图标
- 右键二级菜单：
  - T-RAR 压缩：添加到压缩文件…、添加到同名压缩包
  - T-RAR 解压：解压文件…、解压到当前文件夹、解压到同名文件夹、测试压缩文件
- 注册表命令均已验证指向 T-RAR.exe 且参数正确

## 5. 安装 / 卸载测试

### 静默安装

    T-RAR-Setup-1.0.0.exe /S /DIR=D:\harness\...\build\trar-native2

- 退出码 0
- 安装目录包含 T-RAR.exe、librar5.dll、Uninstall.exe、engine、icons、LICENSES、README
- 创建卸载注册表项（DisplayName=T-RAR，Publisher=JackyLau）
- 创建桌面与开始菜单快捷方式
- 注册右键菜单、8 种扩展名关联与 New7z 图标
- 图标 shell 验证通过

### 卸载

    "安装目录\Uninstall.exe" /S

- 退出码 0
- 安装目录、卸载注册表项、AppKey、快捷方式移除
- TRAR.* ProgID、右键菜单、扩展名 DefaultIcon 移除
- 原 .rar 默认关联恢复
- 用户配置默认保留

## 6. 便携版测试

- 解压 ZIP 后运行，检测到 portable.flag
- 配置写入便携目录\data\settings.ini
- 不写 HKLM、不创建快捷方式
- --register-shell 注册 HKCU 右键菜单、关联和图标；--unregister-shell 移除

## 7. 已知限制与授权提示

- RAR 暂不支持直接向已有压缩包追加、删除包内文件、修复
- 安装程序需要管理员权限；未做数字签名，SmartScreen 可能提示未知发布者
- RAR 是 RARLAB 的商标与专有格式；RARLAB 曾表示逆向实现 RAR 压缩可能违反其许可协议
- librar5.dll 使用 Apache-2.0 的 rars，但分发 RAR 压缩功能前请自行确认 RARLAB 授权要求
- 转换大压缩包会占用临时目录空间（完成后清理）

## 8. 复现构建与测试

    cd D:\harness\T-RAR
    powershell -ExecutionPolicy Bypass -File .\build.ps1
    build\EngineTests.exe

构建输出：

- dist\T-RAR-Setup-1.0.0.exe
- dist\T-RAR-Portable-1.0.0.zip


## 9. 图片压缩与 MD5

- 主工具栏新增“图片压缩”“MD5验证”两个入口
- 图片压缩测试：1600×1000 JPEG 181,883 B → 61,674 B，输出尺寸 1280×800
- PNG 输出未变小时按“仅保留更小的文件”跳过
- MD5 测试值与 PowerShell Get-FileHash -Algorithm MD5 完全一致
- 支持常见 JPG / PNG / BMP；原图不被修改


## 10. Win7 兼容性

- 应用/安装程序 manifest 增加 Windows 7 supportedOS GUID
- librar5.dll 使用 Rust x86_64-win7-windows-gnu 目标构建，已去除 api-ms-win-core-synch-l1-2-0、bcryptprimitives 等 Win8+ 依赖
- 在 Windows 11 上使用该 DLL 完成 RAR5 压缩测试（330,000 B → 228 B，Method m3）
- 7-Zip 26.06 官方支持 Windows 7
- Win7 实机仍需验证；前置条件：SP1、.NET 4.8、UCRT、SHA-2 更新
