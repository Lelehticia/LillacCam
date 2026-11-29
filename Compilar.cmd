@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Compilador C# do .NET Framework 4.x nao encontrado.
    echo Instale ou habilite o .NET Framework 4.8 pelo Windows e tente novamente.
    pause
    exit /b 1
)
for %%F in ("%CSC%") do set "FW=%%~dpF"
echo Compilando LillacCam v0.5.1...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /win32icon:"assets\LillacCam.ico" /out:"LillacCam.build.exe" /reference:"%FW%System.dll" /reference:"%FW%System.Core.dll" /reference:"%FW%System.Windows.Forms.dll" /reference:"%FW%System.Drawing.dll" /reference:"%FW%System.Web.Extensions.dll" src\Program.cs src\RecorderForm.cs src\HotkeyForm.cs src\WasapiCapture.cs > compilacao.log 2>&1
if errorlevel 1 (
    type compilacao.log
    echo Falha na compilacao. Envie o arquivo compilacao.log para diagnostico.
    pause
    exit /b 1
)
move /y "LillacCam.build.exe" "LillacCam.exe" >> compilacao.log 2>&1
if errorlevel 1 (
    echo Nao foi possivel substituir LillacCam.exe. Feche o gravador antes de compilar.
    type compilacao.log
    pause
    exit /b 1
)
echo LillacCam.exe criado com sucesso.
exit /b 0
