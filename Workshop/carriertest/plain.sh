cd /d/KSP_Dev/carriertest; C="ELE Missile Carrier"
until [ -s r3_lean.txt ] && grep -qE "STATE|NOT STARTED|BUSY" r3_lean.txt; do sleep 5; done
bash safe.sh || exit 5; bash build.sh || exit 6
cp -r /d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics/Parts/* /d/KSP_Dev/KSP_CarrierStock/GameData/BDArmoryAvionics/Parts/
G=KSP_CarrierStock bash run3.sh "fly:$C Scud,fly:$C Tomahawk,fly:$C ICBM,fly:$C Nightfall,fly:$C Firebrand,fly:$C empty" 1700 "$C Scud" > r6_st.txt 2>&1
bash safe.sh || exit 5
G=KSP_CarrierStock bash run3.sh "load:$C Scud,load:$C Nightfall,load:$C ICBM" 1500 "ELE Heavy Missile Loader empty" > r7_st.txt 2>&1
grep -hE "FAIL|ERROR|STATE|ALLDONE" r6_st.txt r7_st.txt | cut -c1-250; grep -hc PASS r6_st.txt r7_st.txt
