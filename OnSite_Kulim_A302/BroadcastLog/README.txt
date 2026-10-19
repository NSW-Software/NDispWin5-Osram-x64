BROADCAST LOGGER - for the Kulim A302 machine
=============================================

WHAT IT IS
  A small standalone program that records every Windows system broadcast that can freeze
  NDispWin, and notes the moment NDispWin's screen stops responding. Both go into ONE log file on
  ONE clock, so the next freeze names its own trigger.

  It is passive. It does not load, call, change or restart NDispWin. It only listens.

FILES IN THIS FOLDER
  BroadcastLog.exe, BroadcastLog.exe.config   the logger
  TaskScheduler_Add.bat                       install + start automatically at every log on
  TaskScheduler_Remove.bat                    stop starting it automatically
  README.txt                                  this file


INSTALL  (recommended: one double-click)
----------------------------------------
  1. Log on with the account the operators use, and open NDispWin first. The script then gives
     the logger the same privilege level as NDispWin.
  2. Double-click  TaskScheduler_Add.bat  and approve the Windows permission prompt.
  3. It shows the account the logger will start for (the one logged on at the PC).
     Press Enter to accept, or type another account as DOMAIN\name.
  4. It then, by itself:
       - copies BroadcastLog.exe to C:\BroadcastLog (if not there yet)
       - removes any older BroadcastLog task and any Startup-folder shortcut to it
       - creates ONE task "BroadcastLog": at log on of that account, after 30 s, only while that
         account is logged on, same privilege level as NDispWin, no time limit
       - starts the logger now, unless it is already running
  5. Check the summary it prints. It should look like this:
       DONE - BroadcastLog task created.
         Task name .................. BroadcastLog
         Starts for ................. DOMAIN\operator, at log on, after 30 s
         Runs only when logged on ... True
         Privilege level ............ highest  (NDispWin runs as administrator)
         3-day time limit ........... off
         Tasks that start BroadcastLog: 1  (must be 1)
       BroadcastLog started now (minimised in the taskbar).
     "CHECK FAILED" or "FAILED" in red means it did not work. Photograph the window and send it.
  6. Press any key to close the window.

  Running TaskScheduler_Add.bat again is safe at any time. It replaces the task and never adds a
  second one. Run it again if NDispWin was not open the first time and NDispWin normally runs
  WITHOUT administrator rights.

  To stop starting it automatically: double-click  TaskScheduler_Remove.bat .
  It removes every task that starts BroadcastLog and checks that none is left. It does not stop a
  logger that is running now, and it keeps C:\BroadcastLog and its logs.

  How to tell it is running: a HEARTBEAT line appears in the log every hour. A missing hour means
  the logger was not running during that hour. Leave it running; closing it asks for confirmation.


