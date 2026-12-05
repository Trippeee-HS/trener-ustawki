@echo off
setlocal EnableExtensions
rem Trener Ustawki - budowanie. "zbuduj.bat cicho" = tryb automatycznej aktualizacji (bez okien i pauz).
set "CICHO="
if /i "%~1"=="cicho" set "CICHO=1"
cd /d "%~dp0"

if not defined CICHO (
    title Trener Ustawki - budowanie
    echo.
    echo  ==============================================
    echo    Trener Ustawki - budowanie programu
    echo  ==============================================
    echo.
)

if not exist "%~dp0Program.cs" goto brak_plikow

rem --- 1. Kompilator C# wbudowany w Windows (.NET Framework 4) ---
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FW%\csc.exe" goto brak_csc
set "WPF=%FW%\WPF"

set "CEL=%LOCALAPPDATA%\TrenerUstawki"
if not exist "%CEL%" mkdir "%CEL%"

rem --- 1b. Ikona programu (zapisana tekstowo w ikona.txt, zeby przechodzila przez aktualizacje) ---
set "IKONA="
if exist "%~dp0ikona.txt" powershell -NoProfile -ExecutionPolicy Bypass -Command "$t=(Get-Content -LiteralPath '%~dp0ikona.txt') -join ''; [IO.File]::WriteAllBytes('%CEL%\ikona.ico',[Convert]::FromBase64String($t))" >nul 2>&1
if exist "%CEL%\ikona.ico" set "IKONA=/win32icon:"%CEL%\ikona.ico""

rem --- 2. Kompilacja do pliku tymczasowego (stara wersja zostaje, jesli cos pojdzie nie tak) ---
if not defined CICHO echo  Kompiluje...
"%FW%\csc.exe" /nologo /target:winexe %IKONA% /optimize+ /codepage:65001 /out:"%CEL%\TrenerUstawki.nowy.exe" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\WindowsBase.dll" /r:"%FW%\System.Xaml.dll" /r:System.Core.dll /r:System.Xml.dll /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"%FW%\System.Web.Extensions.dll" "%~dp0*.cs" > "%~dp0blad_kompilacji.txt" 2>&1
if errorlevel 1 goto blad_kompilacji
del "%~dp0blad_kompilacji.txt" >nul 2>&1

rem --- 3. Podmiana programu ---
taskkill /im TrenerUstawki.exe /f >nul 2>&1
ping -n 2 127.0.0.1 >nul
move /y "%CEL%\TrenerUstawki.nowy.exe" "%CEL%\TrenerUstawki.exe" >nul
if errorlevel 1 goto blad_podmiany

rem --- 4. Notatki (nie nadpisuje Twoich zmian) ---
set "DANE=%APPDATA%\TrenerUstawki"
if not exist "%DANE%" mkdir "%DANE%"
if not exist "%DANE%\notatki.txt" copy "%~dp0notatki.txt" "%DANE%\notatki.txt" >nul

rem --- 5. Skroty: pulpit i autostart z Windows (z ikona; odswiezane tez przy aktualizacji) ---
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Desktop')+'\Trener Ustawki.lnk'); $s.TargetPath=$env:LOCALAPPDATA+'\TrenerUstawki\TrenerUstawki.exe'; $s.WorkingDirectory=$env:LOCALAPPDATA+'\TrenerUstawki'; if(Test-Path ($env:LOCALAPPDATA+'\TrenerUstawki\ikona.ico')){$s.IconLocation=$env:LOCALAPPDATA+'\TrenerUstawki\ikona.ico,0'}; $s.Save()" >nul 2>&1
set "AUTO="
if exist "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\Trener Ustawki.lnk" set "AUTO=1"
if not defined CICHO set "AUTO=1"
if defined AUTO powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Startup')+'\Trener Ustawki.lnk'); $s.TargetPath=$env:LOCALAPPDATA+'\TrenerUstawki\TrenerUstawki.exe'; $s.WorkingDirectory=$env:LOCALAPPDATA+'\TrenerUstawki'; $s.Arguments='/autostart'; if(Test-Path ($env:LOCALAPPDATA+'\TrenerUstawki\ikona.ico')){$s.IconLocation=$env:LOCALAPPDATA+'\TrenerUstawki\ikona.ico,0'}; $s.Save()" >nul 2>&1
ie4uinit.exe -show >nul 2>&1

if defined CICHO goto uruchom_cicho

echo.
echo  ==============================================
echo    GOTOWE!
echo  ==============================================
echo.
echo  Program:  %CEL%\TrenerUstawki.exe
echo  Notatki:  %DANE%\notatki.txt
echo  Na pulpicie jest skrot "Trener Ustawki".
echo.
echo  Ikona Trenera (zlota tarcza z litera T) jest przy zegarze na pasku zadan.
echo  Jesli jej nie widac, kliknij strzalke "^" obok zegara.
echo  Prawy klik na ikonie = menu, tam tez "Zamknij Trenera".
echo.
echo  Trener uruchamia sie tez sam z Windows (niewidoczny, dopoki nie
echo  wlaczysz Hearthstone). Wylaczysz to w menu ikony.
echo.
start "" "%CEL%\TrenerUstawki.exe"
pause
exit /b 0

:uruchom_cicho
cd /d "%CEL%"
start "" "%CEL%\TrenerUstawki.exe" /zaktualizowano
exit /b 0

:brak_plikow
if defined CICHO exit /b 1
echo  BLAD: nie widze plikow programu obok zbuduj.bat.
echo  Najpierw rozpakuj caly zip (prawy klik - Wyodrebnij wszystkie).
pause
exit /b 1

:brak_csc
if defined CICHO exit /b 1
echo  BLAD: nie znaleziono kompilatora .NET Framework 4 w Windows.
pause
exit /b 1

:blad_podmiany
if defined CICHO goto blad_podmiany_cicho
echo  BLAD: nie udalo sie podmienic programu. Zamknij Trenera i sprobuj ponownie.
pause
exit /b 1

:blad_kompilacji
if defined CICHO goto blad_kompilacji_cicho
echo.
echo  BLAD KOMPILACJI. Szczegoly zapisano w pliku:
echo    %~dp0blad_kompilacji.txt
echo  Wklej jego zawartosc Claude'owi w czacie.
echo.
type "%~dp0blad_kompilacji.txt"
echo.
pause
exit /b 1
:blad_kompilacji_cicho
copy /y "%~dp0blad_kompilacji.txt" "%APPDATA%\TrenerUstawki\blad_aktualizacji.txt" >nul 2>&1
exit /b 1

:blad_podmiany_cicho
cd /d "%CEL%"
start "" "%CEL%\TrenerUstawki.exe"
exit /b 1
