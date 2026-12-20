# WorldScreenFlip · 翻页世界时钟屏保

**简体中文** | [English](README.en.md)

纯黑底、细网格、细体大写城市名、整行 split-flap 翻页牌、右端星期，外加翻页动画、模拟秒针表盘与 60 余项设置。

一个用单文件 C# 写成的 Windows 屏幕保护程序（`.scr`）：C# 5 语法、.NET Framework 4.x、仅依赖系统自带类库，不需要 Visual Studio、不需要 NuGet 包、不需要任何伴随 DLL。

> 当前版本 **v6.2** · [MIT 许可](LICENSE) · WorldScreenFlip v6.2 by 11004477

---

## 特性一览

- **单文件即产物**：`WorldScreenFlip.cs` 编译为 AnyCPU 的 WinForms 可执行文件，改后缀为 `.scr` 就能被 Windows 屏保面板识别；不需要 `scrnsave.exe`
- **491 个内置城市**（中国 302 + 国外 189）：英文名、中文名、推荐时区一一对应；国内统一 `China Standard Time`(UTC+8)，国外优先用已核对的 Windows 时区 ID 自动跟随夏令时，也支持 `+5.75`、`+6.5`、`-3.5` 等特殊偏移；库内城市时区只读
- **四种城市名显示**：第一语言（英语）、第二语言、双语同时、第一/第二语言翻页轮播（整板统一相位，先第二语言后英语）
- **第二语言可选**：简体中文 / 繁體中文 / 自定义任意文字（日文、韩文、西文均可）；繁体名由中文名按词组级简繁表转换并带地名保护
- **三语设置界面**：简体中文 / 繁體中文 / English 就地切换；English 模式隐藏中文名与中文字体设置，第二语言设置仍保留
- **字体三类分开**：数字 / 西文 / 中文独立选择，下拉为本机全部已安装字体；可调字形超采样倍率（1x/2x/3x）与文本渲染等级（单色/抗锯齿/ClearType）
- **翻页动画**：前半程旧牌绕中轴压扁、后半程新牌从中缝展开；城市列可选「同时翻」或「从上到下依次翻」，语言相位切换那一帧强制全板同时翻，不会出现混排
- **秒与内容**：关闭 / 翻页秒位 `:SS` / 模拟秒针表盘 / 两者都要；扫秒或跳秒；表盘四角位置；24/12 小时制、星期、自定义日期格式、顶部标题、底部文字
- **显示方式**：全部城市同时显示（可分页）/ 单城市轮播；每页城市数、分页间隔、单城停留时长；按当前时刻本地时间排序（含夏令时）；多显示器按 UTC 绝对秒相位同步
- **60 余项设置 + 联动禁用**：四个页签，无关选项连标签一起变灰；取消可回滚到打开对话框时的快照
- **为低性能电脑优化**：脏矩形渲染、行内合并、字符牌位图缓存、启动即预热全字形、15/30/60 帧可选；静态画面几乎零绘制
- **干净的行为**：无网络访问、无注册表写入、无自启动，只读写自己 `%APPDATA%\WorldScreenFlip\settings.ini`

---

## 快速开始

### 1. 环境

- Windows 7 / 8 / 10 / 11（x86 / x64 均可）
- .NET Framework 4.x（Win 8/10/11 自带 4.8；Win 7 若缺失，安装 [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)）
- 编译器 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，系统自带

### 2. 编译

把仓库三个文件放在同一文件夹，双击 `build.bat` 即可，脚本会自动定位 `csc.exe`、编译出 `WorldScreenFlip.scr`，并询问是否以管理员身份安装到 `C:\Windows\System32`、打开屏保设置面板。

手动编译（命令提示符，进入源码目录）：

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" ^
  /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:WorldScreenFlip.scr ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  WorldScreenFlip.cs
