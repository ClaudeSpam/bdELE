#!/bin/bash
# lock.sh <game|bake|build> <command...> : waits for its turn, runs the command, frees the turn. One holder per name.
n=$1; shift; L=/d/KSP_Dev/navy/.lock_$n
until mkdir $L 2>/dev/null; do
  p=$(cat $L/pid 2>/dev/null); if [ -n "$p" ] && ! kill -0 $p 2>/dev/null; then rm -f $L/pid $L/who; rmdir $L 2>/dev/null; continue; fi
  sleep 3; done
echo $$ > $L/pid; echo "$(date +%T) $*" > $L/who; trap 'rm -f $L/pid $L/who; rmdir $L' EXIT
"$@"
