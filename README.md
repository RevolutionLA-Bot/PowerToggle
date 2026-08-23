# PowerToggle

一个轻量级的 Windows 系统托盘工具，一键切换「高性能」和「节能」模式。

没有花里胡哨的安装向导，不需要管理员权限。就一个托盘图标——左键切换，右键出菜单。

## 功能特点

- **一键切换** — 左键点击托盘图标，在「高性能」和「节能」模式间切换
- **自动创建电源方案** — 首次运行自动创建优化的电源方案（无需手动配置）
- **强制控制屏幕亮度** — 通过 WMI 直接设置显示器亮度，绕过 Windows 亮度滑条覆盖
- **同步电源模式滑条** — 自动同步 Windows 10/11 设置中的电源模式（最佳性能 / 最佳能效）
- **联想 ITS 防护** — 自动检测联想笔记本，定时清理 Intelligent Thermal Solution 进程，防止覆盖电源设置
- **唤醒自动恢复** — 系统从睡眠唤醒后，自动切回高性能模式
- **可自定义亮度** — 右键托盘图标 -> 亮度设置，随时调整
- **代码绘制图标** — 无需外部图标文件，所有内容都内嵌在 exe 中
- **单文件** — 一个 20KB 的 exe，除 .NET Framework 外零依赖

## 截图

```
  系统托盘:
  
  ┌─────────┐  高性能（橙色闪电图标）
  │  ⚡     │  → 亮度 100%, CPU 100%, 永不睡眠
  └─────────┘
  
  ┌─────────┐  节能（绿色叶子图标）
  │  🍃     │  → 亮度 40%, CPU 5%, 30分钟睡眠
  └─────────┘
  
  右键菜单:
  ┌──────────────────────────┐
  │ 当前: 高性能              │
  │──────────────────────────│
  │ 切换模式                  │
  │──────────────────────────│
  │ 亮度设置              ▶  │
  │──────────────────────────│
  │ 关于 PowerToggle          │
  │ 退出                      │
  └──────────────────────────┘
```

## 系统要求

| 要求 | 说明 |
|:-----|:-----|
| **操作系统** | Windows 10 (1709+) 或 Windows 11 |
| **运行环境** | .NET Framework 4.5+（Windows 10 1903+ 已预装） |
| **权限** | 无需管理员权限（安装到 `%LOCALAPPDATA%`） |

> Windows 10 1709 以下版本不支持电源模式滑条同步功能，但电源方案切换和亮度控制仍可正常使用。

## 快速开始

### 方式一：下载 Release 包（推荐）

1. 从 [Releases 页面](../../releases) 下载 `PowerToggle-1.0.zip`
2. 解压 zip 文件
3. **右键 `install.ps1`** -> **使用 PowerShell 运行**
4. 完成！托盘图标立即出现

### 方式二：手动安装

1. 从最新 Release 下载 `PowerToggle.exe`
2. 放到任意位置（例如 `%LOCALAPPDATA%\PowerToggle\`）
3. 双击运行
4. （可选）在启动文件夹中创建快捷方式实现开机自启

## 使用方法

| 操作 | 效果 |
|:-----|:-----|
| **左键点击** 托盘图标 | 切换高性能 / 节能模式 |
| **右键点击** 托盘图标 | 打开菜单 |
| **切换模式**（菜单） | 同左键点击 |
| **亮度设置**（菜单） | 自定义各模式亮度 |
| **退出**（菜单） | 关闭 PowerToggle |

### 切换时发生了什么

**切到高性能：**
1. 激活高性能电源方案（CPU 100%，永不睡眠）
2. 设置 Windows 电源模式滑条为「最佳性能」
3. 通过 WMI 强制设置屏幕亮度为配置值（默认 100%）

**切到节能：**
1. 激活节能电源方案（CPU 5%，30分钟睡眠）
2. 设置 Windows 电源模式滑条为「最佳能效」
3. 通过 WMI 强制设置屏幕亮度为配置值（默认 40%）

### 通知提示

切换模式后会弹出气泡通知，显示当前亮度、电源模式、节能模式状态等信息，**3秒后自动消失**。

## 配置文件

PowerToggle 首次运行时会在安装目录创建 `PowerToggle.ini` 配置文件：

```ini
# PowerToggle 配置文件
# 自动生成 - 可手动修改亮度值

[Schemes]
HighPerfScheme=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
PowerSaverScheme=xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx

