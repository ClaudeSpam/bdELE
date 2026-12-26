# quiet_tests.sh : sound off in every KSP test copy's settings, and in the ones running now. The user's own game (KSP_Retooled) is left alone.
cd /d/KSP_Dev; for d in KSP_*/; do d=${d%/}; case $d in KSP_Retooled|KSP_Stock) continue;; esac; f=$d/settings.cfg; [ -f $f ] && [ ! -L $f ] && sed -i -E 's/^((MASTER|SHIP|AMBIENCE|MUSIC|UI|VOICE)_VOLUME = )[0-9.]+/\10/' $f; done
powershell -NoProfile -ExecutionPolicy Bypass -File mute_tests.ps1
