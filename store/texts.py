"""App Store の文章（日英、1.1）と、紹介画像の見出し。数字はコードと照合ずみ：背景7（最初から1・コイン5・スタートパック1）。
使える文字数：名前30・サブタイトル30・宣伝文170・キーワード100・説明4000"""
SITE = 'https://harypary.github.io/tofu-puyopuyo/'
T = {
'ja': dict(name='おとうふつみつみゲーム', subtitle='ぷるぷる豆腐を どこまで積める？',
 promo='友達との対戦ができました！ 合言葉を送って、1つの塔に交互に豆腐を置こう。落とした方が負け。7つの背景も選べます。',
 keywords='豆腐,積み上げ,つみき,タワー,バランス,対戦,友達,2人,オンライン,通信,物理,ぷるぷる,暇つぶし,簡単,片手,かわいい,反射神経,スコア,ハマる,和風,崩れる,落とす,ミニゲーム',
 url=SITE + '?ja', support=SITE + '?ja#support', privacy=SITE + '?ja#privacy',
 news='''・友達との対戦を追加：合言葉を送って、1つの塔に交互に置こう。落とした方が負け！
・絵を全部描き直しました
・背景を7つに：海、もみじの寺、雪の里、夏祭り、竜宮城、お月見など。積むほど夕方、夜へと変わります
・積んだ数だけもらえるコインと、おみせを追加
・英語と iPad に対応
・自分で押した時だけ止まる「ひとやすみ」を追加''',
 description='''白くてぷるぷるの豆腐を、タップで落として積むだけ。
1つでも台から落ちたら、そこで終わり。どこまで高く積めるかな？

■ 操作はタップだけ
・ふわふわ動く豆腐を、ちょうどいい所で落とす
・影を見れば、落ちる場所がわかる
・ぶつかるたびに、塔ごとぷるんと揺れる

■ 友達と対戦
・合言葉を送れば、離れた友達と遊べる
・1つの塔に、2人で交互に置く
・落とした方が負け。グラグラの塔をどう渡すかが勝負

■ ノーマルとハード
・ハードは、豆腐がくるくる回りながら落ちる

■ 背景は7つ
・豆腐屋の庭、夏の海、もみじの寺、雪の里、夏祭り、竜宮城、お月見
・高く積むほど、昼から夕方、夜へ
・積んだ数だけコインがもらえて、背景と交換できる

■ お金について
無料で遊べます。広告と、アプリ内課金（コイン、スタートパック、広告を消す）があります。「お月見」の背景はスタートパックに入っています。1回あそぶと「まめ」を1つ使い、10分で1つ戻ります。

プライバシーポリシー：''' + SITE + '?ja#privacy'),
'en-US': dict(name='Tofu Stack: Wobbly Tower', subtitle='How high can you stack tofu?',
 promo='Now play with a friend! Send a room code and take turns placing tofu on one tower. Whoever makes it fall loses. Seven scenes to choose from.',
 keywords='balance,block,stacking,physics,friends,multiplayer,online,2 player,casual,one tap,jelly,cute,food',
 url=SITE + 'en.html', support=SITE + 'en.html#support', privacy=SITE + 'en.html#privacy',
 news='''- NEW: play with a friend! Send a room code and take turns on one tower. Whoever makes it fall loses.
- All art redrawn
- Seven scenes, from a summer beach to a sea palace. Stack higher to reach sunset and night
- Earn a coin for every block and unlock scenes in the store
- Now in English and on iPad
- Pause button added''',
 description='''Tap to drop soft, wobbly white tofu and stack it up.
If even one block falls off the board, the game is over. How high can you go?

JUST ONE TAP
- Drop the floating tofu at the right moment
- Its shadow shows where it will land
- Every hit makes the whole tower jiggle

PLAY WITH A FRIEND
- Send a room code and play a friend who is far away
- Take turns placing tofu on one tower
- Whoever makes it fall loses, so hand over the shakiest tower you can

NORMAL AND HARD
- In Hard mode the tofu spins as it falls

SEVEN SCENES
- Tofu shop garden, summer beach, autumn temple, snow village, summer festival, sea palace and moon night
- The higher you stack, the closer it gets to sunset, then night
- Earn a coin for every block and trade coins for scenes

ABOUT PURCHASES
Free to play, with ads and optional in-app purchases (coins, Starter Pack, Remove Ads). The Moon Night scene comes with the Starter Pack. Each game uses one bean, and a bean comes back every 10 minutes.

Privacy policy: ''' + SITE + 'en.html#privacy'),
}
# 紹介画像：順番・見出し（2行）
SHOTS = ['day', 'versus', 'sunset', 'festival', 'hard', 'scenes', 'moon']
CAPS = {
'ja': [('タップで落とす！', 'ぷるぷる豆腐タワー'), ('友達と交互に置く', '落とした方が負け！'), ('積むほど', '空は夕焼けに'), ('夏祭りの夜空へ', 'どこまで積める？'), ('ハードは くるくる', '回って落ちる！'), ('コインをためて', '背景を集めよう'), ('お月見しながら', 'のんびり つみつみ')],
'en': [('Tap to drop!', 'Stack wobbly tofu'), ('Take turns with a friend', 'Drop it and you lose!'), ('Stack higher', 'and reach the sunset'), ('Up into the festival sky', 'How high can you go?'), ('Hard mode', 'spins the tofu!'), ('Earn coins', 'and unlock new scenes'), ('Relax and stack', 'under the full moon')],
}
if __name__ == '__main__':
    for l, t in T.items():
        for k, n in dict(name=30, subtitle=30, promo=170, keywords=100, description=4000).items(): print(l, k, len(t[k]), '/', n, 'OK' if len(t[k]) <= n else '長すぎ')
