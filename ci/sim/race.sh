#!/bin/bash
# fast-sim.yml: decide whether this job ($ME: arm or intel) runs the Simulator, writing run=yes|no to $GITHUB_OUTPUT.
# The other job ($OTHER) counts as running once its "Get the iPhone Simulator ready" step has started (not skipped).
#   arm:   runs unless intel already took over.
#   intel: waits up to $ARM_GRACE seconds for the arm job to get a Mac; runs only if it never does.
set -u
R="$GITHUB_REPOSITORY"; RUN="$GITHUB_RUN_ID"
jobs() { gh api "repos/$R/actions/runs/$RUN/jobs?per_page=100" 2>/dev/null; }
# my full job name ("<caller job> / arm") from this runner's name, so several fast-sim calls in one run don't mix
mine=$(jobs | RN="$RUNNER_NAME" python3 -c "import json,os,sys;print(next((j['name'] for j in json.load(sys.stdin)['jobs'] if j.get('runner_name')==os.environ['RN']),''))")
prefix="${mine% / $ME}"; [ "$prefix" = "$mine" ] && prefix=""
other="${prefix:+$prefix / }$OTHER"
state() {   # queued | started (Simulator prep began) | skipped-or-done (ran its check and stood down) | gone
  jobs | O="$other" python3 -c "
import json,os,sys
js=[j for j in json.load(sys.stdin)['jobs'] if j['name']==os.environ['O']]
if not js: print('gone'); sys.exit()
j=js[0]
if j['status'] in ('queued','waiting','pending'): print('queued'); sys.exit()
st=[s for s in j.get('steps') or [] if s['name'].startswith('Get the iPhone Simulator ready')]
if st and st[0]['status'] in ('in_progress','completed') and st[0].get('conclusion')!='skipped': print('started')
elif j['status']=='completed': print('skipped-or-done')
else: print('checking')"
}
decide() { echo "run=$1" >> "$GITHUB_OUTPUT"; echo "$ME: $2"; echo "- $ME Mac: $2" >> "$GITHUB_STEP_SUMMARY"; exit 0; }
if [ "$ME" = arm ]; then
  [ "$(state)" = started ] && decide no "the Intel job already took over; standing down"
  decide yes "running the Simulator here"
fi
t0=$(date +%s)
while [ $(( $(date +%s) - t0 )) -lt "${ARM_GRACE:-240}" ]; do
  s=$(state)
  case "$s" in
    started|checking) decide no "an Apple-chip Mac picked up the arm job after $(( $(date +%s) - t0 ))s; standing down";;
    gone|skipped-or-done) break;;
  esac
  sleep 10
done
[ "$(state)" = started ] && decide no "the arm job started; standing down"
decide yes "no Apple-chip Mac within ${ARM_GRACE:-240}s: running the Simulator here (slower boot)"
