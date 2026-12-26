#!/bin/bash
# send.sh <seconds to wait> cmd...   feed commands to the open hidden game, print what is new until all are done
K=/d/KSP_Dev/KSP_Stock3; O=$K/eletest_out.txt; W=$1; shift; [ -f $K/eletest_cmd.txt ] && { echo "busy"; exit 1; }
cp "/d/KSP_Dev/blender/airlifter/ELE Stratohaul.craft" $K/Ships/SPH/; n=$(wc -l < $O 2>/dev/null || echo 0); L="${@: -1}"; printf '%s\n' "$@" > $K/eletest_cmd.txt
for i in $(seq 1 $((W/2))); do sleep 2; tail -n +$((n+1)) $O | grep -qF "done $L" && break; done; tail -n +$((n+1)) $O | cut -c1-340
