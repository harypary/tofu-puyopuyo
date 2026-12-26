"""公開ページ（日英）を docs/ に作る。直したら docs だけを commit・push（公開はユーザーの許可を取ってから）。書いている事実の控えは store/data.md"""
import os
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'docs')
APP = 'https://apps.apple.com/app/id6760341433'; ISSUES = 'https://github.com/harypary/tofu-puyopuyo/issues'
CSS = '''
:root{--ink:#4a261a;--cream:#fff6dc;--orange:#ff9130;--red:#e8424f;--sky:#8fdcff;--leaf:#35c46a}
*{box-sizing:border-box}body{margin:0;color:var(--ink);background:linear-gradient(#3fa9f5,#bdebff 460px,#dff6d0 900px) no-repeat #dff6d0;font:17px/1.9 "Hiragino Maru Gothic ProN","Yu Gothic UI",Meiryo,system-ui,sans-serif}
.lang{position:absolute;top:14px;right:14px;background:var(--cream);border:3px solid var(--ink);border-radius:99px;padding:3px 16px;font-weight:700;text-decoration:none;color:var(--ink)}
main{max-width:720px;margin:0 auto;padding:64px 16px 40px}.top{text-align:center;color:#fff}.top img{width:128px;border-radius:29px;border:4px solid var(--ink);box-shadow:0 8px 0 var(--ink)}
h1{font-size:34px;line-height:1.3;margin:22px 0 4px;text-shadow:0 3px 0 var(--ink),2px 0 0 var(--ink),-2px 0 0 var(--ink),0 -2px 0 var(--ink)}.top p{color:var(--ink);font-weight:700;margin:6px 0 16px}
.get{display:inline-block;background:var(--orange);color:#fff;font-weight:800;text-decoration:none;border:4px solid var(--ink);border-radius:18px;padding:8px 30px;box-shadow:0 5px 0 var(--ink)}
.tofu{background:var(--cream);border:4px solid var(--ink);border-radius:20px;margin:26px 0;padding:14px 24px 20px;box-shadow:0 7px 0 var(--ink)}
h2{font-size:23px;color:var(--red);margin:.3em 0}h3{font-size:18px;margin:1.3em 0 .1em;border-left:7px solid var(--leaf);padding-left:10px}p{margin:.4em 0}ul{margin:.3em 0;padding-left:1.3em}a{color:#1769d6}small{display:block;text-align:center}
'''
def page(name, lang, other, other_name, title, lead, get, body):
    jump = '<script>if(!/^ja/i.test(navigator.language||"ja")&&document.referrer.indexOf(location.origin)!==0&&location.search!=="?ja")location.replace("en.html"+location.hash)</script>' if lang == 'ja' else ''
    open(os.path.join(D, name), 'w', encoding='utf-8', newline='\n').write(f'''<!doctype html><html lang="{lang}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{title}</title>{jump}
<meta name="description" content="{lead}"><link rel="icon" href="icon.png"><style>{CSS}</style></head><body><a class="lang" href="{other}">{other_name}</a>
<main><div class="top"><img src="icon.png" alt=""><h1>{title}</h1><p>{lead}</p><a class="get" href="{APP}">{get}</a></div>{body}<small>&copy; 2026 harypary</small></main></body></html>''')