INSTALL BY HAND  (only if the .bat files cannot be used)
--------------------------------------------------------
  1. Create the folder  C:\BroadcastLog  (NOT under Program Files: it must be able to write there).
  2. Copy BroadcastLog.exe and BroadcastLog.exe.config into it.
  3. Double-click BroadcastLog.exe. It starts minimised in the taskbar as
     "Broadcast Logger - leave running". By default it watches NDispWin-Osram.
     If it cannot write its log it will say so and refuse to start - it never runs blind.
  4. Make it start automatically with ONE of the methods below, never both.
     With both, two copies run and write to the same log file.

  First, check how NDispWin runs:
    Ctrl+Shift+Esc (Task Manager) > Details tab > right-click any column header >
    Select columns > tick "Elevated" > OK. Find NDispWin-Osram.exe in the list:
      Elevated = Yes  -> NDispWin runs as administrator. Use METHOD A with
                         "Run with highest privileges" TICKED.
      Elevated = No   -> use METHOD A with it UNTICKED, or METHOD B.
  Why: the logger must run at the same level as NDispWin, so that it receives the same Windows
  messages NDispWin receives. Method B cannot start a program as administrator at log on.

  METHOD A - Task Scheduler by hand
    1. Start > type  Task Scheduler  > open it.
    2. In the right-hand panel click  "Create Task..."
       (NOT "Create Basic Task" - it hides the settings needed below).
    3. GENERAL tab
         Name:  BroadcastLog
         "When running the task, use the following user account":
             click "Change User or Group..." and enter the account the operators log on
             with (the account NDispWin runs under).
         Select  (o) "Run only when user is logged on"          <- REQUIRED, see WARNING 1
         "Run with highest privileges":  tick if NDispWin shows Elevated = Yes (see above)
         Configure for:  Windows 10 (or Windows 11)
    4. TRIGGERS tab > New...
         Begin the task:  "At log on"                            <- NOT "At startup", see WARNING 1
         Settings:  (o) Specific user  - the same operator account
         Advanced settings:  tick "Delay task for:"  30 seconds
         Tick "Enabled" > OK
    5. ACTIONS tab > New...
         Action:          Start a program
         Program/script:  C:\BroadcastLog\BroadcastLog.exe
         Start in:        C:\BroadcastLog
         OK
    6. CONDITIONS tab
         UNTICK "Start the task only if the computer is on AC power"
    7. SETTINGS tab
         Tick    "Allow task to be run on demand"
         UNTICK  "Stop the task if it runs longer than: 3 days"  <- REQUIRED, see WARNING 2
         "If the task is already running, then the following rule applies":
             Do not start a new instance
         OK
    8. Test it now, without restarting:
         - If BroadcastLog is already running from the manual start, close it (answer Yes).
         - In Task Scheduler click "Task Scheduler Library", right-click BroadcastLog > Run.
         - BroadcastLog appears minimised in the taskbar, and today's log gets a new START line.
         - The task's "Last Run Result" shows "The task is currently running. (0x41301)".
    9. Check it after the next restart or log on (at a planned stop):
         - A new START line about 30 s after log on.
         - A "TARGET  NDispWin-Osram STARTED" line once NDispWin opens.
    To remove later: Task Scheduler Library > right-click BroadcastLog > Delete
    (or double-click TaskScheduler_Remove.bat).

  METHOD B - Startup folder shortcut  (only if NDispWin shows Elevated = No)
    1. Win+R > type  shell:startup  > Enter.
    2. Right-click in that folder > New > Shortcut > browse to C:\BroadcastLog\BroadcastLog.exe >
       Next > Finish.
    3. Check it after the next log on: a new START line in the log.
    To remove later: delete the shortcut from that folder.

  WARNING 1 - it must run in the logged-on desktop.
    Do NOT use the trigger "At startup", and do NOT select "Run whether user is logged on or not".
    Either way the logger runs hidden in a background session. It then receives none of the
    desktop's Windows messages and cannot see NDispWin's window. It would look as if it were
    running but log nothing useful.

  WARNING 2 - Task Scheduler's 3-day limit.
    The "Stop the task if it runs longer than 3 days" box is ticked by default. If it is left
    ticked, Task Scheduler silently kills the logger after 3 days of running.
    (TaskScheduler_Add.bat sets both of these correctly by itself.)


THE LOG
  C:\BroadcastLog\BroadcastLog_yyyyMMdd.log   (one file per day)

  Lines look like:
    2026-09-28 14:38:07.505  WM_SETTINGCHANGE    section="Policy"   <- Group Policy refresh
    2026-09-28 14:38:07.536  WM_DISPLAYCHANGE    bpp=32 res=1920x1080
    2026-09-28 14:38:20.292  TARGET              NDispWin-Osram UI HUNG

  Full list of line meanings: Section 2 of Kulim_A302_Freeze_OnSite_Procedure.txt.

AFTER THE NEXT FREEZE
  1. Find the line  "NDispWin-Osram UI HUNG".
  2. The real freeze began about 5 SECONDS BEFORE that line (Windows only calls a window hung
     after 5 s without responding - same as NDispWin's own watchdog).
  3. Look at the broadcasts in the ~10 seconds before that moment. That is the trigger.
  4. Send the log file back along with the usual Debug / Event / Process logs.

  Broadcasts proven (in simulation) to be able to freeze NDispWin:
    WM_SETTINGCHANGE (any section: Policy, Environment, intl, ImmersiveColorSet, ...)
    WM_SYSCOLORCHANGE, WM_THEMECHANGED, WM_DISPLAYCHANGE
  Proven NOT to freeze it:
    WM_TIMECHANGE, WM_POWERBROADCAST, WM_WTSSESSION_CHANGE, WM_FONTCHANGE

GROUP POLICY CHECKS
  The read-only checks for the Group Policy setting are in Section 1 of
  Kulim_A302_Freeze_OnSite_Procedure.txt.
