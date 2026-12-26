# go.sh [tags,comma]: builds the tests, hands them to the running game. warm.sh starts the game.
main() { cd /d/KSP_Dev/warm; s=$(date +%s); mkdir -p run dll; dotnet build tests -c Release -v q -nologo -p:Stamp=$s -o tests/out 2>&1 | grep -E "error" | sort -u | cut -c1-240 | head -30; [ -f tests/out/Warm$s.dll ] || { echo BUILD FAILED; return 1; }; mv tests/out/Warm$s.dll dll/; rm -f run/out.txt; printf "D:/KSP_Dev/warm/dll/Warm$s.dll\n$1\n" > run/go.tmp; mv run/go.tmp run/go.txt; echo handed over; }
main "$@"; exit
