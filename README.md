# RhinE 角色包

给 [RhinE（Audio Archive）](https://github.com/ericzhang12111-cell/RhinE) 用的**角色外观包**集合，附带一个 Windows 图形安装器。

本仓库**只放代码**（主题补丁 + 安装器源码 + 清单）。角色素材体积大，放在 [Releases](https://github.com/AmenoTouka/RhinE-Packs/releases) 里按角色分别下载。

![ANGELINA 预览](docs/preview.jpg)

> **非官方项目**：RhinE 主题由 [ericzhang12111-cell](https://github.com/ericzhang12111-cell) 开发，本仓库只提供适配层，与原作者无隶属关系。

---

## 现在有的角色

| 角色 | 版本 | 需要的主题 | 下载 |
|---|---|---|---|
| **ANGELINA**（《明日方舟》安洁莉娜） | 0.1.3 | RhinE（Audio Archive） | Release 附件 `ANGELINA-RhinE-*.zip` |
| **PERLICA**（《明日方舟：终末地》佩丽卡） | 0.1.0 | RhinE（Audio Archive） | Release 附件 `PERLICA-RhinE-*.zip` |

后续还会加其它角色；每个角色一个 Release 附件，安装器和补丁共用。

---

## 演示

| 01 曲库 · 展室唱片盒 | 02 播放列表 |
|---|---|
| ![](docs/shots/01-library.jpg) | ![](docs/shots/02-playlists.jpg) |

| 03 歌词 · 逐行高亮 | 04 可视化 · 3D 武器环 |
|---|---|
| ![](docs/shots/03-lyrics.jpg) | ![](docs/shots/04-visualizer-3d.jpg) |

| 04 可视化 · 2D 信封环 | 05 在线 · 导入歌单 |
|---|---|
| ![](docs/shots/05-visualizer-2d.jpg) | ![](docs/shots/06-online.jpg) |

装上角色包后，**06 外观 → 预设** 里会多出角色卡片，点一下就能套用整套外壳 / 唱片盒 /
配色 / 壁纸 / 开场动画 / 3D 环（具体卡片以你安装的角色包为准）。

---

## 前置条件

| 项 | 要求 |
|---|---|
| foobar2000 | **v2 x64** |
| 主题 | **RhinE（Audio Archive）** — [下载最新版](https://github.com/ericzhang12111-cell/RhinE/releases) |
| 系统 | Windows 10 / 11（安装器用系统自带的 .NET Framework 4.x，无需另装） |

校验主题版本：

```text
<profile>\themes\audio-archive\VERSION   应为 2.4.x（当前补丁基线 2.4.4）
```

`<profile>` 的位置：

- 安装版：`%APPDATA%\foobar2000-v2`
- 便携版：`<foobar2000 安装目录>\profile`（旁边有 `portable_mode_enabled` 文件）

> ℹ️ 补丁以 **RhinE 2.4.4** 为基线，安装器对 `2.4.x` 系列放行。上游若在更新的 `2.4.x` 中改过被补丁覆盖的 9 个文件，旧补丁可能盖住上游的新改动；重跑前先按维护指南核对上游差异。
>
> ⚠️ **每次更新主题后，都要重新运行一次安装器。** 主题更新会整份覆盖 `themes\audio-archive\js\`，
> 我们改的 9 个补丁文件会被冲掉，界面效果（2D 环、SKYWALKER 徽标、播放列表装饰、壁纸自适应等）随之消失。
> 重跑安装器即恢复；角色包素材、3D 环、个人设置都不会丢。

---

## 安装（推荐：安装器）

1. 到 [Releases](https://github.com/AmenoTouka/RhinE-Packs/releases) 下载**两个**附件：
   - `RhinE-Pack-Installer-*.zip`（安装器）
   - `<角色>-RhinE-*.zip`（角色包，**不要解压**）
2. 解压安装器 zip 到任意位置。
3. 把角色包 zip **原样**拖进 `packs\` 文件夹（或用安装器里的「打开角色目录」）。
4. 双击 `RhinE-Pack-Installer.exe`。它会：
   - 自动定位配置目录（找不到时点「浏览…」选包含 `themes\audio-archive` 的目录）
   - 列出识别到的角色包（名称 / 版本 / 大小 / 3D 环帧数）
5. 勾选要装的角色包 → **安装所选**。
   - foobar2000 在运行时会先询问并关闭
   - 9 个主题脚本会备份到 `<配置目录>\audio-archive-installer-backup\<时间戳>\`
6. 打开 foobar2000：
   - **06 外观 → 06 预设 → 角色包** → 选角色
   - 页头徽标：套用角色预设后会自动设置（ANGELINA 是 `SKYWALKER`，PERLICA 是 `ENDFIELD`）
   - 3D 环：**04 可视化**页面，按 `R` 或 **06 外观 → 可视化环** 切到 **3D**

### 命令行（可选）

```text
RhinE-Pack-Installer.exe --selftest  <profile> <out.txt>
RhinE-Pack-Installer.exe --install   <profile> <id1,id2> <out.txt>
RhinE-Pack-Installer.exe --restore   <profile> <out.txt>
RhinE-Pack-Installer.exe --uninstall <profile> <id1,id2> <out.txt>
```

`--install` 直接安装、不弹窗；执行前请自行关闭 foobar2000。
`--selftest` 检查的是 `<profile>` 里实际安装的 9 个主题脚本，不是安装器自带的 `patches\`。

---

## 手动安装

不使用安装器时，按 `manifests/<角色>/install.json` 里的清单操作：

1. **备份** 9 个目标文件：按清单 `backup` 段列出的路径与备份后缀保存副本。
2. 把角色包解压出来的 `<角色>/` 整个目录复制到 `<配置目录>\audio-archive-packs\<角色>\`，
   确认其中有 `pack.json`。
3. 用 `patches/` 里的 9 个文件覆盖清单 `copies` 段中 `type` 为 `file` 的目标路径。
4. 重启 foobar2000，然后按上面的「06 外观 → 06 预设 → 角色包」套用。

手动安装最容易漏第 3 步——漏了会出现 2D 环变旧样式、3D 环很小、页头没有徽标等半失效状态。

---

## 背景图（壁纸）设置在哪

角色包的壁纸会随屏幕分辨率不同而被裁得不一样，主题里可以自己微调。入口不太好找，步骤如下：

1. 顶部切到 **06 外观**
2. 在左边「页面」组里找到 **「壁纸」** 这一行，点它右边那个显示当前角色名的按钮（形如 `ANGELINA ›`）
3. 右侧会展开壁纸编辑器，最下面是调整项：

| 项 | 可选 | 作用 |
|---|---|---|
| 目标 | 全部 / 曲库 / 播放列表 / 歌词 / 可视化 | 调整作用于哪一页 |
| 适应 | 铺满 / 完整 | 铺满 = 裁切填满；完整 = 整张图都显示 |
| 缩放 | [-] 100% [+] （5% 一档） | 再放大 / 缩小 |
| 水平 | [-] 0% [+] （1% 一档） | 左右移动 |
| 垂直 | [-] 0% [+] （1% 一档） | 上下移动 |
| 重置本页 | — | 清掉当前页的单独设置，回到「全部」的值 |

> 上方预览会跟随「目标」显示对应页面的构图。设置自动保存，重启 foobar2000 后保留。

---
## 主题补丁做了什么

9 个文件覆盖 RhinE 主题的同名脚本（基于 2.4.4）。所有角色共用这一套。

| 文件 | 目标 | 作用 |
|---|---|---|
| `patches/ring.js` | `themes/audio-archive/js/lib/ring.js` | 角色专属 2D 环（ANGELINA 信封、PERLICA 星轨等）；3D 环读取 `scale` 与 PERLICA 外圈星轨；去掉原版环交叉处的白带 |
| `patches/signal.js` | `themes/audio-archive/js/signal.js` | 3D 环尺寸上限乘以 `ring.json` 的 `scale`（默认 560 dp） |
| `patches/fx.js` | `themes/audio-archive/js/fx.js` | 关闭开场橙色覆盖滤镜（`FILM_ACCENT` 门控） |
| `patches/manager.js` | `themes/audio-archive/js/manager.js` | 播放列表左下角装饰（`deco`）；切换角色包时清理上一套 |
| `patches/archive.js` | `themes/audio-archive/js/archive.js` | 去掉曲库面板图片左缘的标记竖线 |
| `patches/emblem.js` | `themes/audio-archive/js/lib/emblem.js` | 新增 `SKYWALKER`、`ENDFIELD` 矢量页头徽标 |
| `patches/bus.js` | `themes/audio-archive/js/lib/bus.js` | 注册 `SKYWALKER`、`ENDFIELD`（基线为 2.4.4，保留上游 QQ 歌词源） |
| `patches/style.js` | `themes/audio-archive/js/style.js` | 06 外观 → 壁纸编辑器：目标 / 适应 / 缩放 / 水平 / 垂直 / 重置本页 |
| `patches/wallpaper.js` | `themes/audio-archive/js/lib/wallpaper.js` | 壁纸自适应绘制：铺满或完整、按页面独立缩放与位移、焦点锚定 |

> `ring.js` 与 `signal.js` 必须**成对**安装：缺 `signal.js` 时角色包的 3D 环会明显偏小。

---

## 更新与回滚

| 场景 | 做法 |
|---|---|
| **更新主题（重要）** | 主题升级会**整份覆盖** `themes\audio-archive\js\`，9 个补丁全部被冲掉（徽标/2D 环/装饰/壁纸自适应都会消失）→ **必须重新运行一次安装器**，勾选角色包点「安装所选」。角色包素材、3D 环帧、个人设置都不受影响 |
| 回滚补丁 | 安装器里点「**还原最近备份**」，从最近一次包含主题脚本的安装备份恢复 9 个脚本与设置（卸载备份不参与） |
| 删除角色包 | 安装器下半部分勾选 →「删除所选」（移到备份目录，不是永久删除） |
| 补丁改坏了 | 备份目录：`<配置目录>\audio-archive-installer-backup\<时间戳>\` |

---

## 仓库结构

```text
README.md                     本文件
LICENSE                       代码部分（MIT）
NOTICE.md                     上游版权 + 素材使用条款
patches/                      9 个主题补丁（所有角色共用）
manifests/<角色>/              install.json（安装清单）+ pack.json（角色包元数据）
installer/src/Installer.cs    安装器源码（C# WinForms，单文件）
installer/build.ps1           编译脚本
installer/README.md           编译说明
docs/preview.jpg              预览图
docs/shots/                  演示截图（曲库 / 播放列表 / 歌词 / 可视化 / 预设）
```

角色素材（壁纸、开场动画帧、3D 环帧）不进仓库，只在 Release 附件里分发。

---

## 自己编译安装器

```powershell
cd installer
powershell -ExecutionPolicy Bypass -File build.ps1
```

需要 .NET Framework 4.x 的 `csc.exe`（Windows 自带）。详见 [installer/README.md](installer/README.md)。

---

## 版权

| 部分 | 授权 |
|---|---|
| `patches/`、`installer/`（代码） | **MIT**，见 [LICENSE](LICENSE)。基于 RhinE 主题（MIT，版权归 Audio Archive Authors） |
| 角色素材（Release 里的图片/帧） | **仅限非商业同人使用**，版权归原画师与鹰角网络所有，见 [NOTICE.md](NOTICE.md) |

**禁止任何形式的售卖或商业分发。**

如果权利人对此处分发有异议，请开 Issue 说明，我们会立即移除相关内容。
