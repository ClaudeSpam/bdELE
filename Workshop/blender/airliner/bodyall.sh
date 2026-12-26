cd /d/KSP_Dev/blender/airliner; bash bake.sh body; bash exp.sh body
for p in "Air Tanker" "Cargo Sentry"; do (for l in $p; do python paint.py body $l 2>&1 | tail -1; done) & done; wait; bash ship.sh; echo ALLBODY; date
