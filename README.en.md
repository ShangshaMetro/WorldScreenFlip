# WorldScreenFlip · Flip World Clock Screensaver

[简体中文](README.md) | **English**

> ⚠️ **This project currently has quite a few known issues. Although it will not harm your computer, think twice before using it as a screensaver.**

A Windows screensaver (`.scr`) written as a single C# file: C# 5 syntax, .NET Framework 4.x, system libraries only. No Visual Studio, NuGet packages, or companion DLLs.

<img width="1920" height="1080" alt="Snipaste_2026-12-20_15-49-34" src="https://github.com/user-attachments/assets/a64bb516-a1f6-42b7-80c9-8d4eec6e645d" />

>  [MIT](LICENSE) · WorldScreenFlip by 11004477

## Key Features

- 491 built-in cities (302 in China + 189 abroad) with unique English/Chinese names and recommended time zones; database time zones are read-only
- Four city-name modes: first (English) / second language / both / flip alternation
- Second language: Simplified Chinese, Traditional Chinese, or any custom text; trilingual settings UI
- Independent digit / Latin / CJK fonts, glyph supersampling and text rendering quality
- Split-flap animation, analog second dial, paging and single-city rotation, sort by time, multi-monitor sync
- 60+ settings with linked disabling; dirty-rectangle rendering, glyph pre-warming, 15/30/60 fps
- No network access, registry writes, or auto-start; only its own `settings.ini` is read/written

Full deployment details: [部署说明.md](部署说明.md) (Chinese) or Source Code.zip-howtobuild.md (English).

## Build & Install

Requirements: Windows 7/8/10/11 + .NET Framework 4.x (4.8 built into Win 8/10/11).

Double-click `build.bat`, or compile manually:

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" ^
  /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:WorldScreenFlip.scr ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  WorldScreenFlip.cs
```

Test: `WorldScreenFlip.scr /s` (fullscreen) and `WorldScreenFlip.scr /c` (settings).

Install: copy `WorldScreenFlip.scr` to `C:\Windows\System32\` as administrator (or right-click → **Install**) → `Win + R` → `control desk.cpl,,@screensaver` → select **WorldScreenFlip** → Preview / Settings → Apply.

> With `/platform:anycpu`, `System32` is correct on 64-bit Windows; do not use `SysWOW64`. Idle timeout and password-on-resume are managed by Windows.

## Arguments

| Arg | Behavior |
|---|---|
| `/s` | Fullscreen; exits on key / click / mouse movement over threshold |
| `/c` | Four-tab settings dialog |
| `/p <HWND>` | Child window in the control panel preview |

## Configuration

`%APPDATA%\WorldScreenFlip\settings.ini`, UTF-8 `key=value`. City entries use four `|`-separated fields (4th may be empty):

```
CITY0=LOS ANGELES|Pacific Standard Time|洛杉矶|
```

Common keys: `CityNameMode=3`, `CityNameSwapSeconds=5`, `PageSize=8`, `PageSeconds=10`, `Fps=30`, `GlyphScale=2`, `TextQuality=1`, `UiLanguage=0`, `SecondLang=0`, `CityFlipMode=1`, `CityFlipStaggerMs=45`. Values are clamped on load; legacy two-/three-field formats are supported; upgrading from `FlipClock` reads the old ini automatically.

## Repository Files

`WorldScreenFlip.cs`, `build.bat`, `README.md`, `README.en.md`, `部署说明.md`, `LICENSE`, `.gitignore`.

## Version History

v6.3 - Fixed some known issues; added some unknown ones.
v6.2 - Fixed some known issues; added some unknown ones.

## License

[MIT License](LICENSE), Copyright (c) 2026 11004477 / Shangsha Metro / Manson Mai.

---

Thank you for supporting an individual developer!

AI-assisted creation notice: Parts of the code, documentation and wording in this project were generated or organized with AI assistance; the final content was reviewed, compiled and verified by the author.
