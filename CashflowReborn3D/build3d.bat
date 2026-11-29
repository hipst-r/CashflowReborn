@echo off
setlocal
set FX=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
set CSC=%FX%\csc.exe
if not exist "%CSC%" (
  set FX=C:\Windows\Microsoft.NET\Framework\v4.0.30319
  set CSC=%FX%\csc.exe
)

"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 ^
  /out:"%~dp0..\CashflowReborn3D.exe" ^
  /win32icon:"%~dp0assets\GeneratorEmpire.ico" ^
  /win32manifest:"%~dp0app.manifest" ^
  /r:"%FX%\WPF\PresentationCore.dll" ^
  /r:"%FX%\WPF\PresentationFramework.dll" ^
  /r:"%FX%\WPF\WindowsBase.dll" ^
  /r:"%FX%\System.Xaml.dll" ^
  /r:"%FX%\System.dll" ^
  /r:"%FX%\System.Core.dll" ^
  /r:"%FX%\System.Windows.Forms.dll" ^
  /r:"%FX%\WPF\WindowsFormsIntegration.dll" ^
  "%~dp0AssemblyInfo.cs" ^
  "%~dp0GamePaths.cs" ^
  "%~dp0AudioFx.cs" ^
  "%~dp0Types.cs" ^
  "%~dp0GameModel.cs" ^
  "%~dp0GameModelPart2.cs" ^
  "%~dp0GameModelSave.cs" ^
  "%~dp0Scene3D.cs" ^
  "%~dp0Scene3DEnvironment.cs" ^
  "%~dp0Scene3DPlay.cs" ^
  "%~dp0MainWindowUi.cs" ^
  "%~dp0MainWindowUiNew.cs" ^
  "%~dp0MainWindowInput.cs" ^
  "%~dp0MainWindowState.cs" ^
  "%~dp0MainWindowHtml.cs" ^
  "%~dp0App.cs"

if errorlevel 1 (
  echo BUILD FAILED
) else (
  echo BUILD OK: %~dp0..\CashflowReborn3D.exe
)
endlocal
