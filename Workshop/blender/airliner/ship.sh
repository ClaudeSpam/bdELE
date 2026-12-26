#!/bin/bash
# slim the maps, copy models, textures and craft into the mod
cd /d/KSP_Dev/blender/airliner; G=/d/KSP_Dev/bdELE/BDArmoryAvionics/GameData/BDArmoryAvionics; mkdir -p $G/Parts/Airliner $G/Spaces/Airliner craft
python ../airlifter/slim.py tex MerBodyAir:2048:1024 MerBitsCiv:2048:1024 MerHold:1024:1024 MerCab:2048:2048
for f in out_mu/*.mu; do case $f in *IVA.mu) cp $f $G/Spaces/Airliner/;; *) cp $f $G/Parts/Airliner/;; esac; done
for t in MerBodyAir MerBodyCargo MerBodyTanker MerBodySentry MerBitsCiv MerBitsMil MerHold MerBodyAir_NRM MerBodyAir_GLOW MerBitsCiv_NRM MerBitsCiv_GLOW MerHold_NRM MerHold_GLOW; do cp tex/$t.dds $G/Parts/Airliner/; done; cp tex/MerCab*.dds $G/Spaces/Airliner/
python gen_cfg.py && python craft.py craft; du -sh $G/Parts/Airliner $G/Spaces/Airliner
