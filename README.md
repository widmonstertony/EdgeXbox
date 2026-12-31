# EdgeXbox

[English](README.en.md) · [下载 Windows x64 安装包](https://github.com/widmonstertony/EdgeXbox/releases/latest) · [反馈问题](https://github.com/widmonstertony/EdgeXbox/issues)

一只蓝牙 DualSense Edge，两种 PC 用法。平时让支持 XInput 的游戏识别为 Xbox 360 手柄。打开 Steam 版《剑星》时，自动释放虚拟 Xbox 手柄，让游戏直接使用 PadSense 提供的索尼手柄。退出后自动切回 Xbox 模式。

| 场景 | 操作和反馈 |
| --- | --- |
| 日常、Steam、支持 XInput 的 PC Game Pass 游戏 | × / ○ / □ / △ 对应 A / B / X / Y。Create 或按下触摸板对应 View，Options 对应 Menu，支持普通双马达震动。 |
| 《剑星》运行中 | 游戏使用索尼原生输入，保留 PadSense 无线触觉和自适应扳机的通路。需游戏本身支持，建议在该游戏属性中禁用 Steam 输入。 |
| Xbox Game Bar | 轻点 PS 打开，方向键移动，× 确定，○ 返回，再点 PS 关闭。《剑星》模式下只在轻点 PS 后临时接入 Xbox 手柄，系统把输入交给游戏栏时才转发导航。 |

## 在新电脑一键安装

**[下载 EdgeXbox-Setup.exe](https://github.com/widmonstertony/EdgeXbox/releases/download/v0.2.0/EdgeXbox-Setup.exe)** · [校验文件](https://github.com/widmonstertony/EdgeXbox/releases/download/v0.2.0/SHA256SUMS.txt)

1. 使用 Windows 11 x64 和自己的普通 Windows 账户，双击 EXE，查看检测结果和许可，点「一键安装」。不用解压、下载源码、手工安装三种依赖或运行 PowerShell 命令。
2. Windows 如提示安装官方组件，请核对来源后确认。安装器只下载缺失的组件。驱动若需要重启，请保存工作后自行重启，下一次登录会继续。系统可能要求分别批准多个组件。
3. 打开手柄并拔掉 USB 线。首次使用可在等待页面点「蓝牙设置」，使用空闲槽位在新电脑完成配对。连接后自动检测并配置。成功时右下角会出现 Edge Xbox。若等待超时，配对好后重开安装器即可，无需重新下载已装的依赖。

安装器使用系统自带的 Windows PowerShell 5.1 和 .NET Framework 4.8。运行前可用 Get-FileHash 对照 SHA-256。EdgeXbox 与 PadSense 安装器未签名，请按设备策略决定是否运行。游戏栏需要 Windows 已安装 Xbox Game Bar 并允许手柄打开它。

### 自动安装范围

| 组件 | 缺失时的处理 |
| --- | --- |
| [PadSense CE 0.3.2](https://github.com/PadSense/PadSense-CE/releases/tag/v0.3.2) | 官方安装器提供 USBIP、HidHide 和 VC++ 运行库。安装完成后启动 PadSense，成功配置后确保能随当前用户登录启动。请先阅读[个人非商业用途许可](https://github.com/PadSense/PadSense-CE/blob/main/LICENSE.md)。 |
| [HidHide 1.5.230](https://github.com/nefarius/HidHide/releases/tag/v1.5.230.0) | 复查驱动和 CLI，仍缺少才单独安装。由 PadSense 隐藏蓝牙手柄，EdgeXbox 添加两项可见名单。 |
| [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0) | 检测驱动服务，缺失时安装。此驱动[已停止维护](https://docs.nefarius.at/projects/ViGEm/End-of-Life/)。 |

三个原版安装包都从发布者的 GitHub 获取，运行前核对固定的 SHA-256。校验失败或取消 UAC 会停止。安装器不会强制重启，也不会修改全局执行策略。PadSense 自身可能更新随附的旧驱动。检测到自定义目录、冲突版本、已有映射或驱动需修复时会保护旧配置并提示。已装 v0.1.0 的用户无需为此重装，映射功能未变。

仅支持一只蓝牙 DualSense Edge、默认安装路径与 usbip2_ude 虚拟总线。普通 DualSense、纯有线、多只 Edge、其他总线、ARM 和 macOS 暂不支持。无需复制旧电脑的设备编号、配对密钥或注册表。

## 日常使用与卸载

- 托盘右键「自动」启用按游戏切换。「保持索尼原生模式」会关闭全部 Xbox 映射，包括 PS 键映射。「退出」只结束映射，登录时仍会启动。切换主机时使用手柄原有的配对槽位组合键。
- 识别 Steam 应用 3489700 及游戏进程。若游戏已经缓存旧设备，请先关游戏，确认工具已启动再进游戏。长按 PS 与轻点不同。
- 安装目录为 %LOCALAPPDATA%\EdgeXboxPortable，包含本机生成的 devices.txt、可执行文件和本地日志。安装器新增两个当前用户启动快捷方式，并将两个辅助程序加入 HidHide 可见名单。Xbox 模式只额外隐藏 PadSense 的虚拟索尼接口，退出时恢复。不会切换全局隐藏开关、改动游戏文件或传输手柄数据。
- 重新打开安装器，选择 **卸载映射**，即可退出工具，移除本版建立的启动项、程序和新增的名单条目，保留日志、PadSense、配对和驱动。卸载前保持 HidHide 已安装。重新配对后设备编号若改变，请先卸载再重装。不要把本机生成的 devices.txt 或未经检查的日志贴到公开 issue。

## 技术说明与测试范围

平时读取蓝牙 HID 输入，通过 ViGEmBus 输出 XInput。普通震动经 PadSense 返回手柄。Windows 在 Xbox 游戏栏接管期间可能暂停蓝牙连续读取。此时工具通过当前输入报告获取最新状态，检查 CRC 和时间戳，再切回连续读取。参见 [DS4Windows 的同类问题与调查](https://github.com/Pav-Osmolski/DS4Windows/issues/107) 和 [微软的游戏栏输入状态说明](https://learn.microsoft.com/uwp/api/windows.gaming.ui.gamebar.isinputredirected)。短于采样间隔的极快按键有可能漏掉。EdgeReconnect 在切回 PC 后检查虚拟手柄的传感器时钟，仅在重复读到冻结状态时尝试恢复。

这是实验版。开发机上的原版工具已实测 Xbox 模式的 PS 打开、方向键切换和 PS 关闭，模拟《剑星》进程验证了自动切换。可迁移版通过编译、按键自检和设备识别。v0.2.0 已实测三个安装包的下载校验，并模拟 16 种依赖组合。未在第二台实体电脑完整安装或执行全新驱动安装，也未确认《剑星》实战中游戏栏的全部操作。未包含游戏 Mod、蓝牙配对数据、驱动或 PadSense。游戏和反作弊系统可能限制输入模拟，请遵守各游戏规则。Xbox 专属硬件功能和固件管理不在支持范围内。

源码构建请用 Windows x64 PowerShell 运行 **.\Build.ps1**。脚本从 NuGet 获取固定版本的客户端并校验 SHA-256，也可用 -Package 指定同版本本地 nupkg。编译后运行 bin\EdgeXbox-Setup.exe。--check 只读检查，--self-test 进行离线测试，--verify-downloads 只下载和校验三个安装包，不运行它们。第三方许可见 [THIRD-PARTY.md](THIRD-PARTY.md)。


## Software license

Original code and documentation by widmonstertony may be used, modified and distributed commercially under the [MIT License](LICENSE). Keep the copyright and permission notice in all copies or substantial portions of the software.

Third-party software, bundled libraries, trademarks and media retain their own terms.
