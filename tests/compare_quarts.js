// quart 级（4 方块）对拍：tfcviewer --dump-quarts 的预测 vs .mca paletted container 真值
//
// 用法:
//   node tests/compare_quarts.js <quarts.csv> <qpred.csv> [--pairs N]
//
//   quarts.csv : tmp/mca_quarts.js 的输出（cx,cz,qx,qz,biome）
//   qpred.csv  : tfcviewer --dump-quarts <seed> <qx0> <qz0> <w> <h> --tfg 的输出（qx,qz,rawId,biomeId,name）
//
// quart 级是 1:1 的真实分辨率（一个 chunk = 4x4 quart，可跨群系边界），
// 比 chunk 级（每 chunk 取中心 quart 或 dominant）更严格。

const fs = require('fs');

const truthPath = process.argv[2] || 'tmp/srv/quarts.csv';
const predPath = process.argv[3] || 'tmp/srv/qpred_all.csv';
const pairsArg = process.argv.indexOf('--pairs');
const topPairs = pairsArg > 0 ? Number(process.argv[pairsArg + 1]) : 20;

const norm = s => String(s)
  .replace(/^tfg:earth\//, '')
  .replace(/^tfc:/, '')
  .replace(/^minecraft:/, 'mc:')
  .toLowerCase();

// --- 预测
const plines = fs.readFileSync(predPath, 'utf8').trim().split(/\r?\n/);
const ph = plines[0].split(',');
const pQx = ph.indexOf('qx'), pQz = ph.indexOf('qz'), pName = ph.indexOf('name');
if (pQx < 0 || pQz < 0 || pName < 0) throw new Error('预测 CSV 缺少 qx/qz/name: ' + plines[0]);
const pred = new Map();
for (let i = 1; i < plines.length; i++) {
  const c = plines[i].split(',');
  pred.set(`${c[pQx]},${c[pQz]}`, c[pName]);
}

// --- 真值
const tlines = fs.readFileSync(truthPath, 'utf8').trim().split(/\r?\n/);
const th = tlines[0].split(',');
const tCx = th.indexOf('cx'), tCz = th.indexOf('cz'), tQx = th.indexOf('qx'), tQz = th.indexOf('qz'), tB = th.indexOf('biome');
if (tQx < 0) throw new Error('真值 CSV 缺少 qx/qz/biome: ' + tlines[0]);

let ok = 0, miss = 0, noPred = 0;
const perBiome = new Map();
const missPairs = new Map();
const perChunk = new Map();   // chunk -> {total, ok}

for (let i = 1; i < tlines.length; i++) {
  const c = tlines[i].split(',');
  const key = `${c[tQx]},${c[tQz]}`;
  const t = norm(c[tB]);
  const ck = `${c[tCx]},${c[tCz]}`;
  const ch = perChunk.get(ck) || { total: 0, ok: 0 };
  ch.total++;

  if (!pred.has(key)) { noPred++; perChunk.set(ck, ch); continue; }
  const p = norm(pred.get(key));
  const s = perBiome.get(t) || { total: 0, ok: 0 };
  s.total++;
  if (p === t) { ok++; s.ok++; ch.ok++; }
  else {
    miss++;
    const k = `${t} -> ${p}`;
    missPairs.set(k, (missPairs.get(k) || 0) + 1);
  }
  perBiome.set(t, s);
  perChunk.set(ck, ch);
}

const total = ok + miss;
console.log(`quart 对拍: 一致 ${ok} / ${total} = ${(ok / total * 100).toFixed(2)}%，不一致 ${miss}，无预测 ${noPred}`);

let chunkPerfect = 0, chunkAny = 0;
for (const s of perChunk.values()) {
  if (s.ok === s.total) chunkPerfect++;
  if (s.ok > 0) chunkAny++;
}
console.log(`chunk 口径: 16 个 quart 全对的 chunk ${chunkPerfect} / ${perChunk.size}` +
  ` = ${(chunkPerfect / perChunk.size * 100).toFixed(2)}%；至少对 1 个 ${chunkAny}`);

console.log('\n=== 按真值群系');
console.log('真值群系'.padEnd(26) + 'quart数'.padStart(9) + '命中'.padStart(8) + '命中率');
for (const [b, s] of [...perBiome.entries()].sort((a, b) => b[1].total - a[1].total)) {
  console.log(b.padEnd(26) + String(s.total).padStart(9) + String(s.ok).padStart(8) +
    `  ${(s.ok / s.total * 100).toFixed(1)}%`);
}

console.log(`\n=== 错配 TOP ${topPairs}`);
for (const [p, n] of [...missPairs.entries()].sort((a, b) => b[1] - a[1]).slice(0, topPairs)) {
  console.log(String(n).padStart(6), p);
}
