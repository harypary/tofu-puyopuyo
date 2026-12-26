"""課金5商品を App Store Connect に登録する（何度実行してもよい。あるものは直すだけ。見本 game/50 tools/asc_iap.py）
  python tools/asc_iap.py register   登録・日英の名前・値段・配信国
  python tools/asc_iap.py text       違っている名前・説明だけ直す
  python tools/asc_iap.py shots      審査用画像（store/iap/iap_<id>.png）を付ける
  python tools/asc_iap.py state      いまの状態と値段を読む
名前・値段・ID は Assets/Scripts/Store.cs の Store.All にそろえる（check で照合）。"""
import hashlib, os, re, sys
import requests
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', '..', '0.master', 'codemagic', 'tools'))
import asc  # noqa: E402

sys.stdout.reconfigure(encoding='utf-8')
BUNDLE = 'com.harypary.tofupuyopuyo'
ONCE, MANY = 'NON_CONSUMABLE', 'CONSUMABLE'
# key, 種類, 円, ドル, 日本語名, 日本語説明, 英語名, 英語説明（名前30字・説明55字まで）
ITEMS = [
    ('starter', ONCE, 480, '2.99', 'スタートパック', '限定の背景「お月見」＋コイン1000枚。背景はずっと使える', 'Starter Pack', 'Exclusive Moon Night scene (yours forever) + 1000 coins'),
    ('noads', ONCE, 800, '4.99', '広告を消す', 'ごほうびも広告なし。まめ（遊べる回数）も減らない', 'Remove Ads', 'Get rewards without ads. Unlimited beans (plays)'),
    ('coins1', MANY, 300, '1.99', 'コイン600枚', '背景と交換できるコイン', '600 Coins', 'Coins to unlock scenes'),
    ('coins2', MANY, 800, '4.99', 'コイン2000枚', '背景と交換できるコイン', '2000 Coins', 'Coins to unlock scenes'),
    ('coins3', MANY, 1500, '9.99', 'コイン4500枚', '背景と交換できるコイン', '4500 Coins', 'Coins to unlock scenes'),
]
NOTE = 'On the title screen (the first screen after launch), tap the coin counter with the green "+" at the top center. The Store opens. Tap the price button in the row "{0}". "Restore" is at the bottom of the same Store panel.'
bad = 0


def call(method, path, body=None, ok=(200, 201, 204)):
    global bad
    c, d = asc.call(method, path, body)
    if c not in ok:
        bad += 1
        print('  !!', method, path[:90], c, str(d.get('errors', d))[:400])
    return c, d


def link(kind, i):
    return {'data': {'type': kind, 'id': i}}


def check_code():
    cs = open(os.path.join(HERE, '..', 'Assets', 'Scripts', 'Store.cs'), encoding='utf-8').read()
    assert f'"{BUNDLE}." + id' in cs
    rows = re.findall(r'new Goods \{ id="(\w+)", ja="([^"]+)", en="([^"]+)",.*?yen="¥([\d,]+)", usd="\$([\d.]+)"([^}]*)', cs)
    assert len(rows) == len(ITEMS), len(rows)
    for (key, kind, yen, usd, ja, dja, en, den), r in zip(ITEMS, rows):
        assert r[:5] == (key, ja, en, f'{yen:,}', usd), (key, r)
        assert (kind == ONCE) == ('keep=true' in r[5]), key
        assert max(len(ja), len(en)) <= 30 and max(len(dja), len(den)) <= 55, (key, len(dja), len(den))
    print('ゲーム内の名前・値段・種類と一致')


def existing():
    _, d = call('GET', f'/v1/apps/{APP}/inAppPurchasesV2?limit=50')
    return {x['attributes']['productId']: x for x in d.get('data', [])}


def price_point(iid, territory, price):
    url = f'/v2/inAppPurchases/{iid}/pricePoints?filter[territory]={territory}&limit=200'
    while url:
        _, d = call('GET', url)
        for p in d.get('data', []):
            if abs(float(p['attributes']['customerPrice']) - float(price)) < 0.001:
                return p['id']
        url = (d.get('links', {}).get('next') or '').replace(asc.BASE, '')
    raise SystemExit(f'価格ポイントが無い {territory} {price}')


