cd /d/KSP_Dev/blender/airliner
(python paint.py body Air 2>&1 | tail -2; python paint.py body Tanker 2>&1 | tail -2; python paint.py inter 2>&1 | tail -2) &
(python paint.py body Cargo 2>&1 | tail -2; python paint.py body Sentry 2>&1 | tail -2) &
wait; echo ALLPAINT; date
