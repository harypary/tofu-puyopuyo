#!/bin/bash
# GitHub Actions の Mac で動かす各段階（.github/workflows/ios.yml から呼ぶ）。秘密の値は画面に出さない
set -euo pipefail
[ "${GITHUB_ACTIONS:-}" = true ] && [ "$(uname)" = Darwin ] || { echo "GitHub Actions の Mac でだけ動かす"; exit 1; }
T="${RUNNER_TEMP:?}"; PROJ="${GITHUB_WORKSPACE:?}"; IOS="$PROJ/Builds/iOS"; PBX="$IOS/Unity-iPhone.xcodeproj/project.pbxproj"
KC="$T/build.keychain-db"; PROFILE="$T/profile.mobileprovision"
die() { echo "::error::$1"; exit 1; }
unity_bin() { find /Applications/Unity -path '*Unity.app/Contents/MacOS/Unity' -type f 2>/dev/null | head -1 || true; }
license_bin() { find /Applications/Unity -name Unity.Licensing.Client -type f 2>/dev/null | head -1 || true; }
field() { security cms -D -i "$PROFILE" 2>/dev/null | plutil -extract "$1" raw -; }

signing() {
  echo "$CM_CERTIFICATE" | base64 -d > "$T/cert.p12"; echo "$CM_PROVISIONING_PROFILE" | base64 -d > "$PROFILE"
  local pw; pw=$(uuidgen)
  security create-keychain -p "$pw" "$KC"; security set-keychain-settings -lut 21600 "$KC"; security unlock-keychain -p "$pw" "$KC"
  security import "$T/cert.p12" -k "$KC" -P "$CM_CERTIFICATE_PASSWORD" -T /usr/bin/codesign -T /usr/bin/security
  security set-key-partition-list -S apple-tool:,apple:,codesign: -s -k "$pw" "$KC" > /dev/null
  security list-keychains -d user -s "$KC" $(security list-keychains -d user | tr -d '"')
  security find-identity -v -p codesigning "$KC" | grep "Apple Distribution\|iPhone Distribution" > /dev/null || die "配布用の証明書が使えません"
  [ "$(field Entitlements.application-identifier)" = "$TEAM_ID.$BUNDLE_ID" ] || die "プロファイルが別のアプリのものです"
  local id; id=$(field UUID); echo "$id" > "$T/uuid"
  for d in "$HOME/Library/MobileDevice/Provisioning Profiles" "$HOME/Library/Developer/Xcode/UserData/Provisioning Profiles"; do mkdir -p "$d"; cp "$PROFILE" "$d/$id.mobileprovision"; done
  echo "署名の用意 OK：期限 $(field ExpirationDate)"
}

key() {
  mkdir -p "$HOME/.appstoreconnect/private_keys"
  (umask 077; printf '%s\n' "$ASC_KEY" > "$HOME/.appstoreconnect/private_keys/AuthKey_$ASC_KEY_ID.p8")
  local ok=1
  xcrun altool --list-apps --filter-bundle-id "$BUNDLE_ID" --apiKey "$ASC_KEY_ID" --apiIssuer "$ASC_ISSUER" > "$T/key.log" 2>&1 || ok=0
  if grep -qiE "401|NOT_AUTHORIZED|Unable to authenticate|credentials" "$T/key.log"; then grep -iE "error|401" "$T/key.log" | head -5; die "App Store Connect の3つの値のどれかが違います"; fi
  if [ $ok = 0 ] || ! grep -q "$BUNDLE_ID" "$T/key.log"; then tail -5 "$T/key.log"; echo "::warning::鍵を確かめきれませんでした（続けます）"; return 0; fi
  echo "鍵 OK"
}

