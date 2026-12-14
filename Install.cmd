@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
cd /d "%~dp0" || exit /b 1
title Volt 7.4 - gor1k9
set "base=%CD%"
set "sys=%SystemRoot%\System32"
set "ps=%sys%\WindowsPowerShell\v1.0\powershell.exe"
set "PSModulePath=%sys%\WindowsPowerShell\v1.0\Modules"
rem Keep GNU tools on a short ASCII path even when Downloads is under a Unicode profile.
if "%base:~-1%"=="\" set "base=%base:~0,-1%"
"%ps%" -NoProfile -Command "if ($env:base -cmatch '^[A-Za-z]:[A-Za-z0-9_\\.\-]*%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "tool=%base%\tools"
set "rust=%tool%\rust-1.100.1"
set "triple=x86_64-pc-windows-gnu"
set "bin=%rust%\lib\rustlib\%triple%\bin\self-contained"
set "llvm=llvm-mingw-20261202-ucrt-x86_64"
set "CARGO_HOME=%tool%\cargo"
set "CARGO_TARGET_DIR=%tool%\target"
set "CARGO_TARGET_X86_64_PC_WINDOWS_GNU_LINKER=%bin%\x86_64-w64-mingw32-gcc.exe"
set "PATH=%rust%\bin;%bin%;%tool%\%llvm%\bin;%sys%;%SystemRoot%;%sys%\WindowsPowerShell\v1.0"
set "RUSTFLAGS=-C link-self-contained=yes -C dlltool=llvm-dlltool.exe"
set "RUSTC=%rust%\bin\rustc.exe"
set "RUSTC_WRAPPER="
set "RUSTC_WORKSPACE_WRAPPER="
set "CARGO_ENCODED_RUSTFLAGS="
set "out=%tool%\build"
set "dest=%LOCALAPPDATA%\Programs\VoltTray"
if /i "%~1"=="--test" set "dest=%tool%\test-install"
echo Volt 7.4 от gor1k9
echo Первый запуск загружает инструменты Rust и LLVM-MinGW и пакеты Cargo.
echo Для старой сборки были предупреждения антивирусов. См. Source\SECURITY.md.
if not exist "%csc%" goto fail
if not exist "%sys%\tar.exe" goto fail
if not exist "%sys%\curl.exe" goto fail
if not exist "%rust%" mkdir "%rust%" || goto fail
if not exist "%out%" mkdir "%out%" || goto fail
set "TEMP=%tool%\temp"
set "TMP=%TEMP%"
if not exist "%TEMP%" mkdir "%TEMP%" || goto fail
echo [1/4] Проверка и распаковка инструментов
call :rust cargo cargo 1c7b751ed40c744358beccc09cd037663ccc25a351c03ed1ab4c19defd4fecf6 || goto fail
call :rust rust-mingw rust-mingw 3bceb0ec7f1082542dab7e746446f3c7d9e441f9a252894dd335bb20faac5421 || goto fail
call :rust rust-std rust-std-%triple% 49923c3f324b2aec63e5bfc0da27f7c8481b07ea08814eb06ace468e5ad55915 || goto fail
call :rust rustc rustc 3e84b041b5b76875d43338a2cb995cf3e1fdf6f304b924b4ee7511cec29df7fd || goto fail
call :fetch "%llvm%.zip" "https://github.com/mstorsjo/llvm-mingw/releases/download/20261202/%llvm%.zip" 89853ceeae5863c9e69b13576d0da910b586aff5b250a3a4c2951cd71b497158 || goto fail
"%sys%\tar.exe" -xf "%tool%\%llvm%.zip" -C "%tool%" "%llvm%/bin" || goto fail
echo [2/4] Сборка модуля устройств. Это может занять несколько минут.
cd /d "%base%\Source\batteryhub" || goto fail
"%rust%\bin\cargo.exe" build --locked --release --bin batteryhub-json || goto fail
copy /y "%CARGO_TARGET_DIR%\release\batteryhub-json.exe" "%out%\" >nul || goto fail
cd /d "%base%\Source" || goto fail
echo [3/4] Сборка Volt и Volt Studio
for %%A in (Volt Studio) do (
  "%csc%" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:Volt.ico /main:%%A "/out:%out%\%%A.exe" /r:System.Web.Extensions.dll Hub.cs Style.cs Reader.cs Pads.cs Art.cs History.cs Volt.cs Strip.cs Install.cs Config.cs Studio.cs Frost.cs Design.cs ControlPanel.cs Audio.cs Hardware.cs GearPage.cs IceFrame.cs Adaptive.cs Effects.cs Widgets.cs BarTools.cs || goto fail
)
move /y "%out%\Studio.exe" "%out%\VoltStudio.exe" >nul || goto fail
for %%A in (Notices.txt BatteryHub-LICENSE.txt) do copy /y "%%A" "%out%\" >nul || goto fail
echo [4/4] Установка в "%dest%"
if /i "%~1"=="--test" goto copyfiles
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop'; if(Get-Process VoltStudio -ErrorAction SilentlyContinue){throw 'Закройте Volt Studio и повторите запуск.'}; $e=$null; if([Threading.EventWaitHandle]::TryOpenExisting('Local\VoltTrayQuitV4',[ref]$e)){[void]$e.Set();$e.Dispose()}; Get-Process Volt,batteryhub-json -ErrorAction SilentlyContinue | Where-Object { [IO.Path]::GetDirectoryName($_.Path) -eq $env:dest } | ForEach-Object {if(!$_.WaitForExit(15000)){throw 'Закройте Volt и повторите запуск.'}}; exit 0" || goto fail
:copyfiles
if not exist "%dest%" mkdir "%dest%" || goto fail
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop'; $names='Volt.exe','VoltStudio.exe','batteryhub-json.exe','Notices.txt','BatteryHub-LICENSE.txt';$id=[guid]::NewGuid().ToString();$done=@();try{foreach($n in $names){$p=Join-Path $env:dest $n;$source=Join-Path $env:out $n;$tmp=$p+'.'+$id+'.tmp';[IO.File]::Copy($source,$tmp);if((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $tmp).Hash){throw $n};if([IO.File]::Exists($p)){[IO.File]::Replace($tmp,$p,$p+'.'+$id+'.bak')}else{[IO.File]::Move($tmp,$p)};$done+=$p}}catch{foreach($p in $done){$bak=$p+'.'+$id+'.bak';if([IO.File]::Exists($bak)){[IO.File]::Replace($bak,$p,$null)}else{[IO.File]::Delete($p)}};throw};foreach($p in $done){[IO.File]::Delete($p+'.'+$id+'.bak')}" || goto fail
if /i "%~1"=="--test" exit /b 0
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop';$exe=Join-Path $env:dest 'Volt.exe';$q=[char]34+$exe+[char]34;$key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Uninstall\VoltTray');$props=@{DisplayName='Volt';DisplayVersion='7.4.0';DisplayIcon=$exe;InstallLocation=$env:dest;UninstallString=$q+' --uninstall';NoModify=1;NoRepair=1};foreach($k in $props.Keys){$key.SetValue($k,$props[$k])};$key.Close();[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Run').SetValue('VoltTray',$q);$shell=New-Object -ComObject WScript.Shell;foreach($n in 'Volt','Volt Studio'){$s=$shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) ($n+'.lnk')));$s.TargetPath=Join-Path $env:dest ($n.Replace(' ','')+'.exe');$s.WorkingDirectory=$env:dest;$s.Save()}" || goto fail
endlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "$ErrorActionPreference='Stop'; $dir=Join-Path $env:LOCALAPPDATA 'Programs\VoltTray'; $app=Start-Process -FilePath (Join-Path $dir 'Volt.exe') -WorkingDirectory $dir -PassThru; if ($app.WaitForExit(5000)) {throw ('Volt exited with code '+$app.ExitCode)}; $evt=[Threading.EventWaitHandle]::OpenExisting('Local\VoltTrayQuitV4'); $evt.Dispose(); Write-Host ('Volt PID '+$app.Id)" || goto fail
echo Готово. Настройки находятся в меню Пуск — Volt Studio.
exit /b 0

:rust
set "pkg=%~1-1.100.1-%triple%"
call :fetch "%pkg%.tar.gz" "https://static.rust-lang.org/dist/2026-11-27/%pkg%.tar.gz" %~3 || exit /b 1
"%sys%\tar.exe" -xf "%tool%\%pkg%.tar.gz" -C "%rust%" --strip-components 2 "%pkg%/%~2" || exit /b 1
exit /b 0
:fetch
set "file=%tool%\%~1"
echo %~1
if exist "%file%" goto verify
"%sys%\curl.exe" --proto "=https" --proto-redir "=https" --fail --location --retry 3 --output "%file%.part" "%~2" || exit /b 1
move /y "%file%.part" "%file%" >nul || exit /b 1
:verify
"%ps%" -NoProfile -Command "if((Get-FileHash -LiteralPath $env:file -Algorithm SHA256).Hash -ne '%~3'){throw 'SHA-256 mismatch'}" || exit /b 1
exit /b 0
:fail
echo Ошибка сборки или установки. Проверьте сообщение выше и инструкцию.
if /i not "%~1"=="--test" if not defined CI if not "%base:~2%"=="" pause
exit /b 1
 -and $env:base.Length -lt 80) {exit 0} else {exit 2}"
