#!/bin/bash
# 積みやすさを変えて比べる（約1分半）。 steady.sh 新しい出力先 "0 0.5 1" [ボット名 low|center|rand]
EXE="/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe"; OUT="${1:?出力先}"; pids=()
for s in $2; do for p in ${3:-center low}; do d="$OUT/s$s"; mkdir -p "$d"; m=$(cygpath -m "$d"); "$EXE" -batchmode -nographics -autotest "$m" -runs 80 -pick $p -seed ${SEED:-5} -steady $s -logFile "$m/$p.log" >/dev/null 2>&1 & pids+=($!); done; done
sleep ${SEC:-85}; for p in "${pids[@]}"; do kill $p 2>/dev/null; done; wait 2>/dev/null
for s in $2; do echo "== $s"; PYTHONIOENCODING=utf-8 python "$(dirname "$0")/sum.py" "$(cygpath -m "$OUT/s$s")"; done
