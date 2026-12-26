#!/bin/bash
# run.sh "<craft>" timeout cmd...   sync my mod files into my own test copy, run hidden, print the results
K=/d/KSP_Dev/KSP_Stock3; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; T=$K/GameData/BDArmoryAvionics; C="$1"; TO=$2; shift 2
mkdir -p $T/Parts/Destroyer $T/Spaces/Destroyer; cp -u $G/Parts/Destroyer/* $T/Parts/Destroyer/; cp -u $G/Spaces/Destroyer/* $T/Spaces/Destroyer/; cp "/d/KSP_Dev/bdELE/BDArmoryAvionics/Ships/SPH/ELE Halberd Destroyer.craft" $K/Ships/SPH/; mkdir -p $T/Parts/Airlifter $T/Spaces/Airlifter $K/GameData/LiftTest; cp -u $G/Parts/Airlifter/* $T/Parts/Airlifter/; cp -u $G/Spaces/Airlifter/* $T/Spaces/Airlifter/; cp -u $G/Patches/*.cfg $T/Patches/; cp -u $G/Plugins/*.dll $T/Plugins/
mkdir -p $T/Parts/Submarine $T/Spaces/Submarine; cp -u $G/Parts/Submarine/* $T/Parts/Submarine/; cp -u $G/Spaces/Submarine/* $T/Spaces/Submarine/; cp -u $G/Sounds/*.wav $T/Sounds/; cp /d/KSP_Dev/bdELE/BDArmoryAvionics/Ships/SPH/ELE*Sub.craft $K/Ships/SPH/ 2>/dev/null
rm -f $K/GameData/ELETest/ELETest.dll; cp /d/KSP_Dev/lifttest/out/LiftTest.dll $K/GameData/LiftTest/; cp "/d/KSP_Dev/blender/airlifter/ELE Stratohaul.craft" $K/Ships/SPH/
printf '%s' "$C" > $K/eletest_craft.txt; printf '%s\n' "$@" > $K/eletest_cmd.txt; rm -f $K/eletest_out.txt $K/eletest_ship.txt
powershell -NoProfile -ExecutionPolicy Bypass -File D:/KSP_Dev/hidden_kc.ps1 -Ksp D:/KSP_Dev/KSP_Stock3 -Timeout $TO; cat $K/eletest_out.txt 2>/dev/null | cut -c1-420
