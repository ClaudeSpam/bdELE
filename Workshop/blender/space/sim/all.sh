cd /d/KSP_Dev/blender/space/sim; dotnet build -c Release -v q -nologo -o out 2>&1 | grep -E "error" | sort -u | head
run(){ timeout 100 ./out/sim.exe "$@" > r_$1_$2_$3.txt 2>&1; echo "$* | $(grep -hE "TOUCH|NOT DOWN" r_$1_$2_$3.txt) | $(tail -1 r_$1_$2_$3.txt | cut -c1-110)"; }
run 120 0 1.0 & run 100 0 .7 & run 300 0 1.35 & run 2863 0 .8 & wait; run 2863 0 1.3 -75 & run 150 51 1.1 & run 400 89 1 & run 1000 60 1 & wait; run 2863 0 .6 & run 500 0 1.6 & run 700 28 .9 & run 90 97 1.2 & wait
