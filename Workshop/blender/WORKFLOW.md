# How to build a good-looking KSP vehicle (made with the ELE Shard, folder blender/shardjet)

The old planes looked bad because they were assembled from separate lofts and boxes that met in ugly seams. Do this instead.

1. **Sizes first.** One `shape.py` holds every point. Work out area, lift centre, balance, tail strike and nose wheel load there. Every other script reads it.
2. **Draw it and get a yes.** Dimension sheet plus plain grey pictures from several sides. No paint until the user likes the shape.
3. **One closed skin.** The whole outside is a single solid. Check that it has 0 open edges and a sane volume.
   - Faceted: every plate flat, creases shared between wing and body, back edges parallel, 1-step bevel.
   - Round: one smooth hull with real wing sections, never a tube with wings stuck on.
4. **Cut, never stack.** Wells, bays, cockpit, intakes and slots are pockets cut out of the solid (`solid.py`: `boo`, `prism`). A pocket has walls and a floor, so nothing can be hollow or see-through. Check open edges again.
5. **Doors come from the same skin** (`skin()`), a few mm smaller, with thickness and ribs. Flaps are the intersection of the hull with a cutter; the wing loses the same cutter grown by a small gap.
6. **One hinge table** (`HINGE` in shape.py) feeds both the preview and the game export, so they cannot disagree. Hinges follow the sloped edge of the door.
7. **Joints follow the structure:** facet edges, spars, ribs. No even grid. No soot. No lettering on mirrored parts.
8. **Cockpit is one closed tub** with the same walls as the pocket. View it from the pilot's eyes before baking. Labels must fit their keys.
9. **Look at a quick grey build after every change** (`build.py quick`, `v.sh quick`), bake only once at the end (about 9 minutes at 4096).
10. **Paint, export, configs, craft file, silent test, then install.** Test doors, gear, bay, trip, AI and fuel. Look at screenshots, not only at log lines.

## One-piece aircraft (rule since 2026-12-25)
The whole plane is one part. Template: `blender/shard1/`. Left wing and fin are mirrored in export.py; every hinge runs from the body outwards;
each control surface is a `ModuleELEFlap` with its own `at` and `tilt`; gear names carry a suffix per leg and gen_cfg numbers `baseModuleIndex`;
weapon manager, AI pilot, radar, `ModuleTargetingCamera` (camera and housing side by side, never nested) and `ModuleELERails` are in the config.
