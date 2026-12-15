# ZhuangFangyiDefect

**庄方宜 · 故障机器人外观替换 MOD**，适用于《Slay the Spire 2》。

本 MOD 将故障机器人的角色形象替换为《明日方舟：终末地》角色“庄方宜”，并重绘全部 **91 张**故障机器人卡牌立绘。仅修改角色外观、界面表现、卡面与相关文本，**不修改卡牌数值、角色机制或游戏平衡**。

## 下载与安装

- 在 [GitHub Releases](https://github.com/AkifuyuKaze/ZhuangFangyi_Defect/releases) 下载最新发布包。
- 或前往 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3856156248) 订阅。

手动安装时，在游戏的 `mods` 目录下新建文件夹 `ZhuangFangyiDefect`，将发布包中的三个文件放进去：

```text
mods/
└── ZhuangFangyiDefect/
    ├── ZhuangFangyiDefect.dll
    ├── ZhuangFangyiDefect.json
    └── ZhuangFangyiDefect.pck
```

典型游戏目录：

```text
...\SteamLibrary\steamapps\common\Slay the Spire 2\mods\
```

无需额外创建 `assets` 文件夹，图片与配置资源均已打包进 PCK。启动游戏后启用 `ZhuangFangyiDefect`。

v1.0.1 起发布包内已自带 `ZhuangFangyiDefect/` 这一层文件夹，解压到 `mods` 即可。保留这层结构的原因：游戏本体对平铺和文件夹两种放法都能加载，但 **STS2 Skin Manager（皮肤切换器）** 只识别 `mods` 下“一个 MOD 一个文件夹”的形式；三件套平铺在 `mods` 根目录时 MOD 本身能正常运行，但不会出现在皮肤切换器的列表里，无法通过面板启停。

## MOD 内容

### 角色外观

- 角色选择界面的庄方宜立绘与背景
- 战斗角色形象及 Spine 动画贴图
- 营地界面的两种角色姿态
- 商店角色立绘
- 孤舟、起始遗物等相关外观
- 部分中文对白与术语调整

### 卡牌立绘

| 稀有度 | 数量 |
|---|---:|
| 基础 | 4 |
| 普通 | 20 |
| 罕见 | 38 |
| 稀有 | 27 |
| 先古 | 2 |
| **合计** | **91** |

卡面以原版构图、功能表达与背景配色为参考，统一重绘为庄方宜主题插画。

## 仓库结构

```text
ZhuangFangyi_Defect/
├── src/                         # C# 源码与 .NET 9 项目
│   ├── ZhuangFangyiDefect.csproj
│   ├── ZhuangFangyiDefect/
│   │   └── SkinMod.cs
│   └── Properties/
│       └── AssemblyInfo.cs
├── pck_src/                     # 需要打入 PCK 的全部资源
│   ├── assets/                  # 110 张 PNG
│   ├── skin_config.json
│   ├── anim_manifest.json
│   ├── characters.json
│   └── guzhou_text_zhs.json
└── manifest/
    └── ZhuangFangyiDefect.json  # 游戏 MOD 清单
```

编译缓存、成品 DLL/PCK 和 ZIP 不纳入 Git 历史，成品通过 Releases 分发。

## 从源码构建

### 1. 环境要求

- Windows
- .NET 9 SDK
- 已安装《Slay the Spire 2》
- GodotPCKExplorer 1.6.0 或兼容版本

当前 MOD 清单的最低游戏版本为 `0.115.0`。

### 2. 编译 DLL

在仓库根目录执行，路径按你的游戏安装位置修改：

```powershell
dotnet build .\src\ZhuangFangyiDefect.csproj -c Release -p:Sts2GameDir="G:\SteamLibrary\steamapps\common\Slay the Spire 2"
```

编译产物位于：

```text
src/bin/Release/net9.0/ZhuangFangyiDefect.dll
```

项目只引用游戏目录中的 `sts2.dll`、`GodotSharp.dll` 和 `0Harmony.dll`，不会复制这些游戏依赖到构建结果。

### 3. 打包 PCK

使用 GodotPCKExplorer 将 `pck_src` 打包：

```powershell
GodotPCKExplorer.Console.exe -p .\pck_src .\release\ZhuangFangyiDefect.pck 3.4.5.1
```

将编译得到的 DLL、`manifest/ZhuangFangyiDefect.json` 和生成的 PCK 放在同一目录，文件名统一为 `ZhuangFangyiDefect`，即可得到三件套发布版。

## 设置页（可选，需要 RitsuLib）

v1.0.2 起本 MOD 支持在 RitsuLib 的设置界面里开关各部分外观。**RitsuLib 不是必需依赖**：没装的话 MOD 照常运行，所有替换默认全开，只是没有设置页。

装了 [RitsuLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3747602295) 并在 MOD 列表里启用后，游戏设置里会多出一页「庄方宜 · 设置」：

| 设置项 | 作用 |
| --- | --- |
| 卡面立绘 | 关闭后 91 张卡面全部恢复原版 |
| 角色立绘 | 关闭后选人、战斗、营地、商店恢复原版形象 |
| 图标与界面 | 关闭后角色图标、地图标记、遗物图标、能量球恢复原版 |
| 立绘缩放 | 0.5× ~ 2.0×，同时作用于战斗、营地、商店立绘 |

设置改动会立即写入 `%APPDATA%\SlayTheSpire2\zhuangfangyi_defect_config.json`，界面上的即时刷新取决于当前界面类型，最稳妥的做法是回主菜单再进一次。

## 兼容性

与其他修改故障机器人角色形象、Spine 动画、卡面或相关文本的 MOD 同时启用时，可能发生资源覆盖或冲突，建议只启用一个同类外观 MOD。

RitsuLib 为可选依赖，不与本 MOD 冲突。

## 素材来源与版权声明

本 MOD 为玩家自发制作的免费、非官方同人外观 MOD，与 Mega Crit 及《明日方舟：终末地》官方均无关联，未获得相关官方授权或背书。

部分角色美术素材来自《明日方舟：终末地》官方公开内容，另有部分美术素材使用 AI 辅助生成并经过筛选与统一调整。《明日方舟：终末地》及相关角色、美术素材的著作权和其他相关权利均归原权利人所有，本仓库不主张对这些第三方素材的所有权，也不对其进行额外许可授权。

相关内容仅用于非商业同人创作与游戏外观展示。若原权利人认为部分内容使用不当，请通过 GitHub Issues 或 Steam 创意工坊评论区联系作者，作者将在核实后尽快移除或替换相关内容。

## 问题反馈

提交 Issue 时，请尽量包含：

1. 游戏版本与 MOD 版本
2. 问题出现的具体界面或战斗场景
3. 截图或错误日志
4. 同时启用的其他 MOD 列表

当前版本：**v1.0.3**
