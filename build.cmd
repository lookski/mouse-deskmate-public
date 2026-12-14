@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" (
  echo .NET Framework x64 compiler not found. 1>&2
  popd
  exit /b 1
)
if not exist "dist\" mkdir "dist"
rem 2026-12-02 01:10:33: version the executable so building does not touch v0.1.
rem 2026-12-09 20:15:25: embed 18 PNGs in the v0.3 single-file build.
set "target=dist\MouseDeskmate-0.3.0.exe"
if not "%~1"=="" set "target=%~1"
if exist "%target%" (
  echo Target already exists: "%target%". Choose a new output path. 1>&2
  popd
  exit /b 2
)
set "resources="
for %%s in (soft pixel flat paper felt print) do (
  for %%c in (soot snow gold) do (
    if not exist "skins\runtime\%%s-%%c.png" (
      echo Missing embedded skin: %%s-%%c.png 1>&2
      popd
      exit /b 1
    )
    call :embed %%s-%%c
  )
)
"%fx%\csc.exe" /nologo /utf8output /target:winexe /platform:anycpu /langversion:5 /codepage:65001 /optimize+ ^
  /win32manifest:app.manifest /out:"%target%" ^
  /reference:"%fx%\WPF\WindowsBase.dll" /reference:"%fx%\WPF\PresentationCore.dll" /reference:"%fx%\WPF\PresentationFramework.dll" ^
  /reference:System.Xaml.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.Linq.dll %resources% src\*.cs
set "rc=%errorlevel%"
popd
exit /b %rc%

:embed
set "resources=%resources% /resource:skins\runtime\%~1.png,skin.%~1.png"
exit /b 0
