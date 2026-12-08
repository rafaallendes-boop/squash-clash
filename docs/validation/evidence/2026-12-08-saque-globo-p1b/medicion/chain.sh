#!/usr/bin/env bash
H=/Users/rafaallendes/orca/workspaces/squash-clash/sc-saque-globo-p1b
B=/Users/rafaallendes/orca/workspaces/squash-clash/tmp-base-p1b
S=/private/tmp/claude-501/s/651475388024/scratchpad
for step in "$H after positions" "$B before positions" "$H after m1" "$B before m1" "$H after n2" "$B before n2"; do
  set -- $step
  echo "=== $(date +%T) $step"
  "$S/run_exp.sh" "$@" 2>&1 | tail -3
done
echo "=== chain done $(date +%T)"
