#!/bin/bash
# builds the console checks and runs their five independent parts side by side; exit code = number of failed parts
cd "$(dirname "$0")/Tests" && dotnet build -v q -nologo -o ../out/tests 2>&1 | grep -E " error " | sort -u | head -20; cd ..; bad=0; ids=()
for p in chart sail battle life orders; do ./out/tests/Tests.exe $p > out/check_$p.txt 2>&1 & ids+=($!); done
for i in ${ids[@]}; do wait $i || bad=$((bad+1)); done
if [ "$1" = -v ]; then cat out/check_*.txt; else grep -hE "^FAIL|failed|xception|^ {5}|^   at" out/check_*.txt; fi; echo "parts failed: $bad"; exit $bad