if not errorlevel 1 goto build
if defined VOLT_MAPPED goto fail
set "VOLT_MAPPED=1"
set "VOLT_MODE="
if /i "%~1"=="--test" set "VOLT_MODE=--test"
echo Подготовка короткого пути для сборки...
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop'; $subst=Join-Path $env:sys 'subst.exe'; $used=[IO.Directory]::GetLogicalDrives(); $drive=$null; foreach($letter in 90..68){$d=([char]$letter).ToString()+':'; if($used -contains ($d+'\')){continue}; & $subst $d $env:base | Out-Null; if($LASTEXITCODE -eq 0){$drive=$d;break}}; if(!$drive){throw 'No free drive letter. Extract to a short ASCII folder.'}; try { $batch=$drive+'\Install.cmd'; & $env:ComSpec /d /c $batch $env:VOLT_MODE; $rc=$LASTEXITCODE } finally { & $subst $drive /D; if($LASTEXITCODE -ne 0){throw ('Could not release '+$drive)} }; exit $rc"
if errorlevel 1 goto fail
exit /b 0
:build
set "csc=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "tool=%base%\tools"
set "rust=%tool%\rust-1.100.1"
set "triple=x86_64-pc-windows-gnu"
set "bin=%rust%\lib\rustlib\%triple%\bin\self-contained"
set "llvm=llvm-mingw-20261202-ucrt-x86_64"
set "CARGO_HOME=%tool%\cargo"
set "CARGO_TARGET_DIR=%tool%\target"
set "CARGO_TARGET_X86_64_PC_WINDOWS_GNU_LINKER=%bin%\x86_64-w64-mingw32-gcc.exe"
set "PATH=%rust%\bin;%bin%;%tool%\%llvm%\bin;%sys%;%SystemRoot%;%sys%\WindowsPowerShell\v1.0"
set "RUSTFLAGS=-C link-self-contained=yes -C dlltool=llvm-dlltool.exe"
set "RUSTC=%rust%\bin\rustc.exe"
set "RUSTC_WRAPPER="
set "RUSTC_WORKSPACE_WRAPPER="
set "CARGO_ENCODED_RUSTFLAGS="
set "out=%tool%\build"
set "dest=%LOCALAPPDATA%\Programs\VoltTray"
if /i "%~1"=="--test" set "dest=%tool%\test-install"
echo Volt 7.4 от gor1k9
echo Первый запуск загружает инструменты Rust и LLVM-MinGW и пакеты Cargo.
echo Для старой сборки были предупреждения антивирусов. См. Source\SECURITY.md.
if not exist "%csc%" goto fail
if not exist "%sys%\tar.exe" goto fail
if not exist "%sys%\curl.exe" goto fail
if not exist "%rust%" mkdir "%rust%" || goto fail
if not exist "%out%" mkdir "%out%" || goto fail
set "TEMP=%tool%\temp"
set "TMP=%TEMP%"
if not exist "%TEMP%" mkdir "%TEMP%" || goto fail
echo [1/4] Проверка и распаковка инструментов
call :rust cargo cargo 1c7b751ed40c744358beccc09cd037663ccc25a351c03ed1ab4c19defd4fecf6 || goto fail
call :rust rust-mingw rust-mingw 3bceb0ec7f1082542dab7e746446f3c7d9e441f9a252894dd335bb20faac5421 || goto fail
call :rust rust-std rust-std-%triple% 49923c3f324b2aec63e5bfc0da27f7c8481b07ea08814eb06ace468e5ad55915 || goto fail
call :rust rustc rustc 3e84b041b5b76875d43338a2cb995cf3e1fdf6f304b924b4ee7511cec29df7fd || goto fail
call :fetch "%llvm%.zip" "https://github.com/mstorsjo/llvm-mingw/releases/download/20261202/%llvm%.zip" 89853ceeae5863c9e69b13576d0da910b586aff5b250a3a4c2951cd71b497158 || goto fail
"%sys%\tar.exe" -xf "%tool%\%llvm%.zip" -C "%tool%" "%llvm%/bin" || goto fail
echo [2/4] Сборка модуля устройств. Это может занять несколько минут.
cd /d "%base%\Source\batteryhub" || goto fail
"%rust%\bin\cargo.exe" build --locked --release --bin batteryhub-json || goto fail
copy /y "%CARGO_TARGET_DIR%\release\batteryhub-json.exe" "%out%\" >nul || goto fail
cd /d "%base%\Source" || goto fail
echo [3/4] Сборка Volt и Volt Studio
for %%A in (Volt Studio) do (
  "%csc%" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:Volt.ico /main:%%A "/out:%out%\%%A.exe" /r:System.Web.Extensions.dll Hub.cs Style.cs Reader.cs Pads.cs Art.cs History.cs Volt.cs Strip.cs Install.cs Config.cs Studio.cs Frost.cs Design.cs ControlPanel.cs Audio.cs Hardware.cs GearPage.cs IceFrame.cs Adaptive.cs Effects.cs Widgets.cs BarTools.cs || goto fail
)
move /y "%out%\Studio.exe" "%out%\VoltStudio.exe" >nul || goto fail
for %%A in (Notices.txt BatteryHub-LICENSE.txt) do copy /y "%%A" "%out%\" >nul || goto fail
echo [4/4] Установка в "%dest%"
if /i "%~1"=="--test" goto copyfiles
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop'; if(Get-Process VoltStudio -ErrorAction SilentlyContinue){throw 'Закройте Volt Studio и повторите запуск.'}; $e=$null; if([Threading.EventWaitHandle]::TryOpenExisting('Local\VoltTrayQuitV4',[ref]$e)){[void]$e.Set();$e.Dispose()}; Get-Process Volt,batteryhub-json -ErrorAction SilentlyContinue | Where-Object { [IO.Path]::GetDirectoryName($_.Path) -eq $env:dest } | ForEach-Object {if(!$_.WaitForExit(15000)){throw 'Закройте Volt и повторите запуск.'}}; exit 0" || goto fail
:copyfiles
if not exist "%dest%" mkdir "%dest%" || goto fail
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop'; $names='Volt.exe','VoltStudio.exe','batteryhub-json.exe','Notices.txt','BatteryHub-LICENSE.txt';$id=[guid]::NewGuid().ToString();$done=@();try{foreach($n in $names){$p=Join-Path $env:dest $n;$source=Join-Path $env:out $n;$tmp=$p+'.'+$id+'.tmp';[IO.File]::Copy($source,$tmp);if((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $tmp).Hash){throw $n};if([IO.File]::Exists($p)){[IO.File]::Replace($tmp,$p,$p+'.'+$id+'.bak')}else{[IO.File]::Move($tmp,$p)};$done+=$p}}catch{foreach($p in $done){$bak=$p+'.'+$id+'.bak';if([IO.File]::Exists($bak)){[IO.File]::Replace($bak,$p,$null)}else{[IO.File]::Delete($p)}};throw};foreach($p in $done){[IO.File]::Delete($p+'.'+$id+'.bak')}" || goto fail
if /i "%~1"=="--test" exit /b 0
"%ps%" -NoProfile -Command "$ErrorActionPreference='Stop';$exe=Join-Path $env:dest 'Volt.exe';$q=[char]34+$exe+[char]34;$key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Uninstall\VoltTray');$props=@{DisplayName='Volt';DisplayVersion='7.4.0';DisplayIcon=$exe;InstallLocation=$env:dest;UninstallString=$q+' --uninstall';NoModify=1;NoRepair=1};foreach($k in $props.Keys){$key.SetValue($k,$props[$k])};$key.Close();[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('Software\Microsoft\Windows\CurrentVersion\Run').SetValue('VoltTray',$q);$shell=New-Object -ComObject WScript.Shell;foreach($n in 'Volt','Volt Studio'){$s=$shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) ($n+'.lnk')));$s.TargetPath=Join-Path $env:dest ($n.Replace(' ','')+'.exe');$s.WorkingDirectory=$env:dest;$s.Save()}" || goto fail
endlocal
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "$ErrorActionPreference='Stop'; $dir=Join-Path $env:LOCALAPPDATA 'Programs\VoltTray'; $app=Start-Process -FilePath (Join-Path $dir 'Volt.exe') -WorkingDirectory $dir -PassThru; if ($app.WaitForExit(5000)) {throw ('Volt exited with code '+$app.ExitCode)}; $evt=[Threading.EventWaitHandle]::OpenExisting('Local\VoltTrayQuitV4'); $evt.Dispose(); Write-Host ('Volt PID '+$app.Id)" || goto fail
echo Готово. Настройки находятся в меню Пуск — Volt Studio.
exit /b 0

:rust
set "pkg=%~1-1.100.1-%triple%"
call :fetch "%pkg%.tar.gz" "https://static.rust-lang.org/dist/2026-11-27/%pkg%.tar.gz" %~3 || exit /b 1
"%sys%\tar.exe" -xf "%tool%\%pkg%.tar.gz" -C "%rust%" --strip-components 2 "%pkg%/%~2" || exit /b 1
exit /b 0
:fetch
set "file=%tool%\%~1"
echo %~1
if exist "%file%" goto verify
"%sys%\curl.exe" --proto "=https" --proto-redir "=https" --fail --location --retry 3 --output "%file%.part" "%~2" || exit /b 1
move /y "%file%.part" "%file%" >nul || exit /b 1
:verify
"%ps%" -NoProfile -Command "if((Get-FileHash -LiteralPath $env:file -Algorithm SHA256).Hash -ne '%~3'){throw 'SHA-256 mismatch'}" || exit /b 1
exit /b 0
:fail
echo Ошибка сборки или установки. Проверьте сообщение выше и инструкцию.
if /i not "%~1"=="--test" pause
exit /b 1
