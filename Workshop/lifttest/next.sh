#!/bin/bash
# next.sh <pid file line>  prints new output of the running test for up to 85 s, or until it is finished
K=/d/KSP_Dev/KSP_Stock3; S=$HOME/AppData/Local/Temp/claude/s/992877643873/scratchpad/seen; [ "$1" = new ] && echo 0 > $S; for i in $(seq 1 17); do sleep 3; grep -aq "done all" $K/eletest_out.txt 2>/dev/null && break; done
n=$(cat $S); tr -d '\0' < $K/eletest_out.txt | tail -n +$((n+1)) | grep -av "msl [0-9]* t" | cut -c1-${W:-300}; tr -d '\0' < $K/eletest_out.txt | wc -l > $S
