#!/bin/bash
# 対戦テストを同時に回す（約1分）: ふつう2試合・途中で切断・部屋なし。relay を付けると本物の Relay も通す
# 使い方: vs.sh 新しい出力先 [relay]
EXE="/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe"; OUT="${1:?出力先}"
[ -e "$OUT" ] && { echo "出力先は新しいフォルダにする: $OUT"; exit 1; }
mkdir -p "$OUT"; pids=()
W="-screen-fullscreen 0 -screen-width 360 -screen-height 780"
run() { local d="$OUT/$1"; mkdir -p "$d"; local m=$(cygpath -m "$d") role=$2; shift 2; "$EXE" $W -autotest "$m" -vs $role "$@" -logFile "$m/$role.log" >/dev/null 2>&1 & pids+=($!); }
run normal host -port 47811 -shots -pick center -seed 1; run normal guest -port 47811 -shots -pick low -seed 2
run quit host -port 47812 -games 1 -shots -pick center -seed 3; run quit guest -port 47812 -games 1 -quitmid -seed 4
run nohost guest -port 47813 -seed 5
if [ "$2" = relay ]; then run relay host -relay -games 2 -shots -pick center -seed 6; run relay guest -relay -games 2 -pick center -seed 7; fi
( sleep 110; for p in "${pids[@]}"; do kill $p 2>/dev/null; done ) & w=$!
wait "${pids[@]}" 2>/dev/null; kill $w 2>/dev/null
for f in "$OUT"/*/vs_*.txt; do echo "--- ${f#$OUT/}"; cat "$f"; done
grep -hE "Exception|\[Net\]" "$OUT"/*/*.log | sort | uniq -c | head -20
