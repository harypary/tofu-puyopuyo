// App のプライバシー（表は store/data.md）。App Store Connect にログインしたページで動かす。
// まず MODE='read' で今の行を見る。'write' は今の行を消して入れ直し、公開までする → ユーザーの許可を取ってから
(async () => {
  const MODE = 'read', APP = '6760341433', LINK = 'DATA_LINKED_TO_YOU', FREE = 'DATA_NOT_LINKED_TO_YOU', TRACK = 'DATA_USED_TO_TRACK_YOU';
  const table = [
    ['THIRD_PARTY_ADVERTISING', FREE, 'COARSE_LOCATION DEVICE_ID PRODUCT_INTERACTION ADVERTISING_DATA'],
    ['ANALYTICS', LINK, 'COARSE_LOCATION DEVICE_ID USER_ID PURCHASE_HISTORY PRODUCT_INTERACTION ADVERTISING_DATA PERFORMANCE_DATA OTHER_DIAGNOSTIC_DATA OTHER_DATA'],
    ['ANALYTICS', FREE, 'CRASH_DATA'],
    ['APP_FUNCTIONALITY', LINK, 'COARSE_LOCATION USER_ID GAMEPLAY_CONTENT'],
    [null, TRACK, 'DEVICE_ID ADVERTISING_DATA PURCHASE_HISTORY']];
  const rows = table.flatMap(([p, d, l]) => l.split(' ').map(c => [c, p, d]));
  const api = async (path, method = 'GET', data) => { const r = await fetch('/iris/v1/' + path, { method, credentials: 'include', headers: { 'Content-Type': 'application/json' }, body: data && JSON.stringify({ data }) }); return { code: r.status, ...(await r.json().catch(() => ({}))) }; };
  const now = async () => (await api(`apps/${APP}/dataUsages?limit=200&include=category,purpose,dataProtection`)).data || [];
  const show = x => ['category', 'purpose', 'dataProtection'].map(k => x.relationships?.[k]?.data?.id || '-').join(' / ');
  const old = await now(); if (MODE === 'read') return { 今: old.map(show), 予定: rows.length, 公開: (await api(`apps/${APP}/dataUsagePublishState`)).data?.attributes };
  const known = new Set((await api('appDataUsageCategories?limit=200')).data.map(x => x.id)), odd = rows.filter(r => !known.has(r[0])); if (odd.length) return { 知らない種類: odd };
  for (const x of old) await api('appDataUsages/' + x.id, 'DELETE');
  const to = (type, id) => ({ data: { type, id } }), codes = [];
  for (const [c, p, d] of rows) { const relationships = { app: to('apps', APP), category: to('appDataUsageCategories', c), dataProtection: to('appDataUsageDataProtections', d) }; if (p) relationships.purpose = to('appDataUsagePurposes', p); codes.push((await api('appDataUsages', 'POST', { type: 'appDataUsages', relationships })).code); }
  if ((await now()).length !== rows.length) return { 公開していない: codes };
  const done = await api(`appDataUsagesPublishState/${APP}`, 'PATCH', { type: 'appDataUsagesPublishState', id: APP, attributes: { published: true } });
  return { 行: (await now()).length, 公開: done.code, 状態: done.data?.attributes?.published };
})();
