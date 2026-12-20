# WorldScreenFlip · Flip World Clock Screensaver

[简体中文](README.md) | **English**

Pure black background, thin grid, light uppercase city names, full-row split-flap cards, weekday at the right end — plus flip animation, an analog second-hand dial, and 60+ settings.

A Windows screensaver (`.scr`) written as a **single C# file**: C# 5 syntax, .NET Framework 4.x, system libraries only. No Visual Studio, no NuGet packages, no companion DLLs required.

> Version **v6.2** · [MIT License](LICENSE) · WorldScreenFlip v6.2 by 11004477

---

## Features

- **Single-file build**: `WorldScreenFlip.cs` compiles to an AnyCPU WinForms executable; rename it to `.scr` and Windows lists it in the screensaver panel. No `scrnsave.exe` needed.
- **491 built-in cities** (302 in China + 189 abroad), each with a unique English name, Chinese name, and recommended time zone. All Chinese cities use `China Standard Time` (UTC+8); foreign cities prefer verified Windows time zone IDs that follow DST automatically, with fixed offsets like `+5.75`, `+6.5`, `-3.5` where appropriate. Database time zones are read-only.
- **Four city-name modes**: first language (English), second language, both languages, and flip alternation between first/second (one global phase, second language first, then English).
- **Configurable second language**: Simplified Chinese / Traditional Chinese / custom text (Japanese, Korean, Spanish, anything). Traditional names are converted phrase-by-phrase with place-name protection.
- **Trilingual settings UI**: 简体中文 / 繁體中文 / English, rebuilt in place. English mode hides Chinese-name and CJK-font settings while keeping second-language options.
- **Three independent font classes** (digits / Latin / CJK), all locally installed fonts listed in dropdowns; glyph supersampling (1x/2x/3x) and text rendering quality (single-bit / anti-alias / ClearType).
- **Flip animation**: old card folds down around the seam, new card unfolds from the seam. City column can flip simultaneously or top-to-bottom with a row delay; language phase switches force a full-board simultaneous flip so languages never mix.
- **Seconds & content**: off / flipping `:SS` / analog second dial / both; sweep or tick; four dial corners; 24/12-hour format, weekday, custom date format, top title, footer text.
- **Display modes**: all cities (paged) or single-city rotation; page size, page interval, rotation interval; sort by current local time (DST-aware); multi-monitor sync via absolute UTC-second phase.
- **60+ settings with linked disabling**: four tabs, irrelevant controls grey out together with their labels; Cancel rolls back to the snapshot taken when the dialog opened.
- **Optimized for low-end machines**: dirty-rectangle rendering, row merging, cached glyph bitmaps, all glyphs pre-warmed at startup, 15/30/60 fps; almost zero drawing when static.
- **Clean behavior**: no network access, no registry writes, no auto-start; only reads/writes its own `%APPDATA%\WorldScreenFlip\settings.ini`.

---

## Quick Start

### 1. Requirements

- Windows 7 / 8 / 10 / 11 (x86 or x64)
- .NET Framework 4.x (built into Win 8/10/11 as 4.8; on Win 7 install [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48))
- The system compiler `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`

### 2. Build

Put the three project files in one folder and double-click `build.bat`. It locates `csc.exe`, produces `WorldScreenFlip.scr`, and optionally installs it to `C:\Windows\System32` as administrator and opens the screensaver control panel.

Manual build (Command Prompt, in the source folder):

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" ^
  /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:WorldScreenFlip.scr ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  WorldScreenFlip.cs
