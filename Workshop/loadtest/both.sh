# both.sh <list for Retooled> <list for plain KSP> <secs>
cd /d/KSP_Dev; [ "$1" != - ] && (G=KSP_LoadTest bash loadtest/crate.sh $1 $3 > loadtest/r_a.txt 2>&1) & cd /d/KSP_Dev; [ "$2" != - ] && (G=KSP_LoadStock bash loadtest/crate.sh $2 $3 > loadtest/r_b.txt 2>&1) & wait
[ "$1" != - ] && { echo "=== RETOOLED"; cut -c1-330 /d/KSP_Dev/loadtest/r_a.txt; }; [ "$2" != - ] && { echo "=== PLAIN"; cut -c1-330 /d/KSP_Dev/loadtest/r_b.txt; }
