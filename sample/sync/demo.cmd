@echo off
rem The same as demo.sh, for Windows: a hub and two nodes on this machine.
rem usage: demo.cmd <port> <the program>      demo.cmd 18801 sync.exe
setlocal
set S=%TEMP%\sangre-%RANDOM%%RANDOM%
set TOKEN=t
set HUB=http://127.0.0.1:%1/data
set SANGRE_NODE=9
set SANGRE_STORE=%S%\hub
set DO=hub
set PORT=%1
set PROGRAM=%2
start "" /b %2 > nul 2>&1
:wait
curl -s -o nul -m 2 http://127.0.0.1:%1/ || goto wait
call :a add Ana 12
call :a add Bruno 3
call :b add Carla 7
echo node 1 syncs:
call :a sync
echo node 2 syncs:
call :b sync
echo node 1 syncs again:
call :a sync
echo node 1 has:
call :a list
echo node 2 has:
call :b list
echo node 2's log:
call :b log
echo nothing new:
call :a sync
call :b sync
taskkill /f /im %~nx2 > nul 2>&1
exit /b

:a
set SANGRE_NODE=1
set SANGRE_STORE=%S%\a
goto run
:b
set SANGRE_NODE=2
set SANGRE_STORE=%S%\b
:run
set DO=%1
set NAME=%2
set SEATS=%3
%PROGRAM%
exit /b
