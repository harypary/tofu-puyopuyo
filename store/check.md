# ビルド前の総点検（1.1、2026-12-26）
「残り」に物がある間は、ビルドの許可を頼まない（スキル4章）。iPhone でしか試せない物は、最後の表に分けた。

## 1. 部品の決まり
| 部品 | 決まり | 満たしている所 |
|---|---|---|
| Google Mobile Ads 11.6＋UMP | 起動ごとに同意を更新、要る地域だけ画面、`CanRequestAds` の後に広告、やり直しボタン | `AdManager.cs`、`UIPrivacy.cs` |
| Unity IAP 5.4.3 | 保存してから確定、保留、復元、同じ取引は1回、取り直し、値段は App Store から | `Store.cs`、`_test/shop.sh` |
| Authentication 3.8 | お知らせの表示（ログインを断られた時も） | `NetLine.cs` の Notices |
| Relay（Multiplayer 2.4） | 合言葉・切断の案内 | `_test/vs.sh 出力先 relay`（本物の回線） |
| Analytics 6.3 | 同意した人だけ、やめたら削除を頼む | `Stat.cs`、`store/data.md` |
| 書体 Mochiy Pop One | OFL の文を同梱 | `Assets/ThirdParty/Licenses` |

## 2. iPhone 用の書き出し（`_test/ios.sh`）
AdMob のアプリ ID・ATT の文（日英）・暗号なし・SKAdNetwork 50・`PrivacyInfo.xcprivacy`・`unity-plugin-library`・iPhone と iPad・iOS 15 以上。試作用の文字が残っていないことも見る。

## 3. つないだ物
| 物 | 状態 |
|---|---|
| AdMob の4ユニット | コードと一致。TestFlight・開発版は Google のテスト広告 |
| 課金5つ | 値段・名前がゲームと一致、審査用画像つき、READY_TO_SUBMIT |
| Unity の記録7イベント・12項目 | 有効（2026-12-26 に一覧で確認） |
| 署名 | プロファイルと証明書は 2027-03-09 まで |

## 4. 混ぜない4件
`Tofu.prefab`・`TofuMat.mat`・`DefaultVolumeProfile.asset`・`_Recovery/0 (2).unity`：いまのゲームは使っていない（絵は全部コードで作る）。入れなくても本番に影響しない。

## 5. テストの結果（2026-12-26、最終版）
- お店・コイン・課金・記録の質問・くずれた後の高さ：37項目を日英で全部 OK（`_test/shop.sh`）。
- 対戦：同じ PC・本物の Relay とも、2人の画面の塔の差は 2cm 以内。途中で切れた時・まちがった合言葉の案内も OK。
- アイコン：1.0 の絵に寄せた「ふたつ積む」（`store/icon/icon2.png`）でユーザーが確定（2026-12-26）。
- 積みにくさ：2026-12-26 にユーザーが確定：1.0 より少しだけ崩れにくく（`GameConfig.Steady` 0.15。0＝1.0、0.4＝中間、1＝前の版）。くずれて塔が低くなったら豆腐と画面も下げる（ユーザー決定）。
- 画面：日英×iPhone・iPad を見た。直した物＝英語の「Starter Pack」の重なり、「Summer Festival」の折れ。

## 6. 残り（全部終わるまで本番ビルドを始めない）
| 物 | だれが |
|---|---|
| 公開リポジトリへの push（コミットは済み。サイト・ポリシーもこれで公開される） | 許可 → Claude |
| AdMob の「欧州の規制」のメッセージに、このアプリが無い。無いままだと広告が出ないおそれ → 作って公開 | 許可 → Claude |
| 配信する国から中国本土を外す（今は175か国全部。課金つきのゲームは中国の許可番号が要る） | 許可 → Claude |
| Codemagic の値（証明書・プロファイル・Unity・App Store Connect）が残っているか | ユーザーが画面で確認 |
| 有料アプリの契約・税・口座が有効か | ユーザーが画面で確認 |

## 7. ビルド中・ビルド後
| 物 | だれが |
|---|---|
| 1.1 の下書き（文・画像28枚・年齢の質問・審査メモ）を登録：`tools/asc_version.py texts`・`shots`・`build N` | 許可 → Claude |
| App のプライバシー申告（表は `store/data.md`、`tools/asc_privacy.js`） | App Store Connect にログイン（ユーザー）→ 許可 → Claude |
| TestFlight：トラッキングの確認が出る、テスト広告、課金、「友達に送る」、別回線どうしの対戦、上書き更新で記録が残る、Unity に記録が届く | ユーザーが実機で |
| 課金5つを 1.1 と一緒に審査へ提出 | 許可 → Claude |
| 公開後：AdMob とストアの紐づけ・app-ads.txt の確認 | Claude（ログインはユーザー） |
