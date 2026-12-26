#!/bin/bash
# ボットを同時に6本回して集計（約80秒）。使い方: bots.sh 新しい出力先
EXE="${EXE:-/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe}"; OUT="${1:?出力先}"; mkdir -p "$OUT"; W=$(cygpath -m "$OUT"); i=0; pids=()
for c in "rand" "low" "center" "rand -hard" "low -hard" "center -hard"; do
  set -- $c; i=$((i+1)); "$EXE" -batchmode -nographics -autotest "$W" -runs 60 -pick $1 $2 -seed $i -logFile "$W/bot$i.log" >/dev/null 2>&1 & pids+=($!)
done
( sleep 70; for p in "${pids[@]}"; do kill $p 2>/dev/null; done ) >/dev/null 2>&1 & w=$!
wait "${pids[@]}" 2>/dev/null; kill $w 2>/dev/null
PYTHONIOENCODING=utf-8 python "$(dirname "$0")/sum.py" "$W"; grep -hE "Exception|Error" "$OUT"/bot?.log | sort | uniq -c | head
