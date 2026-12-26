#!/bin/bash
# 3_build27 へ写して Windows 版を作る
S=/c/Users/haryp/game/3/TofuGame; B=/c/Users/haryp/game/3_build27
rm -rf "$B/Assets/Scripts" "$B/Assets/Editor" "$B/Assets/Resources"
mkdir -p "$B/Packages" "$B/Assets"; cp -ru "$S/Assets" "$B/"; cp "$S/Packages/manifest.json" "$B/Packages/"; cp -r "$S/ProjectSettings" "$B/"
rm -f "$B/build.log" "$B/Builds/Win/Tofu.exe"
"/c/Program Files/Unity/Hub/Editor/6000.3.27f2/Editor/Editor/Unity.exe" -batchmode -quit -nographics -projectPath "C:/Users/haryp/game/3_build27" -buildTarget Win64 -executeMethod BuildScript.BuildWindows -logFile "C:/Users/haryp/game/3_build27/build.log"
echo "exit $?"; grep -E "error CS|Build failed|Shader error|An error occurred while resolving" -A2 "$B/build.log" | sort -u | head -30; ls -la "$B/Builds/Win/Tofu.exe"
