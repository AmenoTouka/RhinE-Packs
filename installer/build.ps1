# 编译 RhinE-Pack-Installer
# 用法：powershell -ExecutionPolicy Bypass -File build.ps1
#      powershell -ExecutionPolicy Bypass -File build.ps1 -Verify <profile>

param(
    [string]$Verify = ''
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $here 'src\Installer.cs'
$dist = Join-Path $here 'dist'
$out  = Join-Path $dist 'RhinE-Pack-Installer.exe'

if (-not (Test-Path $src)) { throw "找不到源码：$src" }

$csc = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $csc) { throw '找不到 csc.exe（需要 .NET Framework 4.x，Windows 自带）' }

New-Item -ItemType Directory -Force -Path $dist | Out-Null

$cscArgs = @(
    '/nologo', '/target:winexe', "/out:$out",
    '/r:System.Web.Extensions.dll',
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Drawing.dll',
    $src
)

Write-Host "编译 $src" -ForegroundColor Cyan
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "编译失败（退出码 $LASTEXITCODE）" }

$size = [math]::Round((Get-Item $out).Length / 1KB, 1)
Write-Host "✅ 完成：$out（$size KB）" -ForegroundColor Green

# 发布辅助：把 patches 和空 packs 目录放到 dist 里，形成可直接打包的结构
$patchesSrc = Join-Path (Split-Path -Parent $here) 'patches'
if (Test-Path $patchesSrc) {
    New-Item -ItemType Directory -Force -Path (Join-Path $dist 'patches') | Out-Null
    Copy-Item (Join-Path $patchesSrc '*.js') (Join-Path $dist 'patches') -Force
    New-Item -ItemType Directory -Force -Path (Join-Path $dist 'packs') | Out-Null
    Write-Host '已把 patches\ 与空 packs\ 复制到 dist\' -ForegroundColor DarkGray
}

if ($Verify) {
    Write-Host "自检：--selftest $Verify" -ForegroundColor Cyan
    & $out --selftest $Verify (Join-Path $dist 'selftest.txt')
    Write-Host "结果：$dist\selftest.txt" -ForegroundColor DarkGray
}
