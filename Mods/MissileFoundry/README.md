# Missile Foundry

A Kerbal Space Program mod: shape your own guided missile or bomb as one solid part. Needs BDArmory. Runs in KSP 1.12.5 and KSP Retooled.

- Find "Foundry Missile" in the BDArmory category, under Missiles. Right-click it in the VAB or SPH and choose "Shape this missile".
- Start from a ready-made design, or drag the points on the missile itself.
- The missile can be the first part of a craft. When you fire it, whatever is attached to it lets go and stays with you.
- "Edit the points round this section" on the Body tab opens the cross-section editor: 32 points you can drag, in the window or on the missile, with mirror, soft pull, copy and paste, and ready-made outlines.
- Attach it by its side, its top, or the point under its tail. The tail point moves back when you add boosters.
- Motor and Stages: pick an engine for the missile and for each of up to two boosters. Solid pushes hardest. Liquid can be shut off and lit again. Ramjets need air and about Mach 1.2, so put a booster under them. Jets and propellers are slow and go far. "None" makes the last stage a glider.
- Rules: up to 8 lines like "when the target is closer than 12 km, light the next motor". A rule can light, stop or throttle a motor, drop a stage, let go of warheads, set off the warhead, change to another of BDArmory's flight modes, or switch to the second seeker. Each rule works once.
- Warhead: normal, nuclear, or up to 8 separate warheads. The biggest nuclear yield depends on the weight of the warhead section. Separate warheads can be gliders, simple cones or one of your own saved designs.
- Flight: way to fly, what to do near the target, what it may be used against, cruise height, burst height, turn limit and firing range. "Auto" leaves the value to the mod.
- "Save as..." keeps it the way you choose: as its own part, as a design to edit later, or both. You also choose whether the part is listed under Missiles, Bombs or Torpedoes.
- Weight, balance, drag, speed and range are worked out from the real shape. BDArmory's own guidance does all the flying; this mod adds none.

Your own parts are the .cfg files in `GameData/MissileFoundry/MyMissiles`. Your designs are in `GameData/MissileFoundry/PluginData/Designs`. Keep both folders when you update the mod.

Someone who opens your craft needs your part file if the craft uses a missile saved as its own part. The shapeable missile carries its shape inside the craft file.

## Credits
The idea of player-shaped missiles comes from BDModularMissileParts and Procedural Parts. The point-by-point body shaping is inspired by Flyout. No code or art from any of them is used. BDArmory (BDArmory Continued / BDArmory Plus teams) does the targeting, guidance and explosions.
