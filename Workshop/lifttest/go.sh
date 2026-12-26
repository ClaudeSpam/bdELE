#!/bin/bash
# go.sh "<craft>" cmds...  start one fresh hidden copy, in the background
cd /d/KSP_Dev/lifttest; bash stop.sh; sleep 1; mv -f /d/KSP_Dev/KSP_Stock3/KSP.log /d/KSP_Dev/KSP_Stock3/KSP_prev.log 2>/dev/null; cp open.sh open_run.sh; C="$1"; shift
(nohup bash open_run.sh "$C" 3000 "$@" > r3.txt 2>/dev/null &); (nohup powershell -NoProfile -File guard.ps1 >/dev/null 2>&1 &); sleep 10
