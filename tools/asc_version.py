"""1.1 の下書きを App Store Connect に作る（何度実行してもよい。提出はしない）。1.0 の公開中の文は変わらない
  python tools/asc_version.py state    読むだけ
  python tools/asc_version.py texts    版 1.1 を作り、名前・説明・住所・新機能（store/texts.py）、年齢の答え、審査メモ（連絡先は 1.0 の物が引きつがれる）
  python tools/asc_version.py shots    store/shots の画像
  python tools/asc_version.py build N  ビルド番号 N を選ぶ
  python tools/asc_version.py draft    審査の下書きを作って版を入れる（番号が出る → tools/asc_submit.js で課金5つを足す）
  python tools/asc_version.py submit   審査へ出す（ユーザーの許可を取ってから）"""
import hashlib, os, sys
from concurrent.futures import ThreadPoolExecutor
import requests
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); sys.stdout.reconfigure(encoding='utf-8')
sys.path[:0] = [os.path.join(R, '../../0.master/codemagic/tools'), os.path.join(R, 'store')]
import asc
from texts import T
APP, VER = '6760341433', '1.1'
KIND = {'phone': 'APP_IPHONE_67', 'pad': 'APP_IPAD_PRO_3GEN_129'}
OPEN = ('PREPARE_FOR_SUBMISSION', 'READY_FOR_REVIEW', 'DEVELOPER_REJECTED', 'REJECTED', 'METADATA_REJECTED')
def call(m, p, b=None, ok=(200, 201, 204)):
    for _ in range(4):
        c, d = asc.call(m, p, b)
        if c in ok: return d
        if c < 500 and c != 429: break
    raise SystemExit(f'失敗 {m} {p[:90]} {c} {str(d.get("errors", d))[:500]}')
get = lambda p: call('GET', p)['data']
link = lambda t, i: {'data': {'type': t, 'id': i}}
patch = lambda t, i, at, path=None: call('PATCH', path or f'/v1/{t}/{i}', {'data': {'type': t, 'id': i, 'attributes': at}})
def version(make=False):
    v = get(f'/v1/apps/{APP}/appStoreVersions?filter[versionString]={VER}')
    if v: return v[0]
    if not make: raise SystemExit('1.1 はまだ無い')
    old = get(f'/v1/apps/{APP}/appStoreVersions?limit=1')[0]['attributes']['copyright']  # 著作権の名前は 1.0 と同じ
    return call('POST', '/v1/appStoreVersions', {'data': {'type': 'appStoreVersions', 'attributes': {'platform': 'IOS', 'versionString': VER, 'releaseType': 'AFTER_APPROVAL', 'copyright': old}, 'relationships': {'app': link('apps', APP)}}})['data']
def info(): return next(i for i in get(f'/v1/apps/{APP}/appInfos') if i['attributes'].get('state', i['attributes'].get('appStoreState')) in OPEN)
def locs(path): return {x['attributes']['locale']: x for x in get(path)}
def put(kind, parent, have, l, at):
    if l in have: patch(kind, have[l]['id'], at)
    else: call('POST', f'/v1/{kind}', {'data': {'type': kind, 'attributes': {'locale': l, **at}, 'relationships': {parent[0]: link(parent[1], parent[2])}}})
    print(l, kind, 'OK')
def texts():
    v = version(True); i = info(); a = locs(f'/v1/appInfos/{i["id"]}/appInfoLocalizations'); b = locs(f'/v1/appStoreVersions/{v["id"]}/appStoreVersionLocalizations')
    for l, t in T.items():
        put('appInfoLocalizations', ('appInfo', 'appInfos', i['id']), a, l, dict(name=t['name'], subtitle=t['subtitle'], privacyPolicyUrl=t['privacy']))
        at = dict(description=t['description'], keywords=t['keywords'], promotionalText=t['promo'], supportUrl=t['support'], marketingUrl=t['url'], whatsNew=t['news'])
        put('appStoreVersionLocalizations', ('appStoreVersion', 'appStoreVersions', v['id']), b, l, at)
    g = get(f'/v1/appInfos/{i["id"]}/ageRatingDeclaration')
    patch('ageRatingDeclarations', g['id'], {k: False for k in ('datingAndRelationships', 'sharedLocation', 'socialMedia', 'messagingAndChat', 'userGeneratedContent', 'lootBox', 'gambling', 'unrestrictedWebAccess', 'parentalControls', 'ageAssurance', 'healthOrWellnessTopics')} | {'advertising': True})
    d = get(f'/v1/appStoreVersions/{v["id"]}/appStoreReviewDetail'); notes = open(os.path.join(R, 'store/review_notes.txt'), encoding='utf-8').read().strip()
    if d: patch('appStoreReviewDetails', d['id'], {'notes': notes, 'demoAccountRequired': False}); print('審査メモ OK 連絡先', all(d['attributes'].get(k) for k in ('contactFirstName', 'contactLastName', 'contactPhone', 'contactEmail')))
    else: print('審査メモの入れ物が無い（連絡先を写す許可がいる）')
