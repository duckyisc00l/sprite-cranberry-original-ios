#!/bin/bash
# Unzip a fast route's Simulator app (Payload/<name>.app) and run it with run.sh; put the result in the job summary.
# Usage: ci/sim/run-zip.sh <app.zip> <out dir> [wait seconds] [steps file]
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
ZIP="$1"; OUT="$2"; WAIT="${3:-30}"; STEPS="${4:-}"
rm -rf /tmp/simx && mkdir -p /tmp/simx && (cd /tmp/simx && unzip -q "$OLDPWD/$ZIP" 2>/dev/null || unzip -q "$ZIP")
APP=$(find /tmp/simx -maxdepth 2 -name '*.app' | head -1)
EXE=$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$APP/Info.plist")
echo "app: $(basename "$APP") ($(lipo -archs "$APP/$EXE" 2>/dev/null)) on a $(uname -m) Mac"
"$HERE/run.sh" "$APP" "$OUT" "$WAIT" "$STEPS"; r=$?
{ echo "### Simulator ($(uname -m) Mac)"; head -1 "$OUT/sim.md"; echo; echo '```'; sed -n '/## where the time went/,$p' "$OUT/sim.md"; echo '```'; } >> "${GITHUB_STEP_SUMMARY:-/dev/null}"
sed -n '/## where the time went/,$p' "$OUT/sim.md"
exit $r
