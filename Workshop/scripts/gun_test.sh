# gun_test.sh <until> <timeout> <<< commands : runs the gunship in the hidden copy
cd /d/KSP_Dev; printf "${3:-ELE Wraith Attack Helicopter}" > KSP_Stock2/eletest_craft.txt; cat > KSP_Stock2/eletest_cmd.txt; rm -f KSP_Stock2/eletest_out.txt
powershell -NoProfile -File hidden_t.ps1 -Ksp 'D:\KSP_Dev\KSP_Stock2' -Until "$1|ELETestFlight\+.*MoveNext" -Timeout $2; grep -v " born " KSP_Stock2/eletest_out.txt | cut -c1-560
