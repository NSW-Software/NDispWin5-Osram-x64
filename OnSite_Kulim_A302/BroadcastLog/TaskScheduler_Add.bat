@echo off
rem ==========================================================================================
rem  BroadcastLog - ADD to Task Scheduler (start automatically at every log on)
rem
rem  Double-click it. Windows asks for administrator permission.
rem  Safe to run again: it replaces any existing BroadcastLog task, so there is only ever ONE.
rem
rem  What it does:
rem    1. Asks which account the logger should start for (default: the account logged on here).
rem    2. Copies BroadcastLog.exe to C:\BroadcastLog if it is not there yet.
rem    3. Removes every existing task that starts BroadcastLog.exe, and any Startup-folder
rem       shortcut to it, so the logger can never be started twice.
rem    4. Creates ONE task "BroadcastLog": at log on of that account, 30 s delay, runs only while
rem       that account is logged on, same privilege level as NDispWin, no 3-day time limit.
rem    5. Starts the logger now, unless it is already running.
rem ==========================================================================================
setlocal
title BroadcastLog - add to Task Scheduler
powershell -NoProfile -ExecutionPolicy Bypass -Command "$bat='%~f0'; $s=[IO.File]::ReadAllText($bat); Invoke-Expression $s.Substring($s.IndexOf('#'+'PS-BEGIN'))"
set rc=%errorlevel%
rem rc 3 = this window handed over to the administrator window Windows opened
if "%rc%"=="3" exit /b 0
echo.
pause
exit /b %rc%

#PS-BEGIN
# PowerShell part, run by the powershell line above. cmd never reaches this point.
$ErrorActionPreference = 'Stop'
$TaskName   = 'BroadcastLog'
$InstallDir = 'C:\BroadcastLog'
$Exe        = Join-Path $InstallDir 'BroadcastLog.exe'
$Here       = Split-Path -Parent $bat

function Say([string]$text, [string]$color = 'Gray') { Write-Host $text -ForegroundColor $color }

# Every task, in any Task Scheduler folder, named BroadcastLog or starting BroadcastLog.exe
function Get-LoggerTasks {
    @(Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object {
        $_.TaskName -eq $TaskName -or
        @($_.Actions | Where-Object { "$($_.Execute)" -like '*BroadcastLog.exe*' }).Count -gt 0 })
}

