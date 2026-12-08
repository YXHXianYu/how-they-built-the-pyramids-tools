@echo off
chcp 65001 >nul
setlocal
set ROOT=%~dp0
set OUTZIP=%ROOT%AutoWorkout_Release.zip
set STAGE=%TEMP%\AutoWorkout_Stage_%RANDOM%

echo 正在打包可分发版本（自动排除本地 tuning.log 与临时文件）...
mkdir "%STAGE%" >nul 2>&1

copy /y "%ROOT%AutoWorkout.exe" "%STAGE%\" >nul
copy /y "%ROOT%Strategy.cs"     "%STAGE%\" >nul
copy /y "%ROOT%config.ini"      "%STAGE%\" >nul
copy /y "%ROOT%README.md"       "%STAGE%\" >nul
copy /y "%ROOT%AutoWorkout.cs"  "%STAGE%\" >nul
copy /y "%ROOT%build.bat"       "%STAGE%\" >nul
if exist "%ROOT%使用说明.txt" copy /y "%ROOT%使用说明.txt" "%STAGE%\" >nul

if exist "%OUTZIP%" del /f /q "%OUTZIP%"
powershell -NoProfile -Command "Compress-Archive -Path '%STAGE%\*' -DestinationPath '%OUTZIP%' -Force"
rmdir /s /q "%STAGE%"

if exist "%OUTZIP%" (
    echo 打包成功: %OUTZIP%
) else (
    echo 打包失败！
)
pause
