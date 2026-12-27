@echo off
setlocal
chcp 65001 >nul
pushd "%~dp0" || exit /b 1
where py.exe >nul 2>nul
if errorlevel 1 (
  python.exe -B -X utf8 catalog.py
) else (
  py.exe -3 -B -X utf8 catalog.py
)
set "code=%errorlevel%"
if /i not "%~1"=="/quiet" (
  if "%code%"=="0" (
    start "" "打开目录.html"
  ) else (
    echo 更新未完成。需要 Python 3.9 或更高版本，请检查网络并关闭 CSV 表格。
    pause
  )
)
popd
exit /b %code%