def one(job):
    k, l, loc = job; d = os.path.join(R, 'store/shots', f'{k}_{l[:2]}'); F = [os.path.join(d, f) for f in sorted(os.listdir(d))]
    sets = {s['attributes']['screenshotDisplayType']: s['id'] for s in get(f'/v1/appStoreVersionLocalizations/{loc}/appScreenshotSets')}
    if k == 'phone' and 'APP_IPHONE_65' in sets: print(l, '1.0 から写った 6.5 インチの古い画像を外す'); call('DELETE', f'/v1/appScreenshotSets/{sets["APP_IPHONE_65"]}')
    sid = sets.get(KIND[k]) or call('POST', '/v1/appScreenshotSets', {'data': {'type': 'appScreenshotSets', 'attributes': {'screenshotDisplayType': KIND[k]}, 'relationships': {'appStoreVersionLocalization': link('appStoreVersionLocalizations', loc)}}})['data']['id']
    for s in get(f'/v1/appScreenshotSets/{sid}/appScreenshots'): call('DELETE', f'/v1/appScreenshots/{s["id"]}')
    ids = []
    for p in F:
        raw = open(p, 'rb').read(); s = call('POST', '/v1/appScreenshots', {'data': {'type': 'appScreenshots', 'attributes': {'fileName': os.path.basename(p), 'fileSize': len(raw)}, 'relationships': {'appScreenshotSet': link('appScreenshotSets', sid)}}})['data']
        for o in s['attributes']['uploadOperations']: requests.request(o['method'], o['url'], headers={h['name']: h['value'] for h in o['requestHeaders']}, data=raw[o['offset']:o['offset'] + o['length']], timeout=120).raise_for_status()
        patch('appScreenshots', s['id'], {'uploaded': True, 'sourceFileChecksum': hashlib.md5(raw).hexdigest()}); ids.append(s['id'])
    call('PATCH', f'/v1/appScreenshotSets/{sid}/relationships/appScreenshots', {'data': [{'type': 'appScreenshots', 'id': i} for i in ids]}); print(k, l, len(ids), '枚')
def shots():
    b = locs(f'/v1/appStoreVersions/{version()["id"]}/appStoreVersionLocalizations')
    with ThreadPoolExecutor(4) as e: list(e.map(one, [(k, l, b[l]['id']) for k in KIND for l in T]))
def build():
    v = version(); b = next(x for x in get(f'/v1/builds?filter[app]={APP}&filter[version]={sys.argv[2]}&filter[preReleaseVersion.version]={VER}') if x['attributes']['processingState'] == 'VALID')
    call('PATCH', f'/v1/appStoreVersions/{v["id"]}/relationships/build', link('builds', b['id'])); print('ビルド', sys.argv[2])
def state():
    v = version(); print(VER, v['attributes']['appStoreState'], v['attributes']['copyright'])
    for l, x in locs(f'/v1/appStoreVersions/{v["id"]}/appStoreVersionLocalizations').items():
        print(l, '空', [k for k, w in x['attributes'].items() if not w])
        for s in get(f'/v1/appStoreVersionLocalizations/{x["id"]}/appScreenshotSets'): print('  ', s['attributes']['screenshotDisplayType'], [(q['attributes']['fileName'], (q['attributes'].get('assetDeliveryState') or {}).get('state')) for q in get(f'/v1/appScreenshotSets/{s["id"]}/appScreenshots')])
    g = get(f'/v1/appInfos/{info()["id"]}/ageRatingDeclaration')['attributes']; print('年齢の空き', [k for k, w in g.items() if w is None])
def sub(): return next((x for x in get(f'/v1/reviewSubmissions?filter[app]={APP}&filter[platform]=IOS&limit=50') if x['attributes']['state'] == 'READY_FOR_REVIEW'), None)
def items(i): return get(f'/v1/reviewSubmissions/{i}/items?limit=50')
def draft():
    v = version(); s = sub() or call('POST', '/v1/reviewSubmissions', {'data': {'type': 'reviewSubmissions', 'attributes': {'platform': 'IOS'}, 'relationships': {'app': link('apps', APP)}}})['data']
    if not items(s['id']): call('POST', '/v1/reviewSubmissionItems', {'data': {'type': 'reviewSubmissionItems', 'relationships': {'reviewSubmission': link('reviewSubmissions', s['id']), 'appStoreVersion': link('appStoreVersions', v['id'])}}})
    print('下書きの番号', s['id'], '中身', len(items(s['id'])))
def submit():
    s = sub(); n = len(items(s['id'])) if s else 0
    if n != 6: raise SystemExit(f'中身が {n} 件（版1＋課金5＝6件のはず）。出さない')
    print(patch('reviewSubmissions', s['id'], {'submitted': True})['data']['attributes']['state'])
if __name__ == '__main__': {'texts': texts, 'shots': shots, 'build': build, 'state': state, 'draft': draft, 'submit': submit}[sys.argv[1]]()
