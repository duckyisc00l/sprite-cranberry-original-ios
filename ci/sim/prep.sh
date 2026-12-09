#!/bin/bash
# Get the iPhone Simulator ready IN THE BACKGROUND while the job does other work (download, build...).
# Start it as early as possible in a Mac job:   ci/sim/prep.sh &
# (a process left running keeps going into the next steps of the same job). ci/sim/run.sh waits for it.
#
# On a GitHub Mac a never-used simulator takes about 5 minutes to boot, AXe from Homebrew several more
# (brew loads every tap on the image), and frames.swift is compiled on each run. Done here, in parallel:
#   /tmp/simprep/udid        the simulator, booted          (+ boot.done)
#   /tmp/simprep/axe/...     AXe from its GitHub release     (+ axe.done; SIM_AXE_VERSION picks a release)
#   /tmp/simprep/frames      frames.swift compiled once      (+ frames.done)
#   /tmp/simprep/pil         a Python venv with Pillow       (+ pil.done)
# Env: SIM_DEVICE as in run.sh. Log: /tmp/simprep/prep.log (with seconds since start).
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
P=/tmp/simprep; mkdir -p "$P"; : > "$P/prep.log"
T0=$(date +%s)
log() { echo "[+$(( $(date +%s) - T0 ))s] $*" >> "$P/prep.log"; }
command -v timeout > /dev/null || timeout() { local s="$1"; shift; perl -e 'alarm shift; exec @ARGV or exit 127' "$s" "$@"; }

# 1. pick and boot the simulator, ONLY when the job builds nothing meanwhile (SIM_PREP_BOOT=1, set by fast-sim.yml).
# A first boot is CPU-heavy: idle it took 56 s on macos-15 (Apple chip) and 363 s on macos-15-intel, but beside a
# build it took 10 minutes on macos-15 and made the build itself 9x slower on Intel (lab, December 2026).
# Without SIM_PREP_BOOT=1 run.sh boots it after the build, as before.
want_boot=${SIM_PREP_BOOT:-0}
# written at once, so run.sh waits for this boot even before the (slow, ~2 min on a fresh runner) device list is back
[ "$want_boot" = 1 ] && echo "${SIM_DEVICE:-}" > "$P/boot.wanted"
[ "$want_boot" = 1 ] && (

  UDID=$(xcrun simctl list devices available -j | SIM_DEVICE="${SIM_DEVICE:-}" python3 -c "
import json,os,sys,re
d=json.load(sys.stdin)['devices']; want=os.environ['SIM_DEVICE']
rts=sorted([k for k in d if 'iOS' in k], key=lambda k:[int(x) for x in re.findall(r'\d+',k)])
# Intel Macs boot an older iOS faster (lab: iOS 18.5 in 221 s, iOS 26.2 in 363 s); Apple-chip Macs the newest
# (56 s vs 67 s). SIM_RUNTIME=newest|oldest overrides.
order=os.environ.get('SIM_RUNTIME') or ('oldest' if os.uname().machine=='x86_64' else 'newest')
for rt in (rts if order=='oldest' else list(reversed(rts))):
    ph=[x for x in d[rt] if x['name'].startswith('iPhone') and want in x['name']]
    if ph: print(ph[-1]['udid']); break")
  echo "$UDID" > "$P/udid"; echo "${SIM_DEVICE:-}" > "$P/device"; log "simulator $UDID: booting"
  xcrun simctl boot "$UDID" 2>/dev/null; timeout 900 xcrun simctl bootstatus "$UDID" -b > /dev/null 2>&1
  for dom in com.apple.keyboard.ContinuousPath com.apple.Preferences; do
    xcrun simctl spawn "$UDID" defaults write "$dom" DidShowContinuousPathIntroduction -bool true 2>/dev/null
    xcrun simctl spawn "$UDID" defaults write "$dom" KeyboardContinuousPathEnabled -bool false 2>/dev/null; done
  date +%s > "$P/boot.done"; log "simulator booted"
) &
[ "$want_boot" = 1 ] || log "no background boot (SIM_PREP_BOOT unset: run.sh boots it after the build)"

# 2. AXe from its GitHub release (a ready-built program; no Homebrew)
(
  mkdir -p "$P/axe"; cd "$P/axe" || exit
  if [ -n "${SIM_AXE_VERSION:-}" ]; then gh release download "$SIM_AXE_VERSION" -R cameroncooke/AXe -p '*.tar.gz' --clobber > /dev/null 2>&1
  else gh release download -R cameroncooke/AXe -p '*.tar.gz' --clobber > /dev/null 2>&1; fi
  for t in *.tar.gz; do [ -f "$t" ] && tar xzf "$t"; done
  ab=$(find "$P/axe" -type f -name axe -perm -u+x | head -1)
  if [ -n "$ab" ] && "$ab" --version > /dev/null 2>&1; then echo "$ab" > "$P/axe.path"; log "AXe ready: $("$ab" --version 2>&1 | head -1)"
  else log "AXe release download failed (run.sh falls back to Homebrew)"; fi
  echo "${SIM_AXE_VERSION:-latest}" > "$P/axe.version"
  touch "$P/axe.done"
) &

# 3. the recording's frame grabber, compiled once
(
  timeout 300 xcrun -sdk macosx swiftc -O "$HERE/frames.swift" -o "$P/frames" > "$P/frames.log" 2>&1 && log "frames.swift compiled" || log "frames.swift compile failed (run.sh uses 'swift' instead)"
  touch "$P/frames.done"
) &

# 4. Pillow for the GIF and contact sheet
(
  python3 -m venv "$P/pil" > /dev/null 2>&1 && timeout 300 "$P/pil/bin/pip" install -q pillow > /dev/null 2>&1 && log "Pillow ready" || log "Pillow install failed"
  touch "$P/pil.done"
) &

wait
log "all ready"
touch "$P/all.done"
