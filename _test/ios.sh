#!/bin/bash
# 3_ios27 へ写して、手元で Xcode プロジェクトを書き出す（ビルド前の点検用。署名と ipa は Codemagic）
S=/c/Users/haryp/game/3/TofuGame; B=/c/Users/haryp/game/3_ios27
rm -rf "$B/Assets/Scripts" "$B/Assets/Editor" "$B/Assets/Resources" "$B/Builds/iOS"
mkdir -p "$B/Packages" "$B/Assets"; cp -ru "$S/Assets" "$B/"; cp "$S/Packages/manifest.json" "$B/Packages/"; cp -r "$S/ProjectSettings" "$B/"; rm -f "$B/ios.log"
"/c/Program Files/Unity/Hub/Editor/6000.3.27f2/Editor/Editor/Unity.exe" -batchmode -quit -nographics -projectPath "C:/Users/haryp/game/3_ios27" -buildTarget iOS -executeMethod BuildScript.BuildIOS -logFile "C:/Users/haryp/game/3_ios27/ios.log"
echo "exit $?"; grep -E "error CS|TOFU_|Build failed|Shader error|Exception:|An error occurred while resolving" -A2 "$B/ios.log" | sort -u | head -30
I="$B/Builds/iOS"; for k in GADApplicationIdentifier NSUserTrackingUsageDescription ITSAppUsesNonExemptEncryption SKAdNetworkIdentifier CFBundleLocalizations; do echo "$k $(grep -c "$k" "$I/Info.plist")"; done
for k in unity-plugin-library AppTrackingTransparency TofuPhone.mm PrivacyInfo.xcprivacy InfoPlist ja.lproj; do echo "$k $(grep -c "$k" "$I/Unity-iPhone.xcodeproj/project.pbxproj")"; done
cat "$I/Podfile"; grep -E "TARGETED_DEVICE_FAMILY|IPHONEOS_DEPLOYMENT_TARGET" "$I/Unity-iPhone.xcodeproj/project.pbxproj" | sort | uniq -c
M=$(find "$I" -name global-metadata.dat | head -1); for w in "ためし版" "autotest" "TEST12"; do echo "公開版に残っていないか $w: $(grep -c "$w" "$M")"; done
