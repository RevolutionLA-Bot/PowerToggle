<div align="center">

# ⚡ PowerToggle

### 一键切换，性能拉满

**Windows 电源模式托盘切换工具 — 左键一点，高性能 / 节能瞬间切换**

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Windows](https://img.shields.io/badge/Windows-10%2F11-blue.svg)](https://www.microsoft.com/windows)
[![.NET](https://img.shields.io/badge/.NET%20Framework-4.5%2B-purple.svg)](https://dotnet.microsoft.com)
[![Size](https://img.shields.io/badge/Size-20KB-green.svg)](#)
[![Dependencies](https://img.shields.io/badge/Dependencies-Zero-success.svg)](#)

<p align="center"><sub>同步维护于 <a href="https://gitcode.com/LLLAAAAA/PowerToggle">GitCode</a> 与 <a href="https://github.com/RevolutionLA-Bot/PowerToggle">GitHub</a>，两边内容保持一致</sub></p>

</div>

---

## 🎯 这是什么？

你是不是也烦这个：

> 每次想切高性能模式，要 **右键电池图标 → 找到电源模式 → 点下拉框 → 选最佳性能**，四步操作。切回来再来一遍。联想用户更惨——**刚切完又被 ITS 给改回去了**。

**PowerToggle 把它变成了一步。**

```
  左键点一下托盘图标。完事。
```

⚡ 高性能（100% 亮度 + CPU 满频 + 永不睡眠）
🍃 节能（40% 亮度 + CPU 降频 + 30 分钟睡眠）

---

## ✨ 特色

| 功能 | 说明 |
|:-----|:-----|
| 🖱️ **一键切换** | 左键点托盘图标，0.5 秒内完成所有切换 |
| 🔆 **强制亮度** | 通过 WMI 直接控制显示器亮度，不受 Windows 滑条干扰 |
| 🔄 **滑条同步** | 自动同步 Windows 设置里的「电源模式」下拉框 |
| 🛡️ **联想防护** | 自动检测联想电脑，定时清理 ITS 进程，告别覆盖冲突 |
| ⏰ **唤醒恢复** | 睡眠唤醒后自动切回高性能，不用手动操作 |
| 🎨 **代码图标** | 图标代码绘制，零外部文件，单 exe 自包含 |
| ⚙️ **亮度自定义** | 右键菜单随时调，配置文件持久化 |
| 📦 **零依赖** | 一个 20KB 的 exe，不需要装任何运行库 |
| 🔓 **免管理员** | 安装到用户目录，不弹 UAC |

---

## 📸 效果

```
  托盘区域：

  ┌────┐          ┌────┐
  │ ⚡ │  高性能  │ 🍃 │  节能
  └────┘          └────┘
  橙色闪电        绿色叶子

  左键点击 → 瞬间切换 + 气泡通知（3秒自动消失）

  ┌────────────────────────────────┐
  │  当前: 高性能                    │
  ├────────────────────────────────┤
  │  🔄 切换模式                     │
  ├────────────────────────────────┤
  │  ⚙️ 亮度设置              ▶     │
  ├────────────────────────────────┤
  │  ℹ️  关于 PowerToggle            │
  │  🚪 退出                         │
  └────────────────────────────────┘
```

---

## 🚀 安装

### 方式一：一键安装（推荐）

1. 下载 [`release/PowerToggle.exe`](release/PowerToggle.exe) 和 [`scripts/install.ps1`](scripts/install.ps1)，放在同一个文件夹里
2. **右键 `install.ps1`** → **使用 PowerShell 运行**

脚本会把程序装到 `%LOCALAPPDATA%\PowerToggle\`、建好开机自启，并直接启动它。托盘图标出现就可以用了。

> 克隆了仓库的话不用拷文件：直接在仓库里右键 `scripts/install.ps1` 运行，
> 脚本会自动去 `release/` 找 exe。

### 方式二：手动

下载 [`release/PowerToggle.exe`](release/PowerToggle.exe)，双击运行。单文件、免安装、零依赖。

---

## 🎮 使用

| 操作 | 效果 |
|:----:|:-----|
| **左键** | 🔀 切换模式 |
| **右键** | 📋 打开菜单 |
| 右键 → 切换模式 | 🔀 同左键 |
| 右键 → 亮度设置 | 🎚️ 自定义各模式亮度 |
| 右键 → 退出 | 🚪 关闭程序 |

### 切到高性能时发生了什么

```
① 激活高性能电源方案    → CPU 100% 满频，永不睡眠
② 同步电源模式滑条      → 设置变为「最佳性能」
③ WMI 强制设亮度        → 显示器亮度 100%
```

### 切到节能时

```
① 激活节能电源方案      → CPU 5% 降频，30分钟睡眠
② 同步电源模式滑条      → 设置变为「最佳能效」
③ WMI 强制设亮度        → 显示器亮度 40%
```

---

## 🧠 工作原理

<details>
<summary>点击展开技术细节</summary>

### 电源方案自动创建
首次运行时，通过 `powercfg /duplicatescheme` 复制系统内置的高性能和节能方案，配置为优化参数后保存 GUID 到 `PowerToggle.ini`。每台电脑生成的 GUID 不同，所以**开箱即用，不需要任何配置**。

### 亮度为什么会被覆盖？
Windows 11 的手动亮度滑条会覆盖电源方案中的亮度设置。很多人遇到「设了 100% 但实际不是 100%」就是这个原因。PowerToggle 用 WMI `WmiSetBrightness` 在硬件层面直接设亮度，绕过一切覆盖。

### 联想 ITS 是什么鬼？
联想笔记本预装的 Intelligent Thermal Solution（`ITSPowerMode.exe`）每隔几秒强制覆盖电源设置，导致你自己切的模式被改回去。PowerToggle 通过 WMI 自动检测品牌，在联想机器上每 3 秒清理此进程。非联想电脑自动跳过，零干扰。

### 电源模式滑条
Windows 10 1709+ 的「设置 → 系统 → 电源」有个「电源模式」下拉框。PowerToggle 通过 `PowerSetActiveOverlayScheme` API 同步它，保证界面和实际状态一致。

### 关于 Windows 11 节能模式开关
Windows 11 快速设置里的「节能模式」开关由内核 WNF 机制控制，**没有公开 API**。PowerToggle 控制的是电源方案 + 电源模式 + 亮度，实际省电效果等同。电池模式下节能开关会自动亮起（因为节能方案把电池阈值设成了 100%）。

</details>

---

## ⚡ 为什么不用其他工具？

| | Windows 自带 | Lenovo Vantage | PowerToggle |
|:--|:--:|:--:|:--:|
| 切换步骤 | 4 步 | 3 步 | **1 步** |
| 联想 ITS 冲突 | ❌ 被覆盖 | ✅ | ✅ |
| 强制亮度控制 | ❌ | ❌ | ✅ |
| 体积 | - | ~200MB | **20KB** |
| 开源 | ❌ | ❌ | ✅ |
| 非联想可用 | ✅ | ❌ | ✅ |
| 广告/弹窗 | ❌ | ⚠️ 有 | ❌ |

---

## 🔧 从源码编译

不需要 Visual Studio，不需要 NuGet，一行命令搞定：

```batch
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
    /target:winexe /optimize+ ^
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll ^
    /out:PowerToggle.exe src\PowerToggle.cs
```

单文件 C#，865 行代码，纯 Win32 API + WMI，没有任何第三方库。

---

## ❓ 常见问题

<details>
<summary><b>非联想电脑能用吗？</b></summary>

能。联想 ITS 防护通过 WMI 自动检测品牌，只在联想机器上启用。其他品牌所有功能正常。
</details>

<details>
<summary><b>需要管理员权限吗？</b></summary>

不需要。安装到 `%LOCALAPPDATA%\PowerToggle`，`powercfg` 创建电源方案当前用户权限即可。
</details>

<details>
<summary><b>Windows 11 节能模式开关为什么没亮？</b></summary>

那个开关由内核机制控制，没有公开 API 能直接操作。PowerToggle 控制的是电源方案 + 电源模式滑条 + 亮度，实际省电效果一样。电池模式下节能开关会自动亮起。
</details>

<details>
<summary><b>能用我自己的电源方案吗？</b></summary>

能。编辑 `PowerToggle.ini` 替换 GUID 即可。运行 `powercfg /list` 查看可用方案。
</details>

<details>
<summary><b>内存占用多少？</b></summary>

约 15-25 MB。轮询定时器每 3 秒运行一次，几乎不占 CPU。
</details>

---

## 📦 项目结构

```
PowerToggle/
├── README.md                # 你正在看的这个
├── LICENSE                  # MIT
├── .gitignore
├── src/
│   └── PowerToggle.cs       # 全部源码，单文件
├── scripts/
│   ├── install.ps1          # 一键安装（发行包 / 仓库内两种形态都能跑）
│   └── uninstall.ps1        # 一键卸载
└── release/
    └── PowerToggle.exe      # 编译好的，拿来就用
```

> **为什么 exe 进仓库**：这个项目的卖点就是「20 KB 单文件、双击即用、零依赖」，
> 没有运行时就意味着它必须自带一个可执行文件。`.gitignore` 里用 `!release/PowerToggle.exe`
> 显式给这一个文件留白，是有意的决定，不是漏掉了构建产物。
> `PowerToggle-1.0.zip` 与 `release/` 下那份重复的 install/uninstall 脚本已删除 ——
> 同一份内容存两份，改一处忘另一处才是真问题。

---

## 🗑️ 卸载

**方式一**：运行 `uninstall.ps1`，选择是否删除电源方案。

**方式二**：手动
- 右键托盘 → 退出
- 删除 `%LOCALAPPDATA%\PowerToggle\`
- 删除开机自启快捷方式

---

## 🤝 贡献

单文件 C# 项目，Fork → 改 `PowerToggle.cs` → `csc` 编译 → 提 PR。

欢迎的贡献方向：
- 🎨 托盘图标动画
- ⌨️ 全局快捷键
- 🔋 根据插电/电池自动切换
- 🌍 多语言支持
- 📊 根据前台应用自动切换

---

## 找得到我 / Find me

刘昂（RevolutionLA）—— 做本地优先的 AI 工具、开源硬件和昇腾部署。这个项目在 [GitHub](https://github.com/RevolutionLA-Bot/PowerToggle) 与 [GitCode](https://gitcode.com/LLLAAAAA/PowerToggle) 同步维护。

[GitHub 主页](https://github.com/RevolutionLA-Bot) · [GitCode 主页](https://gitcode.com/LLLAAAAA) · [个人站](https://revolutionla-bot.github.io/) · 公众号《理工男的内心骄傲》

有问题请开 Issue；想聊聊合作，欢迎邮件 [liuang0307@foxmail.com](mailto:liuang0307@foxmail.com)。

## 📄 许可证

[MIT](LICENSE) — 随便用，改了也行，不署名也行。

---

<div align="center">

**觉得好用就给个 ⭐ Star**

[GitCode 主页](https://gitcode.com/LLLAAAAA) · [本仓库](https://gitcode.com/LLLAAAAA/PowerToggle) · MIT License

</div>
