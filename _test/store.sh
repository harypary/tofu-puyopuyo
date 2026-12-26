#!/bin/bash
# 紹介画像のもとを撮る（iPhone 1290x2796・iPad 2064x2752、日英）＋課金の審査用。 store.sh 新しい出力先 [store|vs]
EXE="/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe"; OUT="${1:?出力先}"; M=$(cygpath -m "$OUT"); mkdir -p "$OUT"; pids=()
go() { "$EXE" -screen-fullscreen 0 "$@" >/dev/null 2>&1 & pids+=($!); }
P="-screen-width 430 -screen-height 932 -hires 3"; D="-screen-width 516 -screen-height 688 -hires 4"; n=0
if [ "$2" != vs ]; then for l in ja en; do for k in phone pad; do n=$((n+1)); [ $k = phone ] && s=$P || s=$D; mkdir -p "$OUT/${k}_$l"; go $s -autotest "$M/${k}_$l" -store -seed 3$n -lang $l -logFile "$M/${k}_$l.log"; done; done
  mkdir -p "$OUT/iap"; go $P -autotest "$M/iap" -store -seed 39 -lang en -land USA -logFile "$M/iap.log"; fi
if [ "$2" != store ]; then for l in ja en; do for k in phone pad; do n=$((n+1)); [ $k = phone ] && s=$P || s=$D; d="$M/vs_${k}_$l"; mkdir -p "$d"
  go $s -autotest "$d" -vs host -games 1 -shots -vsat 8 -port $((47850+n)) -pick center -seed 4$n -lang $l -logFile "$d/host.log"; "$EXE" -batchmode -nographics -autotest "$d" -vs guest -games 1 -port $((47850+n)) -pick center -seed 5$n -logFile "$d/guest.log" >/dev/null 2>&1 & pids+=($!); done; done; fi
( sleep 110; for p in "${pids[@]}"; do kill $p 2>/dev/null; done ) >/dev/null 2>&1 & w=$!
wait "${pids[@]}" 2>/dev/null; kill $w 2>/dev/null; ls "$OUT"/*/ ; grep -hE "Exception|Error" "$OUT"/*.log "$OUT"/*/*.log 2>/dev/null | sort | uniq -c | head
