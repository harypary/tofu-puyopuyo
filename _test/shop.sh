#!/bin/bash
# お店とコインの確かめ＋全背景の撮影（iPhone日本語・iPad英語）。 shop.sh 新しい出力先
EXE="/c/Users/haryp/game/3_build27/Builds/Win/Tofu.exe"; OUT="${1:?出力先}"; mkdir -p "$OUT/ja" "$OUT/en"; M=$(cygpath -m "$OUT")
"$EXE" -screen-fullscreen 0 -screen-width 430 -screen-height 932 -autotest "$M/ja" -shots -shop -seed 21 -lang ja -logFile "$M/ja.log" >/dev/null 2>&1 & a=$!
"$EXE" -screen-fullscreen 0 -screen-width 720 -screen-height 960 -autotest "$M/en" -shots -shop -seed 22 -lang en -logFile "$M/en.log" >/dev/null 2>&1 & b=$!
( sleep 130; kill $a $b 2>/dev/null ) & w=$!; wait $a $b 2>/dev/null; kill $w 2>/dev/null
ls "$OUT/ja" "$OUT/en" | tr '\n' ' '; grep -hE "CHECK|Exception|Error" "$OUT"/*.log | sort | uniq -c