JA = f'''
<div class="tofu" id="support"><h2>遊び方とサポート</h2><ul>
<li>ふわふわ動く豆腐を、画面をタップして落とします。影の場所に落ちます。</li><li>1つでも台から落ちたら終わりです。ハードは豆腐が回りながら落ちます。</li>
<li>「友達と対戦」は、合言葉を送って1つの塔に交互に置きます。落とした方が負けです。</li><li>コインは積んだ数だけもらえて、背景と交換できます。</li></ul>
<h3>よくある質問</h3><p><b>買った物が消えた：</b>「おみせ」の「復元」を押してください。「スタートパック」の背景と「広告を消す」が戻ります。コインは戻りません。</p>
<p><b>対戦がつながらない：</b>2人ともアプリを最新にして、部屋を作り直してください。合言葉を送る時は、長く別のアプリへ移らないでください。</p>
<p><b>返金：</b>Apple の <a href="https://reportaproblem.apple.com/">reportaproblem.apple.com</a> で手続きできます。</p>
<h3>お問い合わせ</h3><p><a href="{ISSUES}">お問い合わせページ</a>へお願いします。だれでも見られる場所なので、名前や連絡先は書かないでください。</p></div>
<div class="tofu" id="privacy"><h2>プライバシーポリシー</h2><p>最終更新：2026年12月26日</p>
<h3>端末の中に保存するもの</h3><p>記録、コイン、持っている背景、設定は、端末の中に保存します。会員登録はなく、名前・メールアドレス・電話番号は集めません。</p>
<h3>広告（Google AdMob）</h3><p>見るとごほうびがもらえる広告と、ときどき出る全画面の広告があります。広告の表示・効果の測定・不正の防止のために、Google が、デバイスの識別子（広告 ID など）、IP アドレスから分かるおおよその場所、広告の見られ方、アプリの操作や動作の情報を集めます。</p>
<ul><li>iPhone の「トラッキングの許可」で許可しなかった場合、広告 ID は使われません。遊べる内容は変わりません。</li><li>ヨーロッパなどでは、最初に同意の画面が出ます。「おみせ」→「プライバシー」でいつでも変えられます。</li><li>「広告を消す」を買うと広告は出ません。広告の部品はアプリの中に残ります。</li></ul><p><a href="https://policies.google.com/technologies/partner-sites?hl=ja">Google による情報の使い方</a></p>
<h3>遊び方の記録（Unity Analytics）</h3><p>ゲームの中の質問で「送る」と答えた人だけ、積んだ数、遊んだ時間、豆腐を落とした間合い、使った背景、広告やお店の利用、アプリが作る番号と端末を見分ける番号（IDFV）、端末の種類、おおよその場所を Unity へ送り、ゲームを良くするために使います。「おみせ」→「プライバシー」でやめると、これまでの分も消すよう Unity に頼みます。</p>
<h3>アプリ内課金（Apple・Unity IAP）</h3><p>支払いは Apple が行い、カードの情報がこのアプリに届くことはありません。課金の部品（Unity IAP）は、買おうとした時に、取引の番号・レシート・商品・値段・結果と、端末を見分ける番号（IDFV）や種類を Unity へ送ります。これは上の「送る／送らない」とは別に送られます。</p>
<h3>友達との対戦（Unity Relay・Authentication）</h3><p>「友達と対戦」で部屋を作るか入った時だけ、Unity のサーバーに匿名でログインします。そのために作られる番号と IP アドレスが Unity に届きます。相手の端末には、豆腐の位置と試合の進み具合だけが届きます。名前や文章を送る機能はありません。</p>
<h3>ゲームの土台（Unity）</h3><p>起動した時に、端末の種類や OS の版などの情報が Unity へ送られることがあります。</p>
<p><a href="https://unity.com/legal/game-player-and-app-user-privacy-policy">Unity のプライバシーポリシー</a></p>
<h3>子どもの利用</h3><p>このアプリは13歳未満の子どもに向けたものではありません。</p>
<h3>消したい時・問い合わせ</h3><p>端末の中の記録は、アプリを消すと消えます。それ以外は、上の<a href="#support">お問い合わせ</a>へご連絡ください。内容が変わる時は、このページでお知らせします。</p></div>'''
EN = f'''
<div class="tofu" id="support"><h2>How to play and support</h2><ul>
<li>A block of tofu floats above the tower. Tap to drop it. It lands on its shadow.</li><li>If even one block falls off the board, the game ends. In Hard mode the tofu spins as it falls.</li>
<li>In VS Friend, send a room code and take turns on one tower. Whoever makes it fall loses.</li><li>You earn one coin per block and can trade coins for new scenes.</li></ul>
<h3>Common questions</h3><p><b>My purchase is gone:</b> Tap "Restore" in the Store. The Starter Pack scene and Remove Ads come back. Coins do not.</p>
<p><b>I can't connect to my friend:</b> Update the app on both devices and create a new room. While sending the code, don't stay in another app for long.</p>
<p><b>Refunds:</b> Please use Apple's <a href="https://reportaproblem.apple.com/">reportaproblem.apple.com</a>.</p>
<h3>Contact</h3><p>Please write on our <a href="{ISSUES}">contact page</a>. Anyone can read it, so don't include your name or contact details.</p></div>
<div class="tofu" id="privacy"><h2>Privacy policy</h2><p>Last updated: December 26, 2026</p>
<h3>Stored on your device</h3><p>Your records, coins, scenes and settings are stored on your device. There is no sign-up, and we do not collect your name, email address or phone number.</p>
<h3>Ads (Google AdMob)</h3><p>The app has ads you can choose to watch for a reward, and occasional full-screen ads. To show ads, measure them and prevent fraud, Google collects device identifiers (such as the advertising ID), approximate location from your IP address, how ads are viewed, and how the app is used and performs.</p>
<ul><li>If you do not allow tracking when iOS asks, the advertising ID is not used. The game plays the same.</li><li>In Europe and some other regions a consent form appears first. You can change your choice anytime in Store &gt; Privacy.</li><li>After you buy Remove Ads, no ads are shown. The ad software stays inside the app.</li></ul><p><a href="https://policies.google.com/technologies/partner-sites?hl=en">How Google uses information</a></p>
<h3>Play data (Unity Analytics)</h3><p>Only if you answer "Share" in the game, the app sends your scores, play time, drop timing, scenes used, ad and store activity, a number created by the app, a device identifier (IDFV), device type and approximate location to Unity. We use it to improve the game. If you turn it off in Store &gt; Privacy, we also ask Unity to delete the past data.</p>
<h3>In-app purchases (Apple and Unity IAP)</h3><p>Apple handles payments. Your card details never reach this app. When you try to buy something, the purchase software (Unity IAP) sends the transaction number, receipt, product, price, result, device identifier (IDFV) and device type to Unity. This happens separately from the "Share" choice above.</p>
<h3>Friend matches (Unity Relay and Authentication)</h3><p>Only when you create or join a room in VS Friend, the app signs in to Unity's servers anonymously. Unity receives a number created for this and your IP address. Your friend's device receives only the tofu positions and match progress. There is no way to send names or messages.</p>
<h3>Game engine (Unity)</h3><p>When the app starts, information such as device type and OS version may be sent to Unity.</p>
<p><a href="https://unity.com/legal/game-player-and-app-user-privacy-policy">Unity's privacy policy</a></p>
<h3>Children</h3><p>This app is not directed to children under 13.</p>
<h3>Deletion and contact</h3><p>Data on your device is removed when you delete the app. For anything else, please use the <a href="#support">contact</a> above. We will post any changes on this page.</p></div>'''
page('index.html', 'ja', 'en.html', 'English', 'おとうふつみつみ', '白くてぷるぷるの豆腐を、どこまで積める？', 'App Store で見る', JA)
page('en.html', 'en', 'index.html?ja', '日本語', 'Tofu Stack', 'How high can you stack wobbly white tofu?', 'View on the App Store', EN)