unity() {
  df -h / | tail -1
  local u="https://download.unity3d.com/download_unity/$UNITY_CHANGESET" o=(-L --fail --silent --show-error --retry 5 --retry-all-errors --connect-timeout 30 --speed-limit 500000 --speed-time 60)
  curl "${o[@]}" "$u/MacEditorInstallerArm64/Unity.pkg" -o "$T/Unity.pkg" & local a=$!
  curl "${o[@]}" "$u/MacEditorTargetInstaller/UnitySetup-iOS-Support-for-Editor-$UNITY_VERSION.pkg" -o "$T/ios.pkg" & local b=$!
  wait $a || die "Unity をダウンロードできません"; wait $b || die "iOS の部品をダウンロードできません"
  for p in Unity ios; do
    pkgutil --check-signature "$T/$p.pkg" > "$T/sig.txt" || true
    grep "Unity Technologies" "$T/sig.txt" > /dev/null || die "$p.pkg の署名が Unity のものではありません"
    sudo installer -package "$T/$p.pkg" -target /
    : > "$T/$p.pkg"   # 入れ終わった物は中身を空にして場所を空ける
  done
  [ -n "$(unity_bin)" ] || die "Unity が入っていません"; [ -n "$(license_bin)" ] || die "ライセンスの部品がありません"
  df -h / | tail -1
}

license() {
  local ok=1
  "$(license_bin)" --activate-ulf --username "$UNITY_USERNAME" --password "$UNITY_PASSWORD" > "$T/ulf.log" 2>&1 || ok=0
  if [ $ok = 0 ] || grep -qiE "error occur|Invalid Credential|Unauthorized" "$T/ulf.log"; then
    grep -iE "error|invalid|unauth" "$T/ulf.log" | head -5 || true; die "Unity のライセンス認証に失敗しました（メールとパスワードを確認）"
  fi
  echo "ライセンス OK"
}