```

Visual Studio also works: create a "Windows Forms App (.NET Framework)", delete the default Form1, add `WorldScreenFlip.cs`, set Output type to **Windows Application**, build, then rename `bin\Release\xxx.exe` to `WorldScreenFlip.scr` (delete `Program.cs` to avoid a duplicate entry point).

### 3. Test before installing

```bat
WorldScreenFlip.scr /s        :: fullscreen screensaver; move mouse or press any key to exit
WorldScreenFlip.scr /c        :: open the settings dialog
```

To install: copy `WorldScreenFlip.scr` to `C:\Windows\System32\` as administrator (or right-click the file → **Install**), then `Win + R` → `control desk.cpl,,@screensaver` → select **WorldScreenFlip** in the dropdown → **Preview** → set the wait minutes → **Settings** for this app's options → Apply / OK.

> Idle timeout and password-on-resume are managed by Windows, not by this program.
> Built with `/platform:anycpu`, it runs as a 64-bit process on 64-bit Windows, so `System32` is the correct folder — do not use `SysWOW64`.

---

## Command-line Arguments

| Passed by Windows | Behavior |
|---|---|
| `/s` | Fullscreen, topmost, cursor hidden; exits on key / click / mouse movement over threshold; one window per monitor |
| `/c` | Opens the four-tab settings dialog |
| `/p <HWND>` (also `/p:<HWND>`) | Attaches as a child window into the control panel preview area, rebuilds layout to client size, disables exit logic |

Uppercase (`/S`, `/C`, `/P`) is accepted too.

---

## Configuration

Location: `C:\Users\<user>\AppData\Roaming\WorldScreenFlip\settings.ini` — plain UTF-8 `key=value` text, editable in Notepad, portable to another PC. City entries have four `|`-separated fields (the 4th may be empty):

```
CITY0=LOS ANGELES|Pacific Standard Time|洛杉矶|
CITY1=SHANGHAI|China Standard Time|上海|上海
```

Common keys:

```
CityNameMode=3            ; 0 English, 1 second language, 2 both, 3 alternate (second first)
CityNameSwapSeconds=5
PageSize=8                ; 0 = all
PageSeconds=10
Fps=30                   ; 15/30/60
DigitFontName=Segoe UI Light
CjkFontName=Microsoft YaHei Light
GlyphScale=2             ; glyph supersampling 1/2/3
TextQuality=1            ; 0 single-bit, 1 anti-alias, 2 ClearType
UiLanguage=0             ; 0 Simplified Chinese, 1 Traditional Chinese, 2 English
SecondLang=0             ; 0 Simplified Chinese, 1 Traditional Chinese, 2 custom
CityFlipMode=1           ; 0 simultaneous, 1 top-to-bottom
CityFlipStaggerMs=45     ; row delay in ms, 0-300
```

All numeric values are clamped to valid ranges on load, so a broken hand-edit will not crash it; `BgColor` is forced to `#000000` (the non-card page area is always pure black). Legacy two-/three-field formats are supported and auto-completed.

**Upgrading**: through v6.1 the project was named `FlipClock`; when the new folder has no ini yet, the program reads `%APPDATA%\FlipClock\settings.ini` automatically and writes to the new folder on first save. For the even older v1 name `FlipWorldSaver`, copy `%APPDATA%\FlipWorldSaver\settings.ini` to `%APPDATA%\WorldScreenFlip\settings.ini` manually.

---

## Repository Files

| File | Purpose |
|---|---|
| `WorldScreenFlip.cs` | Full source, single file, 3179 lines |
| `build.bat` | One-click build + optional install |
| `README.md` | Simplified Chinese README |
| `README.en.md` | This file |
| `部署说明.md` | Full deployment guide (Chinese only) |
| `LICENSE` | Full MIT License text |
| `.gitignore` | Ignores build artifacts and personal config |

For every detail, see the [full deployment guide (Chinese)](部署说明.md): requirements, build & install, all settings across four tabs with the linked-disable matrix, flip animation and rendering optimizations, config migration, troubleshooting, and security notes. The screensaver's own runtime text (weekday, title, footer, date format) stays user-defined and is not translated by the UI language setting.

---

## Time Zone Sources

Built-in time zones were cross-checked against: the Chinese government's metrology terminology definition of China Standard Time (UTC+8, single legal time zone nationwide), the Ministry of Civil Affairs 2025 statistical bulletin (293 prefecture-level cities), Microsoft Learn "Default Time Zones" and `TimeZoneInfo.FindSystemTimeZoneById` docs, the .NET Timezone Reference Index (Windows↔IANA mapping) and Altair's Windows time zone table, and lists of half-hour / 45-minute offsets (India +05:30, Nepal +05:45, Myanmar +06:30, Iran +03:30, Newfoundland -03:30, Central Australia +09:30, etc.).

---

## Security Notes

A `.scr` is an executable PE file and a classic email-attachment disguise. **Only run the `.scr` you compiled yourself from this source**; never double-click a screensaver from an unknown origin. The source performs no network access, registry writes, auto-start, or file-system traversal.

---

## Version History

- **v6.2**: renamed to WorldScreenFlip (source / artifact / namespace / config folder), trilingual MIT notice in the About page, reads legacy `FlipClock\settings.ini`
- **v6.1**: trilingual settings UI, second language (Simplified / Traditional / arbitrary custom text), English mode hides Chinese settings, first/second language terminology
- **v6**: separate digit / Latin / CJK fonts, supersampling and text quality, glyph pre-warming at startup, 491-city database, read-only database time zones, linked disabling
- **v5**: fixed ini dirt causing Chinese characters in the English-only phase and blank rows in the Chinese-only phase
- **v4**: fixed misplaced / unclosable suggestion list and mixed-language alternation frames
- **v3**: fixed IME swallowing the first character, unsaved city-name display mode, non-separable Chinese/Latin fonts
- **v2**: renamed FlipClock, copyright, suggestions, sort by time, paging, fps, dirty-rectangle optimizations, pure black background, staggered row flips

> Release note: fixed some known issues; added some unknown ones.

---

## License

Open source under the **MIT License**, Copyright (c) 2026 11004477. See [LICENSE](LICENSE) for the full text. The settings dialog's About page also carries a trilingual MIT notice.
