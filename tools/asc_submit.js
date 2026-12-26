// 課金5つを審査の下書きへ足し、中身を数える（App Store Connect にログインしたページの中で動かす。提出はしない）
const SUB = 'ここに draft が出した番号', IAP = ['6852398193', '6852397515', '6852397860', '6852397649', '6852397516'];
const api = async (p, body) => { const r = await fetch('/iris/' + p, { credentials: 'include', headers: { 'Content-Type': 'application/json' }, method: body ? 'POST' : 'GET', body: body && JSON.stringify(body) }); return { c: r.status, d: await r.json().catch(() => ({})) }; };
const list = async () => ((await api(`v1/reviewSubmissions/${SUB}/items?include=appStoreVersion,inAppPurchaseVersion&limit=50`)).d.included || []);
const have = new Set((await list()).map(x => x.id)), log = [];
for (const i of IAP) {
  const v = ((await api(`v2/inAppPurchases/${i}?include=versions`)).d.included || []).find(x => x.type === 'inAppPurchaseVersions');
  if (!v || have.has(v.id)) { log.push([i, v ? 'ずみ' : '版がない']); continue; }
  const link = (type, id) => ({ data: { type, id } });
  const r = await api('v1/reviewSubmissionItems', { data: { type: 'reviewSubmissionItems', relationships: { reviewSubmission: link('reviewSubmissions', SUB), inAppPurchaseVersion: link('inAppPurchaseVersions', v.id) } } });
  log.push([i, r.c, r.d.errors?.[0]?.detail || '']);
}
({ log, items: (await list()).map(x => x.type) });   // appStoreVersions 1・inAppPurchaseVersions 5 ならよい
