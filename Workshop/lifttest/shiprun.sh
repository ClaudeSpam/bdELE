#!/bin/bash
# shiprun.sh "<craft>" <seconds> cmdfile   opens a fresh hidden copy, feeds the ship commands once flying, waits for "done all"
K=/d/KSP_Dev/KSP_Stock3; bash /d/KSP_Dev/lifttest/go.sh "$1" "wait 3"
for i in $(seq 1 300); do sleep 2; grep -aq "flight ready" $K/eletest_out.txt 2>/dev/null && break; done; sleep 8; cp "$3" $K/eletest_ship.txt
n=0; for i in $(seq 1 $(($2/3))); do sleep 3; m=$(wc -l < $K/eletest_out.txt); grep -aq "done all\|quit" $K/eletest_out.txt && break; [ "$m" = "$n" ] && q=$((q+1)) || q=0; n=$m; [ "$q" -gt 45 ] && break; done
tr -d '\0' < $K/eletest_out.txt | cut -c1-330
