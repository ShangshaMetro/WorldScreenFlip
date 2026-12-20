@echo off
chcp 65001 >nul
setlocal
title WorldScreenFlip 编译 / 安装

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [X] 找不到 .NET Framework 4.x 的 csc.exe
  echo     请安装 .NET Framework 4.8 Developer Pack 或使用 Visual Studio 编译。
  pause & exit /b 1
)

echo [1/3] 使用编译器: %CSC%
echo [2/3] 正在编译 WorldScreenFlip.cs ...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ ^
  /out:WorldScreenFlip.scr ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  WorldScreenFlip.cs
if errorlevel 1 (
  echo [X] 编译失败, 请查看上方错误信息。
  pause & exit /b 1
)
echo [3/3] 已生成 WorldScreenFlip.scr
echo.

echo 可直接测试:
echo    WorldScreenFlip.scr /s      全屏运行
echo    WorldScreenFlip.scr /c      打开设置
echo.
set "INS="
set /p "INS=是否复制到 C:\Windows\System32 并打开屏保设置? (需要管理员) [y/N] "
if /i not "%INS%"=="y" goto :done

net session >nul 2>&1
if errorlevel 1 (
  echo [!] 当前不是管理员, 请右键本文件 "以管理员身份运行" 再试。
  goto :done
)
copy /Y "WorldScreenFlip.scr" "%WINDIR%\System32\WorldScreenFlip.scr" >nul
if errorlevel 1 (
  echo [X] 复制失败, 可能被安全软件拦截。
) else (
  echo [OK] 已安装到 %WINDIR%\System32\WorldScreenFlip.scr
  echo      即将打开屏幕保护程序设置, 请在下拉框中选择 WorldScreenFlip。
  start "" control desk.cpl,,@screensaver
)

:done
echo.
pause
endlocal
