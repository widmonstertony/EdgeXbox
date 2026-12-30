# EdgeXbox

[English](README.en.md) · [下载 Windows x64 安装包](https://github.com/widmonstertony/EdgeXbox/releases/latest) · [反馈问题](https://github.com/widmonstertony/EdgeXbox/issues)

一只蓝牙 DualSense Edge，两种 PC 用法。平时让支持 XInput 的游戏识别为 Xbox 360 手柄。打开 Steam 版《剑星》时，自动释放虚拟 Xbox 手柄，让游戏直接使用 PadSense 提供的索尼手柄。退出后自动切回 Xbox 模式。

| 场景 | 操作和反馈 |
| --- | --- |
| 日常、Steam、支持 XInput 的 PC Game Pass 游戏 | × / ○ / □ / △ 对应 A / B / X / Y。Create 或按下触摸板对应 View，Options 对应 Menu，支持普通双马达震动。 |
| 《剑星》运行中 | 游戏使用索尼原生输入，保留 PadSense 无线触觉和自适应扳机的通路。需游戏本身支持，建议在该游戏属性中禁用 Steam 输入。 |
| Xbox Game Bar | 轻点 PS 打开，方向键移动，× 确定，○ 返回，再点 PS 关闭。《剑星》模式下只在轻点 PS 后临时接入 Xbox 手柄，系统把输入交给游戏栏时才转发导航。 |

## 在新电脑安装

1. 使用 Windows 11 x64，安装 [.NET Framework 4.8 或更新版](https://dotnet.microsoft.com/download/dotnet-framework) 和 Xbox Game Bar。需要手柄唤起功能时，在系统游戏栏设置中允许控制器打开游戏栏。
2. 从官方来源安装 [PadSense CE](https://github.com/PadSense/PadSense-CE/releases)、[HidHide](https://github.com/nefarius/Nefarius.Drivers.HidHide/releases) 和 [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases)。PadSense 安装器已提供的组件无需重复安装。使用默认安装路径，按各安装程序提示重启。ViGEmBus [已停止维护](https://docs.nefarius.at/projects/ViGEm/End-of-Life/)，请自行评估兼容性。
3. 在新电脑蓝牙设置里单独配对一只 Edge。需要保留其他主机的配对时使用空闲槽位。拔掉 USB 数据线，启动 PadSense 并确认已经桥接，启用 PadSense 自带的登录启动。关闭其他手柄模拟程序。
4. 从 Releases 下载 **EdgeXbox-v0.1.0-windows-x64.zip**，完整解压。可先用 PowerShell 的 Get-FileHash 对照 SHA256SUMS.txt。包未做代码签名，按自己的系统策略检查来源。不要从压缩包内直接运行。
5. 双击 **Check.cmd** 做只读检查，通过后双击 **Install.cmd**。使用自己的普通 Windows 账户。安装器会先检查驱动和设备，再校验两条输入通路。成功后右下角出现 Edge Xbox 图标，不用手动重启电脑。

只支持一只通过蓝牙连接的 DualSense Edge，要求 PadSense 的虚拟 USB Edge 来自 usbip2_ude。普通 DualSense、有线直连、多只 Edge、其他虚拟总线、ARM 和 macOS 未支持。检测器遇到多个候选会停止。无需复制旧电脑的设备编号、配对密钥或注册表。

## 日常使用与卸载

- 托盘右键「自动」启用按游戏切换。「保持索尼原生模式」会关闭全部 Xbox 映射，包括 PS 键映射。「退出」只结束映射，登录时仍会启动。切换主机时使用手柄原有的配对槽位组合键。
- 识别 Steam 应用 3489700 及游戏进程。若游戏已经缓存旧设备，请先关游戏，确认工具已启动再进游戏。长按 PS 与轻点不同。
- 安装目录为 %LOCALAPPDATA%\EdgeXboxPortable，包含本机生成的 devices.txt、可执行文件和本地日志。安装器新增两个当前用户启动快捷方式，并将两个辅助程序加入 HidHide 可见名单。Xbox 模式只额外隐藏 PadSense 的虚拟索尼接口，退出时恢复。不会切换全局隐藏开关、改动游戏文件或传输手柄数据。
- **Remove.cmd** 退出工具，移除本版建立的启动项、程序和新增的名单条目，保留日志、PadSense、配对和驱动。卸载前保持 HidHide 已安装。重新配对后设备编号若改变，请先卸载再重装。不要把本机生成的 devices.txt 或未经检查的日志贴到公开 issue。

## 技术说明与测试范围

平时读取蓝牙 HID 输入，通过 ViGEmBus 输出 XInput。普通震动经 PadSense 返回手柄。Windows 在 Xbox 游戏栏接管期间可能暂停蓝牙连续读取。此时工具通过当前输入报告获取最新状态，检查 CRC 和时间戳，再切回连续读取。参见 [DS4Windows 的同类问题与调查](https://github.com/Pav-Osmolski/DS4Windows/issues/107) 和 [微软的游戏栏输入状态说明](https://learn.microsoft.com/uwp/api/windows.gaming.ui.gamebar.isinputredirected)。短于采样间隔的极快按键有可能漏掉。EdgeReconnect 在切回 PC 后检查虚拟手柄的传感器时钟，仅在重复读到冻结状态时尝试恢复。

这是实验版。开发机上的原版工具已实测 Xbox 模式的 PS 打开、方向键切换和 PS 关闭，模拟《剑星》进程验证了自动切换。可迁移版通过编译、按键自检和设备识别。未在第二台实体电脑完整安装，也未确认《剑星》实战中游戏栏的全部操作。未包含游戏 Mod、蓝牙配对数据、驱动或 PadSense。游戏和反作弊系统可能限制输入模拟，请遵守各游戏规则。Xbox 专属硬件功能和固件管理不在支持范围内。

源码构建请用 Windows x64 PowerShell 运行 **.\Build.ps1**。脚本从 NuGet 获取固定版本的客户端并校验 SHA-256，也可用 -Package 指定同版本本地 nupkg。编译完成后运行 Check.cmd。第三方许可见 [THIRD-PARTY.md](THIRD-PARTY.md)。
