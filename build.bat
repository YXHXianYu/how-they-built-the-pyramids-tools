@echo off
chcp 65001 >nul
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo 未找到 .NET Framework C# 编译器: %CSC%
    pause
    exit /b 1
)
"%CSC%" /nologo /optimize+ /platform:x64 /target:winexe /utf8output ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    /out:"%~dp0AutoWorkout.exe" "%~dp0AutoWorkout.cs"
if %errorlevel% neq 0 (
    echo 编译失败！
    pause
    exit /b %errorlevel%
)
echo 编译成功: %~dp0AutoWorkout.exe