```

用 Visual Studio 也可以：新建「Windows 窗体应用程序(.NET Framework)」→ 删掉默认 Form1 → 加入 `WorldScreenFlip.cs` → 输出类型改为「Windows 应用程序」→ 生成后把 `bin\Release\xxx.exe` 改名为 `WorldScreenFlip.scr`（注意删掉 `Program.cs` 避免重复入口）。

### 3. 先测试，再安装

```bat
WorldScreenFlip.scr /s        :: 全屏屏保，动一下鼠标或按任意键退出
WorldScreenFlip.scr /c        :: 打开设置对话框
```

安装到系统：以管理员权限复制 `WorldScreenFlip.scr` 到 `C:\Windows\System32\`（或右键该文件 →「安装」），然后 `Win + R` 输入 `control desk.cpl,,@screensaver` 打开屏保设置面板 → 下拉框选 **WorldScreenFlip** → 点「预览」→ 设置等待分钟数 → 点「设置」配置本程序 → 应用/确定。

> 闲置触发时间、恢复时是否要密码，由 Windows 屏保设置管，程序不插手。
> `/platform:anycpu` 在 64 位 Windows 上以 64 位进程运行，放 `System32` 即可，不要放到 `SysWOW64`。

---

## 命令行参数

| 系统传入 | 程序行为 |
|---|---|
| `/s` | 全屏、置顶、隐藏光标，按键/点击/鼠标超阈值移动退出；多显示器时每屏一个窗口 |
| `/c` | 弹出四页签设置对话框 |
| `/p <HWND>`（兼容 `/p:<HWND>`） | 作为子窗口挂进设置面板预览区，按客户区尺寸重建布局，禁用退出逻辑 |

大小写均可（`/S`、`/C`、`/P`）。

---

## 配置

配置文件：`C:\Users\<用户名>\AppData\Roaming\WorldScreenFlip\settings.ini`，纯 UTF-8 `key=value` 文本，可用记事本直接改，也可整文件复制到另一台电脑迁移。城市项为四段，`|` 分隔（第 4 段可空）：

```
CITY0=LOS ANGELES|Pacific Standard Time|洛杉矶|
CITY1=SHANGHAI|China Standard Time|上海|上海
```

常用键：

```
CityNameMode=3            ; 0英语 1第二语言 2双语同时 3第一/第二语言轮播(先第二)
CityNameSwapSeconds=5
PageSize=8                ; 0=全部
PageSeconds=10
Fps=30                   ; 15/30/60
DigitFontName=Segoe UI Light
CjkFontName=Microsoft YaHei Light
GlyphScale=2             ; 字形超采样 1/2/3
TextQuality=1            ; 0单色 1抗锯齿 2ClearType
UiLanguage=0             ; 0简体中文 1繁體中文 2English
SecondLang=0             ; 0简体中文 1繁體中文 2自定义
CityFlipMode=1           ; 0城市列同时翻 1从上到下依次翻
CityFlipStaggerMs=45     ; 逐行间隔 ms, 0-300
```

所有数值加载时会夹紧到合法范围，手改坏了也不会崩；`BgColor` 强制为 `#000000`（页面无翻牌部分固定纯黑）。旧版两段/三段格式兼容，中文名与第二语言名自动补全。

**旧版升级**：v6.1 及以前叫 `FlipClock`，新目录尚无 ini 时程序会自动读取 `%APPDATA%\FlipClock\settings.ini`，首次保存后写入新目录，无需手工搬运。更早的 v1 产品名 `FlipWorldSaver` 需手动把 `%APPDATA%\FlipWorldSaver\settings.ini` 复制到 `%APPDATA%\WorldScreenFlip\settings.ini`。

---

## 仓库文件

| 文件 | 作用 |
|---|---|
| `WorldScreenFlip.cs` | 完整源码，单文件，3179 行 |
| `build.bat` | 一键编译 + 可选安装 |
| `README.md` | 本文件（中文） |
| `README.en.md` | English README |
| `部署说明.md` | 完整中文部署指南 |
| `LICENSE` | MIT License 全文 |
| `.gitignore` | 忽略编译产物与个人配置 |

更详细的内容见 [完整部署指南（中文）](部署说明.md)：环境要求、编译与安装、四个页签的设置项全览与联动禁用矩阵、翻页动画与性能优化原理、配置文件与迁移、故障排查、安全说明。

---

## 时区数据依据

内置城市时区已联网核对，来源包括：中国政府网《时间频率计量名词术语及定义》（中国标准时间 = UTC+8，全境法定单一时区）、民政部《2025 年民政事业发展统计公报》（地级市 293 个）、Microsoft Learn「默认时区」与 `TimeZoneInfo.FindSystemTimeZoneById` 文档、.NET Timezone Reference Index（Windows↔IANA 映射）与 Altair Windows 时区表、半小时与 45 分钟偏移时区清单（印度 +05:30、尼泊尔 +05:45、缅甸 +06:30、伊朗 +03:30、纽芬兰 -03:30、澳中部 +09:30 等）。

---

## 安全说明

`.scr` 是可执行 PE 文件，也是邮件附件伪装的老套路。**只运行你自己从源码编译出来的这个 `.scr`**，不要双击来路不明的屏保文件。源码里没有任何网络访问、注册表写入、自启动或文件遍历行为。

---

## 版本历史

- **v6.2**：项目改名 WorldScreenFlip（源码 / 产物 / 命名空间 / 配置目录同步），关于页加入三语 MIT 开源声明，兼容读取旧 `FlipClock\settings.ini`
- **v6.1**：三语设置界面、第二语言（简中/繁中/自定义任意文字）、English 模式隐藏中文设置、第一语言/第二语言语义迁移
- **v6**：字体拆成数字/西文/中文三类、超采样与文本渲染等级、启动预热全字形、城市库扩到 491、内置时区只读、联动禁用
- **v5**：修 ini 脏数据导致的纯英文相位出现汉字、纯中文相位空白
- **v4**：修联想列表错位/关不掉、语言轮播混排
- **v3**：修中文输入吞首字、城市名显示设置不保存、中英文字体无法分开
- **v2**：改名 FlipClock、加版权、联想、按时间排序、分页、帧率、脏矩形性能优化、纯黑背景、逐行错峰翻页

> 更新说明：修复了一些已知问题；增加了一些未知问题。

---

## 许可

本项目基于 **MIT License** 开源，Copyright (c) 2026 11004477。完整条款见 [LICENSE](LICENSE)；设置对话框「关于」页也内置了三语 MIT 声明。
