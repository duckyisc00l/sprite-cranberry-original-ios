"""Point the game's input calls at TInput (ci/touch/TouchControls.cs).

TInput passes the real input through unchanged and adds the touch controls, so this is the
only change to the game's scripts. In the game's own scripts every `Input.` call (whole word)
is redirected; in the Standard Assets first-person controller (Assembly-CSharp-firstpass) the
`Input.` and `CrossPlatformInputManager.Get*` calls are. TouchControls.cs goes into firstpass,
which compiles first, so both assemblies can see TInput.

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
cpi = re.compile(r"\bCrossPlatformInputManager\.(GetAxisRaw|GetAxis|GetButtonDown|GetButtonUp|GetButton)\(")
total = 0
dirs = ("Assets/Scripts/Assembly-CSharp", "Assets/Plugins/Assembly-CSharp-firstpass/UnityStandardAssets/Characters/FirstPerson")
for d in dirs:
    for p in glob.glob(os.path.join(proj, d, "**/*.cs"), recursive=True):
        if os.path.basename(p) == "TouchControls.cs":
            continue
        s = open(p, encoding="utf-8-sig").read()
        n = len(pat.findall(s)) + len(cpi.findall(s))
        if n:
            s = pat.sub("TInput.", s)
            s = cpi.sub(r"TInput.\1(", s)
            open(p, "w", encoding="utf-8").write(s)
            total += n
            print(f"- {os.path.relpath(p, proj)}: {n}")
dst = os.path.join(proj, "Assets/Plugins/Assembly-CSharp-firstpass/TouchControls.cs")
shutil.copy(os.path.join(here, "TouchControls.cs"), dst)
print(f"{total} input calls now go through TInput; TouchControls.cs added")
