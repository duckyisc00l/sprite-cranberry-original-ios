"""Point the game's own UnityEngine.Input calls at TInput (ci/touch/TouchControls.cs).

TInput passes the real input through unchanged and adds the touch controls, so this is the
only change to the game's scripts. Only `Input.` as a whole word is touched (not
InputSystem, PlayerInput, InputAction ...).

Usage: python3 patch.py <project>   (idempotent; prints what it changed)
"""
import glob
import os
import re
import shutil
import sys

proj = sys.argv[1]
here = os.path.dirname(os.path.abspath(__file__))
pat = re.compile(r"(?<![\w.])Input\.")
total = 0
# only the game's own assembly: Assembly-CSharp-firstpass compiles first and cannot see TInput
# (it holds LeanTween's demo scripts here)
for d in ("Assets/Scripts/Assembly-CSharp",):
    for p in glob.glob(os.path.join(proj, d, "**/*.cs"), recursive=True):
        s = open(p, encoding="utf-8-sig").read()
        n = len(pat.findall(s))
        if n:
            open(p, "w", encoding="utf-8").write(pat.sub("TInput.", s))
            total += n
            print(f"- {os.path.relpath(p, proj)}: {n}")
dst = os.path.join(proj, "Assets/Scripts/Assembly-CSharp/TouchControls.cs")
shutil.copy(os.path.join(here, "TouchControls.cs"), dst)
print(f"{total} input calls now go through TInput; TouchControls.cs added")
