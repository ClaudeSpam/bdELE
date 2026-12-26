#!/bin/bash
# models, textures, configs, dll and craft into mod/. export.sh "groups"
cd "$(dirname "$0")"; O=$(cygpath -m "$PWD/out/mu"); G=mod/ELEAmphib; mkdir -p out/mu $G/Parts $G/Spaces $G/Plugins
for w in ${1:-hull house arms iva}; do timeout 110 "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -t 1 --factory-startup --python-exit-code 1 -P export.py -- $O $w > log_x_$w.txt 2>&1 & done; wait
for w in ${1:-hull house arms iva}; do grep -E "^MU|Error|line [0-9]+, in" log_x_$w.txt | cut -c1-140; done
python twin.py; for f in out/mu/*.mu; do case $f in *IVA.mu) cp $f $G/Spaces/;; *) cp $f $G/Parts/;; esac; done
for t in Hull House Arms; do [ -f Amp$t.dds ] && cp -u Amp$t.dds Amp${t}_NRM.dds Amp${t}_GLOW.dds $G/Parts/; done; cp -u AmpHouse*.dds $G/Spaces/ 2>/dev/null
python gen_cfg.py && python craft.py
