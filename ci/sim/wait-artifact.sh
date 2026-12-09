#!/bin/bash
# fast-sim.yml: wait until an artifact of THIS run has been uploaded (by a job running alongside), up to N minutes.
# Usage: ci/sim/wait-artifact.sh <artifact name> <minutes>
set -u
NAME="$1"; MIN="${2:-60}"; t0=$(date +%s)
while [ $(( $(date +%s) - t0 )) -lt $(( MIN * 60 )) ]; do
  n=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$GITHUB_RUN_ID/artifacts?name=$NAME" -q '.total_count' 2>/dev/null || echo 0)
  if [ "${n:-0}" -gt 0 ]; then echo "artifact $NAME ready after $(( ($(date +%s) - t0) / 60 )) min"; exit 0; fi
  # stop early if every other job has finished (the builder failed or was skipped): nothing will come
  left=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$GITHUB_RUN_ID/jobs?per_page=100" \
    -q "[.jobs[]|select(.status!=\"completed\" and .runner_name!=\"$RUNNER_NAME\" and (.name|test(\"(arm|intel)$\")|not))]|length" 2>/dev/null || echo 1)
  if [ "${left:-1}" = 0 ]; then
    sleep 20; n=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$GITHUB_RUN_ID/artifacts?name=$NAME" -q '.total_count' 2>/dev/null || echo 0)
    [ "${n:-0}" -gt 0 ] && exit 0
    echo "::error::$NAME was never uploaded (the job that builds it finished without it)"; exit 1
  fi
  sleep 30
done
echo "::error::$NAME not uploaded within $MIN minutes"; exit 1
