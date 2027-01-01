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

## 5. テストの結果（2026-12-27、最終版）
- お店・コイン・課金・記録の質問・くずれた後の高さ：38項目を日英で全部 OK（`_test/shop.sh`）。
- 対戦：同じ PC・本物の Relay とも、2人の画面の塔の差は最大11cm（ほとんどは 3cm 以内。番を渡す時に同じ形へそろう）。途中で切れた時・まちがった合言葉の案内も OK。
- push：2026-12-26 に公開リポジトリへ（`9801f4a`）。最後の直し（`5b5307b`）も 2026-12-27 に push ずみ。
- AdMob の欧州向け同意メッセージ：`Tofu Stack GDPR` を 2026-12-26 に公開（全部の国で「同意しない」あり、ポリシーは日本語ページ）。
- 配信する国：2026-12-26 に中国本土だけ外した（174か国）。
- 総レビュー（2026-12-27）：全コードを読み直した。「つづきから」の直後に、くずれ残りが遅れて落ちて終わる不具合を直した。自作ファイルの `.meta` を追加。直した版で全テストと iOS の書き出し（261226.1504）が合格。
- App Store の 1.1：下書きを作り、文（日英）・画像28枚・年齢の答え・審査メモ・連絡先を入れて、読み戻して手元と一致。残りはビルドだけ。
- 有料アプリの契約・銀行口座：有効（2026-12-27 に画面で確認）。
- アイコン：1.0 の絵に寄せた「ふたつ積む」（`store/icon/icon2.png`）でユーザーが確定（2026-12-26）。
- 積みにくさ：2026-12-26 にユーザーが確定：1.0 より少しだけ崩れにくく（`GameConfig.Steady` 0.15。0＝1.0、0.4＝中間、1＝前の版）。くずれて塔が低くなったら豆腐と画面も下げる（ユーザー決定）。
- 画面：日英×iPhone・iPad を見た。直した物＝英語の「Starter Pack」の重なり、「Summer Festival」の折れ。

## 6. ビルドの前に残っている物（コードの直しは無い）
| 物 | だれが |
|---|---|
| ビルドは GitHub Actions に変更（2027-01-01 ユーザーの指示。今の Codemagic には未登録）。`.github/workflows/ios.yml`・`ci/ios.sh` の push、配布用プロファイル作り（`new_app.py`） | 許可 → Claude |
| 値8個を GitHub の Secrets へ（`game/3/set_secrets.ps1`） | ユーザー |

## 7. 2027年1月の手順
1. GitHub の Actions「iOS build」を main で1回だけ動かす。番号は 101 から。動いている間はコードを変えない。
2. `python tools/asc_version.py build 番号`（App Store Connect の処理が終わって VALID になってから）。
3. TestFlight で実機の確認（下の表）。
4. App のプライバシー申告を公開：`tools/asc_privacy.js`（今は「データを収集しない」。このままだと出せない）。許可 → Claude。
5. `python tools/asc_version.py state` で空き・画像 COMPLETE を見る → `draft` → `tools/asc_submit.js`（課金5つ）→ 中身6件。
6. 許可をもらって `python tools/asc_version.py submit`。通ると自動で公開。
7. 公開後：AdMob とストアの紐づけ・app-ads.txt の確認。

期限：有料アプリ・無料アプリの契約は 2027-02-26、署名のプロファイルと証明書は 2027-03-09 まで。

| 実機で見る物（ユーザー） |
|---|
| 1.0 の上に入れて、ベストとまめが残る |
| トラッキングの確認が出る、テスト広告が出る、広告のあと音が戻る |
| 課金5つを買える、「復元」ができる |
| 「友達に送る」が開く。送ったあと戻って、別回線の相手と対戦できる（長く別のアプリにいると部屋が切れる） |
| 積みにくさ・振動・音、iPad の画面 |
