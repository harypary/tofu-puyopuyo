# 遊び方の記録（Unity Analytics）と申告の控え
コード：`Assets/Scripts/Stat.cs`。送るのは、3回遊んだあとの質問で「送る」と答えた人だけ。未回答・「送らない」・欧州などの同意で断った人は送らない。TestFlight・開発版は `tf=1`。**Event Manager に登録していないイベント・項目は捨てられる**。

## イベント（7つ）
| 名前 | いつ | 項目 |
|---|---|---|
| run_end | 1人用が終わった・やめた（つづきの後はもう一度。最後の行を使う） | mode, why, score_num, best_num, secs, conts, nth, coins, detail |
| ad_view | 広告を見た・閉じた・出せなかった | target, result |
| shop_step | 課金を押した・買えた・やめた・失敗・復元 | target, result |
| coin_buy | 背景をコインで買った | target, coins |
| vs_step | 対戦が終わった | target, result, score_num, secs |
| screen_view | お店・背景・対戦の画面を開いた | target |
| setting_change | 音・言語・難しさを変えた | target, result |

どのイベントにも `tf` を付ける。

## 項目
String：mode（normal/hard）, why（over/quit）, target, result, detail（JSON：bg=背景、wait=落とすまでの0.1秒、off=横のずれcm）
Integer：score_num, best_num, secs, conts（つづきの回数）, nth（送る人になってから何回目）, coins, tf

## App のプライバシーの下書き（公開の前にユーザーの許可）
| 種類 | 広告（AdMob・紐付かない） | 分析と課金の部品（Unity・紐付く） | 対戦（Unity・紐付く） | トラッキング |
|---|---|---|---|---|
| おおよその場所 | ○ | ○ | ○ | |
| デバイス ID | ○ | ○ | | ○ |
| ユーザー ID（Unity の番号） | | ○ | ○ | |
| 購入履歴 | | ○ | | ○（Unity の申告書に合わせる） |
| 製品の操作 | ○ | ○ | | |
| 広告データ | ○ | ○ | | ○ |
| クラッシュ | | ○（紐付かない） | | |
| パフォーマンス・その他の診断・その他のデータ | | ○ | | |
| ゲームの内容（豆腐の位置） | | | ○ | |
