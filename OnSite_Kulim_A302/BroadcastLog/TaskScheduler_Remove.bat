@echo off
rem ==========================================================================================
rem  BroadcastLog - REMOVE from Task Scheduler (stop starting it automatically)
rem
rem  Double-click it. Windows asks for administrator permission.
rem  Removes every task that starts BroadcastLog.exe (whatever its name), then checks none is left.
rem  Safe to run again: if there is no task, it just says so.
rem
rem  Not touched: a BroadcastLog that is running now (it keeps running until closed or log off),
rem  and C:\BroadcastLog with its log files.
rem ==========================================================================================
setlocal
title BroadcastLog - remove from Task Scheduler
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
$TaskName = 'BroadcastLog'

function Say([string]$text, [string]$color = 'Gray') { Write-Host $text -ForegroundColor $color }

# Every task, in any Task Scheduler folder, named BroadcastLog or starting BroadcastLog.exe
function Get-LoggerTasks {
    @(Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object {
        $_.TaskName -eq $TaskName -or
        @($_.Actions | Where-Object { "$($_.Execute)" -like '*BroadcastLog.exe*' }).Count -gt 0 })
}

try {
    # 1. Administrator rights - needed to remove the task
    $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $isAdmin) {
        Say 'Administrator rights are needed - Windows will now ask for permission.' Yellow
        try { Start-Process -FilePath $bat -Verb RunAs }
        catch { Say 'Cancelled: administrator permission was not given. Nothing was changed.' Red; exit 1 }
        exit 3
    }

    # 2. Remove every task that starts BroadcastLog
    $tasks = @(Get-LoggerTasks)
    Say ''
    if ($tasks.Count -eq 0) { Say 'No BroadcastLog task found in Task Scheduler - nothing to remove.' Yellow }
    foreach ($t in $tasks) {
        Unregister-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath -Confirm:$false
        Say "Removed task: $($t.TaskPath)$($t.TaskName)" Green
    }

    # 3. Check none is left
    $left = @(Get-LoggerTasks).Count
    if ($left -ne 0) { Say "CHECK FAILED - $left task(s) still start BroadcastLog." Red; exit 1 }
    Say ''
    Say 'DONE - Task Scheduler no longer starts BroadcastLog.' Green
    Say 'Not changed:'
    Say '  - If BroadcastLog is running now, it keeps running until it is closed or the user logs off.'
    Say '  - C:\BroadcastLog and its log files are kept.'
    exit 0
}
catch {
    Say ''
    Say ('FAILED: ' + $_.Exception.Message) Red
    exit 1
}
