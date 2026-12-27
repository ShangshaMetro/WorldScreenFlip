# WorldScreenFlip · 翻页世界时钟屏保

**简体中文** | [English](README.en.md)

## ⚠️ **本项目目前存在较多问题，尽管不会对您的电脑造成影响，但作屏保前请三思。**

单文件 C# 写成的 Windows 屏保（`.scr`）：C# 5 语法、.NET Framework 4.x、仅依赖系统自带类库，不需要 Visual Studio、NuGet 包或伴随 DLL。

<img width="1920" height="1080" alt="Snipaste_2026-12-20_15-49-34" src="https://github.com/user-attachments/assets/7fab2246-562e-4174-a1b8-2f1a56d26a05" />

>   [MIT](LICENSE) · WorldScreenFlip by 11004477

## 关键特性

- 491 个内置城市（中国 302 + 国外 189），英文/中文名与推荐时区一一对应，库内时区只读
- 城市名四种显示：第一语言英语 / 第二语言 / 双语同时 / 第一、第二语言翻页轮播
- 第二语言可选简体中文、繁體中文或自定义任意文字；三语设置界面
- 数字 / 西文 / 中文三类字体独立选择，可调字形超采样与文本渲染等级
- split-flap 翻页动画、模拟秒针表盘、分页与单城轮播、按时间排序、多显示器同步
- 60 余项设置与联动禁用；脏矩形渲染、全字形预热、15/30/60 帧可选
- 无网络访问、无注册表写入、无自启动，只读写自身 `settings.ini`

完整部署细节见 [部署说明.md](部署说明.md) 或 Source Code.zip-howtobuild.md (英文)。

## 首次使用

1.打开系统屏幕保护设置，在下拉框中选择 WorldScreenFlip。

<img width="461" height="506" alt="image" src="https://github.com/user-attachments/assets/83d93667-c12b-4b2c-ba66-4af7055a63b4" />

2.设置完成后即可开始使用。

## 编译与安装

环境：Windows 7/8/10/11 + .NET Framework 4.x（Win 8/10/11 自带 4.8）。

手动编译：

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" ^
  /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:WorldScreenFlip.scr ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  WorldScreenFlip.cs
```

测试：`WorldScreenFlip.scr /s`（全屏）、`WorldScreenFlip.scr /c`（设置）。

安装：以管理员权限复制 `WorldScreenFlip.scr` 到 `C:\Windows\System32\`（或右键 →「安装」）→ `Win + R` 输入 `control desk.cpl,,@screensaver` → 选 **WorldScreenFlip** → 预览/设置 → 应用。

> `/platform:anycpu` 在 64 位 Windows 上放 `System32` 即可，不要放 `SysWOW64`；闲置触发与恢复密码由 Windows 管。

## 命令行

| 参数 | 行为 |
|---|---|
| `/s` | 全屏屏保，按键/点击/鼠标超阈值移动退出 |
| `/c` | 四页签设置对话框 |
| `/p <HWND>` | 挂进设置面板预览区 |

## 配置

`%APPDATA%\WorldScreenFlip\settings.ini`，UTF-8 `key=value`。城市项四段 `|` 分隔（第 4 段可空）：

```
CITY0=LOS ANGELES|Pacific Standard Time|洛杉矶|
```

常用键：`CityNameMode=3`、`CityNameSwapSeconds=5`、`PageSize=8`、`PageSeconds=10`、`Fps=30`、`GlyphScale=2`、`TextQuality=1`、`UiLanguage=0`、`SecondLang=0`、`CityFlipMode=1`、`CityFlipStaggerMs=45`。数值加载时自动夹紧，旧版两段/三段格式兼容；升级自 `FlipClock` 会自动读取旧 ini。

## 版本

v6.3 - 修复了一些已知问题；增加了一些未知问题。

部分版本可能未对公众展示。

## 许可

本项目基于 [MIT License](LICENSE) 开源。

**Copyright (c) 2026 11004477 / Shangsha Metro / Manson Mai.**

---

感谢您支持个人开发者！

使用人工智能辅助创作声明：本项目在开发过程中可能使用人工智能辅助生成部分代码、文档及文案。

本页面使用人工智能翻译，其翻译的结果不一定100%准确。
