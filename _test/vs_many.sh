#!/bin/bash
# 交互対戦を4組同時に何試合も（約80秒）。 vs_many.sh 新しい出力先
EXE="/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe"; OUT="${1:?出力先}"; pids=(); i=0
for k in "center center" "low low" "center rand" "center low"; do set -- $k; i=$((i+1)); d="$OUT/$i"; mkdir -p "$d"; m=$(cygpath -m "$d")
 "$EXE" -batchmode -nographics -autotest "$m" -vs host -port $((47820+i)) -games 30 -pick $1 -seed $((i*2+1)) -logFile "$m/host.log" >/dev/null 2>&1 & pids+=($!)
 "$EXE" -batchmode -nographics -autotest "$m" -vs guest -port $((47820+i)) -games 30 -pick $2 -seed $((i*2+2)) -logFile "$m/guest.log" >/dev/null 2>&1 & pids+=($!)
done
sleep 80; for p in "${pids[@]}"; do kill $p 2>/dev/null; done; wait 2>/dev/null
grep -h "^game" "$OUT"/*/vs_host.txt | sed -E 's/seed [0-9]+ //; s/err None//'; grep -hE "Exception|\[Net\]" "$OUT"/*/*.log | sort | uniq -c | head
