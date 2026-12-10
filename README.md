<p align="center">
  <img src="assets/icon_1024.png" width="128" height="128" alt="轻鼠电量 LiteMouseBat Icon" />
</p>

<h1 align="center">轻鼠电量 · LiteMouseBat</h1>

<p align="center">
  <strong>超轻量、免驱动的 Windows 10/11 无线鼠标电量任务栏常驻监控工具</strong><br/>
  单文件绿色版仅 <b>~201 KB</b> · 零依赖 · 多品牌 2.4G / 星闪 / 蓝牙通用 · 透明融入任务栏
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Version-v1.1.1-22C55E?style=flat-square" alt="v1.1.1" />
  <img src="https://img.shields.io/badge/Binary-~201%20KB-3B82F6?style=flat-square" alt="~201 KB" />
  <img src="https://img.shields.io/badge/Dependencies-Zero%20(.NET%204.x%20Built--in)-8B5CF6?style=flat-square" alt="Zero Dependencies" />
  <img src="https://img.shields.io/badge/License-MIT-F59E0B?style=flat-square" alt="MIT License" />
</p>

---

## 功能亮点

- **任务栏原生融合显示**：纯透明无底色常驻任务栏右侧，支持鼠标自由拖拽定位、锁定位置、**小 / 中 / 大**三档尺寸切换、全屏游戏/视频自动隐藏，也可随时关闭常驻条仅保留托盘数字图标。
- **像素级清晰托盘图标**：内置 `16×16` 点阵数字引擎，托盘小图标直接显示精准百分比（充电时动态交替显示电量与闪电符号）。
- **六大免驱动协议通吃**：无需安装臃肿的官方驱动套件，直接通过 Windows HID / Bluetooth 底层读取实时电量。
- **双模式智能充电指示**：支持实时回传充电百分比的鼠标直接显示真值；对插线后仅上报满电/充电态的 VBAT 方案鼠标，内置自校准估算引擎与实时充电时长统计。
- **低电量防抖提醒**：连续 3 帧防误报校验，低于自定义阈值（默认 20%）自动标红并弹出 Windows 气泡通知。
- **一键硬件诊断报告**：托盘右键点击 **「复制硬件诊断报告」** 即可一键导出本机鼠标 `VID/PID`、`UsagePage` 与报告长度，方便反馈适配新型号。

---

## 界面预览

| 任务栏多状态效果 | 右键菜单与多品牌支持 | 低电提醒与轻量指标 |
| :---: | :---: | :---: |
| ![任务栏多状态](assets/screenshots/01_taskbar_states.png) | ![右键菜单](assets/screenshots/02_menu_multibrand.png) | ![低电提醒](assets/screenshots/03_low_battery_specs.png) |

---

## 支持的鼠标与协议（6 大引擎）

| # | 协议引擎 | 覆盖厂商 / 芯片方案 | 代表型号示例 |
| :-: | :--- | :--- | :--- |
| 1 | **Telink 2.4G (`0xFF00` 33B)** | `VID_248A` 泰凌微 2.4G 方案 | 狼蛛 AULA SC580、多款国产 2.4G 轻量化鼠 |
| 2 | **CompX (`0xFF02` 17B)** | `VID_3554 / 373B / 089D / 248D / 3710` | VGN 蜻蜓 F1 / 迈从 MCHOSE / 达摩鲨 / 漫步者 HECATE 等 |
| 3 | **ATK BITMOUSE 星闪 / 8K Nano (`0xFF05` / `0xFF10`)** | `VID_373B / 3554 / 3710` 新版星闪 & 8K | **ATK 蜻蜓 A9 Plus 2.0 NK**、VXE R1 NK、ATK Zero / 8K Nano 接收器 *(v1.1.1 精准修正)* |
| 4 | **Logitech HID++ 2.0** | `VID_046D` Unifying / Bolt / Lightspeed | GPW 狗屁王、G304、MX Master / Anywhere 系列 |
| 5 | **Razer HID 90B** | `VID_1532` 雷蛇无线私有协议 | 毒蝰 Viper、炼狱蝰蛇 DeathAdder、巴塞利斯蛇 Basilisk 无线版 |
| 6 | **通用蓝牙鼠标** | Windows 原生 `DEVPKEY_Bluetooth_Battery` | 所有支持标准 BLE / 蓝牙电量上报的无线鼠标 |

> **遇到暂未识别的 2.4G 鼠标？**  
> 右键托盘图标 → 点击 **「复制硬件诊断报告」**，新建 Issue 粘贴报告即可快速补充协议适配。

---

## 快速下载使用

1. 前往本仓库 [**Releases 页面**](../../releases) 或 [轻鼠电量官方下载页](https://soft.266990.xyz/software/litemousebat) 下载最新单文件 **`LiteMouseBat.exe`**。
2. 无需安装、无需管理员权限，**双击即可运行**；右键托盘图标可勾选「开机自动启动」。

---

## 从源码一键编译（无需安装 Visual Studio）

项目采用纯单文件 C#（仅调用 Windows 内置 .NET Framework 4.x 与 Win32 API），任何 Windows 10/11 电脑开箱即可编译：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译产物会直接输出至 `dist\LiteMouseBat.exe`（约 `198 KB`）。

---

## 更新日志

### v1.1.1
- **精准修复 ATK 蜻蜓 A9 Plus 2.0 星闪版（`VID_373B&PID_1216`）协议解析**：严格对齐 ATK `BITMOUSE` 64 字节回包格式（`[08][72][status][seq][00][cmd][01][val]`）与动态校验和（`sum(bytes[2..63]) & 0xFF`），修复电量与充电状态查询
- **优化星闪 1K Nano 接收器响应与休眠体验**：放宽读取超时至 `700ms`，鼠标休眠时保留最近有效电量不掉线，晃动立即刷新
- **新增有线端与 ATK 8K Nano 兼容**：支持星闪有线端（`373B:1224 / 124C / 1154`）充电联动及 ATK 8K Nano 接收器（`373B:1178`, `0xFF10`）
- 增强「复制硬件诊断报告」，新增 `0xFF05` 原始回包探针

### v1.1.0
- **新增 Engine 6：ATK 2.0 / NearLink 星闪 64 字节协议（`0xFF05`）**，全面兼容 ATK A9 PLUS 2.0 NK (`VID_373B&PID_1216`) 等新一代 2.4G/星闪接收器
- **新增「复制硬件诊断报告」功能**，托盘右键一键导出本机鼠标 HID 接口特征，便于快速适配更多无线鼠标
- 内嵌 256px 高清 3D 软件图标，优化多设备热插拔稳定性

### v1.0.0
- 首个公开多品牌通用版：支持 Telink / CompX / Logitech HID++ / Razer / 蓝牙五大引擎
- 支持任务栏纯透明融合显示、点阵数字托盘图标、双模式充电指示与低电量防抖提醒

---

## License

[MIT License](LICENSE)
