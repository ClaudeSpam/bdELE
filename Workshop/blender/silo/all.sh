cd /d/KSP_Dev/blender/silo; B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"; O=/d/KSP_Dev/silo/mod/ELESilo/Parts/Silo
"$B" -b -t 4 --factory-startup --python-exit-code 1 -P build.py -- full >b.log 2>&1 || { tail -5 b.log; exit 1; }; python paint.py || exit 1
"$B" -b -t 2 --factory-startup --python-exit-code 1 -P export.py -- D:/KSP_Dev/silo/mod/ELESilo/Parts/Silo > x.log 2>&1; grep -E "Error|MU|line " x.log; cp Silo.dds Silo_NRM.dds Silo_GLOW.dds $O/; ls -la $O; echo ALLBAKED