[Settings]
# 屏幕亮度百分比 (0-100)
HighBrightness=100
SaverBrightness=40
```

- **Schemes**：自动生成的方案 GUID — 除非你知道自己在做什么，否则不要修改
- **Brightness**：修改后重启 PowerToggle 生效，或直接通过右键菜单调整

## 工作原理

### 电源方案创建
首次运行时，PowerToggle 通过 `powercfg /duplicatescheme` 复制系统内置的高性能和节能方案，然后配置为优化设置。生成的方案 GUID 保存到 `PowerToggle.ini`。

### 亮度控制
Windows 11 的手动亮度滑条会覆盖电源方案中的亮度设置。PowerToggle 使用 WMI `WmiSetBrightness` 方法在硬件层面直接控制显示器亮度，确保亮度始终与所选模式匹配。

### 电源模式滑条同步
Windows 10/11 的「设置 > 系统 > 电源」页面有一个「电源模式」下拉框（最佳性能 / 平衡 / 最佳能效）。PowerToggle 通过 `PowerSetActiveOverlayScheme` API 同步此设置。

### 联想 ITS 防护
联想的 Intelligent Thermal Solution（`ITSPowerMode.exe`）会每隔几秒强制覆盖电源设置。在联想电脑上，PowerToggle 每 3 秒自动清理此进程以防止冲突。此功能通过 WMI 自动检测品牌 — 无需配置。

### 系统唤醒恢复
当系统从睡眠唤醒时，PowerToggle 会在 2 秒延迟后自动切换回高性能模式。

## 常见问题

**Q: 非联想电脑能用吗？**
A: 可以。联想 ITS 防护是自动检测的，只在联想电脑上启用。其他所有功能在任何 Windows 10/11 电脑上都能正常使用。

**Q: 为什么 Windows 的「节能模式」开关没有亮起？**
A: Windows 11 的节能模式开关（在快速设置中）由内部内核机制控制，没有公开 API 可以直接操作。PowerToggle 控制的是电源方案、电源模式滑条和亮度 — 实际省电效果是一样的。在电池模式下，节能模式开关会自动亮起，因为节能方案将电池阈值设为了 100%。

**Q: 可以使用我自己的电源方案吗？**
A: 可以。编辑 `PowerToggle.ini`，将方案 GUID 替换为你自己的。运行 `powercfg /list` 查看可用的方案 GUID。

**Q: 电源方案存储在哪里？**
A: 存储在 Windows 电源配置数据库中，由 `powercfg` 管理。卸载 PowerToggle 不会删除它们 — 可以通过 `powercfg /delete <GUID>` 手动删除，或使用卸载脚本。

**Q: 需要管理员权限吗？**
A: 不需要。PowerToggle 安装到 `%LOCALAPPDATA%\PowerToggle`，使用 `powercfg` 创建电源方案，当前用户即可操作。

**Q: 内存占用多少？**
A: 大约 15-25 MB。轮询定时器每 3 秒运行一次。

## 已知限制

- Windows 11 的「节能模式」快速设置开关无法通过编程方式控制（无公开 API）
- 电源模式滑条同步需要 Windows 10 1709+（更旧版本仅支持基本模式）
- 没有电池的台式机上，节能模式阈值无效
- 亮度控制需要支持 WMI 亮度方法的显示器（大多数笔记本支持；部分外接显示器不支持）

## 从源码编译

### 前提条件
- .NET Framework 4.0+（csc.exe）
- Windows 10/11

### 编译命令
```batch
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
    /target:winexe ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Windows.Forms.dll" ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Drawing.dll" ^
    /reference:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Management.dll" ^
    /out:PowerToggle.exe ^
    src\PowerToggle.cs
```

无需 NuGet 包，无需构建工具，只需 `csc.exe`。

## 项目结构

```
PowerToggle/
├── README.md                # 本文件
├── LICENSE                  # MIT 开源许可证
├── .gitignore
├── src/
│   └── PowerToggle.cs       # 主源码（单文件）
├── scripts/
│   ├── install.ps1          # 安装脚本
│   └── uninstall.ps1        # 卸载脚本
└── release/
    ├── PowerToggle.exe      # 预编译程序
    ├── install.ps1          # 安装脚本（打包用）
    └── uninstall.ps1        # 卸载脚本（打包用）
```

## 卸载

1. 运行 `uninstall.ps1`（右键 -> 使用 PowerShell 运行）
2. 选择是否删除创建的电源方案
3. 完成

或手动卸载：
- 停止程序（右键托盘图标 -> 退出）
- 删除 `%LOCALAPPDATA%\PowerToggle\`
- 删除开机自启快捷方式（`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\PowerToggle.lnk`）
- 可选：`powercfg /delete <方案GUID>`

## 贡献

这是一个单文件 C# 项目。Fork 后修改 `PowerToggle.cs`，用 `csc.exe` 重新编译即可。欢迎提交 PR！

可以考虑的贡献方向：
- 托盘图标动画
- 自定义快捷键支持
- 根据插电/电池自动切换
- 多语言支持
- 根据运行中的应用自动切换

## 许可证

[MIT 开源许可证](LICENSE) - 可自由使用、修改和分发。

---

用心制作，为了让你的 Windows 笔记本电脑用起来更顺手。
