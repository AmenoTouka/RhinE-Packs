# 编译安装器

安装器是**单个 C# 文件**（WinForms），用 Windows 自带的 .NET Framework 4.x 编译器即可构建，不需要安装 Visual Studio 或 .NET SDK。

## 一键编译

```powershell
cd installer
powershell -ExecutionPolicy Bypass -File build.ps1
```

产物：`installer/dist/RhinE-Pack-Installer.exe`（约 37.5 KB）。

## 手动编译

```bat
csc /nologo /target:winexe ^
    /out:dist\RhinE-Pack-Installer.exe ^
    /r:System.Web.Extensions.dll ^
    /r:System.IO.Compression.dll ^
    /r:System.IO.Compression.FileSystem.dll ^
    /r:System.Windows.Forms.dll ^
    /r:System.Drawing.dll ^
    src\Installer.cs
```

`csc.exe` 的位置：

```text
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

## 依赖说明

| 引用 | 用途 |
|---|---|
| `System.Windows.Forms` / `System.Drawing` | 界面 |
| `System.IO.Compression(.FileSystem)` | 读角色包 zip（`ZipFile.OpenRead`） |
| `System.Web.Extensions` | `JavaScriptSerializer` 解析 `pack.json` / 设置文件 |

全部是 .NET Framework 4.x 自带程序集，因此**目标机器无需安装任何运行库**。

## 校验

编译后可用安装器的自检命令验证：

```text
RhinE-Pack-Installer.exe --selftest <profile> out.txt
```

自检读取 `<profile>\themes\audio-archive\js\` 中实际安装的 9 个脚本并检查 marker；安装器自带的 `patches\` 只用于安装，不参与自检结论。

或带参数跑一次自检（需要 1 个参数 = foobar2000 配置目录）：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Verify "$env:APPDATA\foobar2000-v2"
```

## 注意

- 源码为**单文件**，便于审查；没有混淆、没有外部依赖。
- 发布时请把 `patches\` 和空 `packs\` 目录与 exe 放在一起，否则安装器无法工作（详见根目录 README）。
- 窗口高度缩小时出现竖向滚动条，支持鼠标滚轮上下滚动查看底部按钮与日志；指针在可滚动的日志/列表上时优先滚它们。
