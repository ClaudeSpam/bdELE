# Rules for the forks, 26 Dec (written by the main session)
The user approved ALL grey shapes on 26 Dec ("Ok paint and add everything", "implement everything") and asked for one fork per job.

1. Touch only your own job's files. In the shared mod (bdELE/BDArmoryAvionics) add new files; if you must change a file that exists, make a small edit, re-read it just before, and name it in your report.
2. Do not redo the approved shape. Paint, export, make it work. Workflow: blender/WORKFLOW.md. No soot. Unique material names, unique PartModule names.
3. Aircraft, vehicles and ships are ONE part with gear, AI pilot, weapon manager and radar built in.
4. Weapons: only connect to missiles, guns and behaviours that already exist in BDArmory or our mod. No new guidance, seeker or fuze work. Leave the LR-240 alone.
5. Build only through the lock: `cd /d/KSP_Dev; bash navy/lock.sh build bash build.sh 40`. Blender bakes: `bash navy/lock.sh bake ...` (one at a time, the PC is shared).
6. TEST GAME: only the main session starts or stops games and copies into KSP_PlayCheck. Write your test as a new file in warm/tests with your own tag, check that it compiles, and hand over the tag.
7. INSTALL: never write into KSP_Retooled (the user's game). The main session installs after the joint test. Never close the user's KSP or Blender.
8. Stay economical: few renders, no subagents, short output. Keep backups; delete nothing you did not make.
9. When done, write worklist/done_<job>.md: what works, what does not, files changed, the finished mod folder(s) to copy, the test tag. Say honestly what is untested. If you run out of usage, write the same file with what is left.