export_ios() {
  local ok=1
  "$(unity_bin)" -batchmode -quit -nographics -logFile "$T/unity_build.log" -projectPath "$PROJ" -buildTarget iOS -executeMethod BuildScript.BuildIOS || ok=0
  if grep -q "TOFU_LACK" "$T/unity_build.log"; then grep "TOFU_LACK" "$T/unity_build.log" | sort -u; die "ビルド前チェックで止まりました（AdMob / Analytics の ID など）"; fi
  if [ $ok = 0 ] || ! grep -q "TOFU_IOS_OK" "$T/unity_build.log"; then
    grep -E "error CS|Exception|No valid Unity Editor license" "$T/unity_build.log" | head -20 || true; tail -40 "$T/unity_build.log"; die "Unity の書き出しに失敗しました"
  fi
  if grep "Shader error" "$T/unity_build.log"; then die "iPhone 用のシェーダーにエラーがあります"; fi
  test -f "$PBX" || die "xcodeproj がありません"
  for k in NSUserTrackingUsageDescription GADApplicationIdentifier; do grep -q "$k" "$IOS/Info.plist" || die "Info.plist に $k がありません"; done
  grep -q "unity-plugin-library" "$PBX" || die "広告の部品（unity-plugin-library）がありません"
  # App Store 用アイコン
  local set; set=$(find "$IOS" -name AppIcon.appiconset -type d | head -1); [ -n "$set" ] || die "AppIcon がありません"
  cp "$PROJ/Assets/AppIcon.png" "$set/Icon-1024.png"
  python3 - "$set/Contents.json" <<'P'
import json, sys
p = sys.argv[1]; d = json.load(open(p))
d['images'] = [i for i in d['images'] if i.get('idiom') != 'ios-marketing'] + [{'filename': 'Icon-1024.png', 'idiom': 'ios-marketing', 'scale': '1x', 'size': '1024x1024'}]
json.dump(d, open(p, 'w'), indent=2)
P
  # 署名は手動で。プロファイルは本体だけに付ける
  local id esc; id=$(cat "$T/uuid"); esc=${BUNDLE_ID//./\\.}
  perl -i -pe 's/"?CODE_SIGN_IDENTITY(\[.*?\])?"? = [^;]*;/CODE_SIGN_IDENTITY = "Apple Distribution";/g; s/CODE_SIGN_STYLE = "?Automatic"?;/CODE_SIGN_STYLE = Manual;/g' "$PBX"
  perl -i -pe "s/DEVELOPMENT_TEAM = [^;]*;/DEVELOPMENT_TEAM = $TEAM_ID;/g" "$PBX"
  perl -i -ne 'print unless /PROVISIONING_PROFILE_SPECIFIER/' "$PBX"
  perl -i -0pe "s/(PRODUCT_BUNDLE_IDENTIFIER = \"?$esc\"?;)/\$1\n\t\t\t\tPROVISIONING_PROFILE_SPECIFIER = \"$id\";/g" "$PBX"
  grep -q "PROVISIONING_PROFILE_SPECIFIER = \"$id\"" "$PBX" || die "プロファイルを設定できませんでした"
  plutil -lint "$PBX"; echo "書き出し OK"
}

pods() {
  cd "$IOS"; test -f Podfile || die "Podfile がありません"
  sed -i '' '/github.com\/CocoaPods\/Specs/d' Podfile
  grep -q "post_install" Podfile || printf '\npost_install do |i|\n  i.pods_project.targets.each { |t| t.build_configurations.each { |c| c.build_settings["CODE_SIGNING_ALLOWED"] = "NO" } }\nend\n' >> Podfile
  cat Podfile; pod install --repo-update
  sed -i '' -E 's/IPHONEOS_DEPLOYMENT_TARGET = ([0-9]|1[0-4])(\.[0-9]+)*;/IPHONEOS_DEPLOYMENT_TARGET = 15.0;/g' Pods/Pods.xcodeproj/project.pbxproj
  test -d Unity-iPhone.xcworkspace || die "xcworkspace がありません"
}

ipa() {
  xcodebuild -version
  xcodebuild -workspace "$IOS/Unity-iPhone.xcworkspace" -scheme Unity-iPhone -sdk iphoneos -destination "generic/platform=iOS" -configuration Release -archivePath "$T/app.xcarchive" archive \
    CODE_SIGN_STYLE=Manual CODE_SIGN_IDENTITY="Apple Distribution" DEVELOPMENT_TEAM="$TEAM_ID" OTHER_CODE_SIGN_FLAGS="--keychain $KC" > "$T/archive.log" 2>&1 \
    || { grep -E "error:|Undefined symbol|symbol\(s\) not found|does not support" "$T/archive.log" | sort -u | head -30 || true; tail -30 "$T/archive.log"; die "Xcode のビルドに失敗しました"; }
  cat > "$T/export.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>method</key><string>app-store-connect</string><key>teamID</key><string>$TEAM_ID</string>
<key>signingStyle</key><string>manual</string><key>signingCertificate</key><string>Apple Distribution</string>
<key>manageAppVersionAndBuildNumber</key><false/>
<key>provisioningProfiles</key><dict><key>$BUNDLE_ID</key><string>$(cat "$T/uuid")</string></dict>
</dict></plist>
P
  xcodebuild -exportArchive -archivePath "$T/app.xcarchive" -exportPath "$T/ipa" -exportOptionsPlist "$T/export.plist" > "$T/export.log" 2>&1 || { tail -40 "$T/export.log"; die "ipa を作れませんでした"; }
  ls -lh "$T/ipa"
}

upload() {
  local f; f=$(ls "$T"/ipa/*.ipa | head -1)
  xcrun altool --upload-app --type ios -f "$f" --apiKey "$ASC_KEY_ID" --apiIssuer "$ASC_ISSUER" > "$T/up.log" 2>&1 || { cat "$T/up.log"; die "送れませんでした"; }
  cat "$T/up.log"
  if grep -qE "UPLOAD FAILED|\*\*\* Error" "$T/up.log"; then die "送れませんでした"; fi
}

clean() {   # Mac は使い捨てなので、ライセンスを返して鍵束を閉じるだけ
  local l; l=$(license_bin); [ -z "$l" ] || "$l" --return-ulf > /dev/null 2>&1 || true
  security delete-keychain "$KC" 2>/dev/null || true
}

case "${1:-}" in export) export_ios;; signing|key|unity|license|pods|ipa|upload|clean) "$1";; *) die "知らない段階 ${1:-}";; esac