def register():
    check_code()
    have = existing()
    _, d = call('GET', '/v1/territories?limit=200')
    lands = [t['id'] for t in d['data']]
    for key, kind, yen, usd, ja, dja, en, den in ITEMS:
        pid = f'{BUNDLE}.{key}'
        note = NOTE.format(en)
        if pid in have:
            iid = have[pid]['id']
            call('PATCH', f'/v2/inAppPurchases/{iid}', {'data': {'type': 'inAppPurchases', 'id': iid, 'attributes': {'name': en, 'reviewNote': note}}})
        else:
            c, d = call('POST', '/v2/inAppPurchases', {'data': {'type': 'inAppPurchases', 'attributes': {
                'name': en, 'productId': pid, 'inAppPurchaseType': kind, 'reviewNote': note, 'familySharable': False},
                'relationships': {'app': link('apps', APP)}}})
            if c != 201: continue
            iid = d['data']['id']
        _, d = call('GET', f'/v2/inAppPurchases/{iid}/inAppPurchaseLocalizations')
        locs = {x['attributes']['locale']: x['id'] for x in d.get('data', [])}
        for loc, name, desc in (('ja', ja, dja), ('en-US', en, den)):
            at = {'name': name, 'description': desc}
            if loc in locs:
                call('PATCH', f'/v1/inAppPurchaseLocalizations/{locs[loc]}', {'data': {'type': 'inAppPurchaseLocalizations', 'id': locs[loc], 'attributes': at}})
            else:
                call('POST', '/v1/inAppPurchaseLocalizations', {'data': {'type': 'inAppPurchaseLocalizations', 'attributes': {**at, 'locale': loc},
                     'relationships': {'inAppPurchaseV2': link('inAppPurchases', iid)}}})
        points = {'us': price_point(iid, 'USA', usd), 'jp': price_point(iid, 'JPN', yen)}
        c, _ = call('POST', '/v1/inAppPurchasePriceSchedules', {
            'data': {'type': 'inAppPurchasePriceSchedules', 'relationships': {
                'inAppPurchase': link('inAppPurchases', iid), 'baseTerritory': link('territories', 'USA'),
                'manualPrices': {'data': [{'type': 'inAppPurchasePrices', 'id': '${%s}' % k} for k in points]}}},
            'included': [{'type': 'inAppPurchasePrices', 'id': '${%s}' % k, 'attributes': {'startDate': None},
                          'relationships': {'inAppPurchasePricePoint': link('inAppPurchasePricePoints', p)}} for k, p in points.items()]})
        c2, _ = call('POST', '/v1/inAppPurchaseAvailabilities', {'data': {'type': 'inAppPurchaseAvailabilities', 'attributes': {'availableInNewTerritories': True},
                     'relationships': {'inAppPurchase': link('inAppPurchases', iid), 'availableTerritories': {'data': [{'type': 'territories', 'id': t} for t in lands]}}}})
        print(key, iid, '値段', c, '配信国', c2)
    print('失敗', bad)


def text():
    """違っている名前・説明だけ直す（値段・配信国には触れない）"""
    check_code()
    have = existing()
    for key, kind, yen, usd, ja, dja, en, den in ITEMS:
        _, d = call('GET', f'/v2/inAppPurchases/{have[f"{BUNDLE}.{key}"]["id"]}/inAppPurchaseLocalizations')
        for x in d['data']:
            at = {'ja': {'name': ja, 'description': dja}, 'en-US': {'name': en, 'description': den}}[x['attributes']['locale']]
            if any(x['attributes'][k] != v for k, v in at.items()):
                c, _ = call('PATCH', f'/v1/inAppPurchaseLocalizations/{x["id"]}', {'data': {'type': 'inAppPurchaseLocalizations', 'id': x['id'], 'attributes': at}})
                print(key, x['attributes']['locale'], '直した', c)
    print('失敗', bad)


def shots():
    have = existing()
    for key, *_ in ITEMS:
        iid = have[f'{BUNDLE}.{key}']['id']
        data = open(os.path.join(HERE, '..', 'store', 'iap', 'iap_' + key + '.png'), 'rb').read()
        c, d = call('GET', f'/v2/inAppPurchases/{iid}/appStoreReviewScreenshot', ok=(200, 404))
        if c == 200 and d.get('data'):
            call('DELETE', f'/v1/inAppPurchaseAppStoreReviewScreenshots/{d["data"]["id"]}')
        c, d = call('POST', '/v1/inAppPurchaseAppStoreReviewScreenshots', {'data': {'type': 'inAppPurchaseAppStoreReviewScreenshots',
                    'attributes': {'fileName': key + '.png', 'fileSize': len(data)}, 'relationships': {'inAppPurchaseV2': link('inAppPurchases', iid)}}})
        if c != 201: continue
        sid = d['data']['id']
        for op in d['data']['attributes']['uploadOperations']:
            requests.request(op['method'], op['url'], headers={h['name']: h['value'] for h in op['requestHeaders']},
                             data=data[op['offset']:op['offset'] + op['length']], timeout=120).raise_for_status()
        c, _ = call('PATCH', f'/v1/inAppPurchaseAppStoreReviewScreenshots/{sid}', {'data': {'type': 'inAppPurchaseAppStoreReviewScreenshots', 'id': sid,
                    'attributes': {'uploaded': True, 'sourceFileChecksum': hashlib.md5(data).hexdigest()}}})
        print(key, '画像', c)
    print('失敗', bad)


def state():
    for pid, x in existing().items():
        i = x['id']
        _, l = call('GET', f'/v2/inAppPurchases/{i}/inAppPurchaseLocalizations')
        _, p = call('GET', f'/v1/inAppPurchasePriceSchedules/{i}/manualPrices?include=inAppPurchasePricePoint,territory&limit=50')
        pts = {y['id']: y['attributes']['customerPrice'] for y in p.get('included', []) if y['type'] == 'inAppPurchasePricePoints'}
        prices = {y['relationships']['territory']['data']['id']: pts.get(y['relationships']['inAppPurchasePricePoint']['data']['id']) for y in p.get('data', [])}
        _, sh = call('GET', f'/v2/inAppPurchases/{i}/appStoreReviewScreenshot', ok=(200, 404))
        sh = (((sh.get('data') or {}).get('attributes') or {}).get('assetDeliveryState') or {}).get('state')
        print(pid, '画像', sh, x['attributes']['inAppPurchaseType'], x['attributes']['state'], prices, {y['attributes']['locale']: (y['attributes']['name'], y['attributes']['description']) for y in l['data']})


if __name__ == '__main__':
    if sys.argv[1] in ('register', 'shots') and len(sys.argv) > 2:  # 1つだけ（5つ同時に走らせると早い）
        check_code(); check_code = lambda: None; ITEMS = [x for x in ITEMS if x[0] == sys.argv[2]]
    if sys.argv[1] != 'check': APP = call('GET', f'/v1/apps?filter[bundleId]={BUNDLE}')[1]['data'][0]['id']
    {'register': register, 'shots': shots, 'text': text, 'state': state, 'check': check_code}[sys.argv[1]]()
