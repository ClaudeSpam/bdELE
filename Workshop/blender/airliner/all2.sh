cd /d/KSP_Dev/blender/airliner; bash bake.sh body; bash bake.sh inter; bash exp.sh body & bash exp.sh bits & wait; bash exp.sh iva
(python paint.py inter; python paint.py body Air; python paint.py body Tanker) 2>&1 | grep -i "error" & (python paint.py body Cargo; python paint.py body Sentry) 2>&1 | grep -i error & wait; bash ship.sh | tail -3; echo ALL2; date