try {
    # 1. Administrator rights - needed to create the task
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $isAdmin) {
        Say 'Administrator rights are needed - Windows will now ask for permission.' Yellow
        try { Start-Process -FilePath $bat -Verb RunAs }
        catch { Say 'Cancelled: administrator permission was not given. Nothing was changed.' Red; exit 1 }
        exit 3
    }

    # 2. Which account the logger starts for: by default the person logged on at this PC
    #    (correct even if an administrator account was used to approve step 1)
    $user = (Get-CimInstance Win32_ComputerSystem).UserName
    if (-not $user) { $user = "$env:USERDOMAIN\$env:USERNAME" }
    Say ''
    Say "The logger will start every time this account logs on:  $user" White
    $answer = Read-Host 'Press Enter to accept, or type another account (DOMAIN\name)'
    if ($answer -and $answer.Trim()) { $user = $answer.Trim() }
    try { $sid = (New-Object Security.Principal.NTAccount($user)).Translate([Security.Principal.SecurityIdentifier]).Value }
    catch { Say "Account '$user' was not found. Nothing was changed." Red; exit 1 }

    # 3. Program files in C:\BroadcastLog (copied from this folder if missing)
    if (-not (Test-Path -LiteralPath $Exe)) {
        $src = Join-Path $Here 'BroadcastLog.exe'
        if (-not (Test-Path -LiteralPath $src)) { Say "BroadcastLog.exe is not in $InstallDir and not next to this script. Nothing was changed." Red; exit 1 }
        New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
        Copy-Item -LiteralPath $src -Destination $InstallDir
        $cfg = Join-Path $Here 'BroadcastLog.exe.config'
        if (Test-Path -LiteralPath $cfg) { Copy-Item -LiteralPath $cfg -Destination $InstallDir }
        Say "Copied BroadcastLog.exe to $InstallDir"
    }
    # The logger must be able to write its log there, whichever account runs it
    & icacls.exe $InstallDir /grant '*S-1-5-32-545:(OI)(CI)M' | Out-Null

    # 4. Privilege level: the same as NDispWin, so the logger receives the same Windows messages
    $runLevel = 'Highest'
    $why = 'NDispWin is not running, so it could not be checked - using the usual setting'
    $nd = Get-Process -Name 'NDispWin-Osram' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($nd) {
        $why = 'NDispWin could not be checked - using the usual setting'
        try {
            Add-Type -Namespace BL -Name Tok -MemberDefinition @'
[DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
[DllImport("advapi32.dll")] public static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
[DllImport("advapi32.dll")] public static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int length, out int returned);
[DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr handle);
'@
            $hp = [BL.Tok]::OpenProcess(0x1000, $false, $nd.Id)
            $ht = [IntPtr]::Zero; $elev = 0; $n = 0
            if ($hp -ne [IntPtr]::Zero -and [BL.Tok]::OpenProcessToken($hp, 8, [ref]$ht) -and
                [BL.Tok]::GetTokenInformation($ht, 20, [ref]$elev, 4, [ref]$n)) {
                if ($elev -ne 0) { $runLevel = 'Highest'; $why = 'NDispWin runs as administrator' }
                else             { $runLevel = 'Limited'; $why = 'NDispWin runs without administrator rights' }
            }
            if ($ht -ne [IntPtr]::Zero) { [void][BL.Tok]::CloseHandle($ht) }
            if ($hp -ne [IntPtr]::Zero) { [void][BL.Tok]::CloseHandle($hp) }
        } catch { }
    }

    # 5. Remove every existing way the logger could be started, so it never starts twice
    foreach ($t in Get-LoggerTasks) {
        Unregister-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath -Confirm:$false
        Say "Removed existing task: $($t.TaskPath)$($t.TaskName)"
    }
    $startupDirs = @([Environment]::GetFolderPath('CommonStartup'))
    $profDir = (Get-CimInstance Win32_UserProfile -Filter "SID='$sid'" -ErrorAction SilentlyContinue).LocalPath
    if ($profDir) { $startupDirs += Join-Path $profDir 'AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup' }
    $shell = New-Object -ComObject WScript.Shell
    foreach ($dir in $startupDirs) {
        if (-not $dir -or -not (Test-Path -LiteralPath $dir)) { continue }
        foreach ($lnk in Get-ChildItem -LiteralPath $dir -Filter *.lnk) {
            if ($shell.CreateShortcut($lnk.FullName).TargetPath -like '*BroadcastLog.exe') {
                Remove-Item -LiteralPath $lnk.FullName -Force
                Say "Removed Startup-folder shortcut: $($lnk.FullName)"
            }
        }
    }

    # 6. Create the ONE task
    $action    = New-ScheduledTaskAction -Execute $Exe -WorkingDirectory $InstallDir
    $trigger   = New-ScheduledTaskTrigger -AtLogOn -User $user
    $trigger.Delay = 'PT30S'
    $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel $runLevel
    $settings  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $TaskName -TaskPath '\' -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Description 'Starts BroadcastLog at log on. It records the Windows messages that can freeze NDispWin. Created by TaskScheduler_Add.bat.' -Force | Out-Null

    # 7. Check the result
    $all  = @(Get-LoggerTasks)
    $task = Get-ScheduledTask -TaskName $TaskName -TaskPath '\'
    $ok   = ($all.Count -eq 1) -and ("$($task.Principal.LogonType)" -eq 'Interactive') -and
            ("$($task.Settings.ExecutionTimeLimit)" -eq 'PT0S') -and ("$($task.Triggers[0].Delay)" -eq 'PT30S')
    Say ''
    if ($ok) { Say 'DONE - BroadcastLog task created.' Green }
    else     { Say 'CHECK FAILED - the task is not set up as expected (see below).' Red }
    Say ("  Task name .................. {0}" -f $task.TaskName)
    Say ("  Starts for ................. {0}, at log on, after 30 s" -f $user)
    Say ("  Runs only when logged on ... {0}" -f ("$($task.Principal.LogonType)" -eq 'Interactive'))
    Say ("  Privilege level ............ {0}  ({1})" -f $(if ($runLevel -eq 'Highest') { 'highest' } else { 'normal' }), $why)
    Say ("  3-day time limit ........... {0}" -f $(if ("$($task.Settings.ExecutionTimeLimit)" -eq 'PT0S') { 'off' } else { "ON ($($task.Settings.ExecutionTimeLimit))" }))
    Say ("  Tasks that start BroadcastLog: {0}  (must be 1)" -f $all.Count)
    if (-not $ok) { exit 1 }
    if (-not $nd) { Say '  If NDispWin normally runs WITHOUT administrator rights, run this again while NDispWin is open.' }

    # 8. Start it now, unless it is already running (never a second copy)
    Say ''
    if (Get-Process -Name BroadcastLog -ErrorAction SilentlyContinue) {
        Say 'BroadcastLog is already running - left as it is. The task takes over from the next log on.'
    } else {
        Start-ScheduledTask -TaskName $TaskName -TaskPath '\'
        Start-Sleep -Seconds 3
        if (Get-Process -Name BroadcastLog -ErrorAction SilentlyContinue) { Say 'BroadcastLog started now (minimised in the taskbar).' Green }
        else { Say "BroadcastLog did not start now (it only starts while $user is logged on). It will start at the next log on." Yellow }
    }
    exit 0
}
catch {
    Say ''
    Say ('FAILED: ' + $_.Exception.Message) Red
    exit 1
}
