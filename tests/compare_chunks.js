// chunk 层 id 级对拍：tfcviewer --dump-chunks 的预测 vs 服务器 .mca 真值
//
// 用法:
//   node tests/compare_chunks.js <truth.json> <pred.csv> [--by-region] [--pairs N]
//
//   truth.json : tmp/srv/chunk_biomes.json（tmp/mca_biomes.js 从 .mca 的 sections[].biomes 解出）
//   pred.csv   : tfcviewer --dump-chunks <seed> <cx0> <cz0> <w> <h> --tfg 的输出
//
// 与旧的 tmp/compare.js 的区别：不经过「渲染成像素 → 颜色反查群系名」的往返，
// 直接比 biome 名字/id，不会因同色群系产生假命中或假未命中。

const fs = require('fs');

const truthPath = process.argv[2] || 'tmp/srv/chunk_biomes.json';
const predPath = process.argv[3] || 'tmp/srv/pred_all.csv';
const byRegion = process.argv.includes('--by-region');
const pairsArg = process.argv.indexOf('--pairs');
const topPairs = pairsArg > 0 ? Number(process.argv[pairsArg + 1]) : 20;

// tfg:earth/rolling_hills / tfc:rolling_hills / minecraft:plains → 统一短名
const norm = s => String(s)
  .replace(/^tfg:earth\//, '')
  .replace(/^tfc:/, '')
  .replace(/^minecraft:/, 'mc:')
  .toLowerCase();

const raw = fs.readFileSync(truthPath, 'utf8').trim();
// 两种真值格式都支持：
//   - tmp/srv/chunk_biomes.json（mca_biomes.js 的原始输出，带 perY）
//   - tests/truth/tfg_chunks_15regions_truth.csv.gz 解出的 CSV（cx,cz,biome,distinct,status）
let truth;
if (raw.startsWith('[') || raw.startsWith('{')) {
  truth = JSON.parse(raw);
} else {
  const lines = raw.split(/\r?\n/);
  const h = lines[0].split(',');
  const ix = h.indexOf('cx'), iz = h.indexOf('cz'), ib = h.indexOf('biome'), id = h.indexOf('distinct');
  const im = h.indexOf('mid');
  if (ix < 0 || iz < 0 || ib < 0) throw new Error('真值 CSV 缺少 cx/cz/biome 列: ' + lines[0]);
  truth = [];
  for (let i = 1; i < lines.length; i++) {
    if (!lines[i]) continue;
    const c = lines[i].split(',');
    // 有 mid 列就用 mid：--dump-chunks 输出的是 chunk 中心 quart，与 mid 同口径；
    // biome 列是全 chunk 16 个 quart 的 dominant，chunk 内跨边界时会不同（档案两份都留）。
    truth.push({
      cx: +c[ix], cz: +c[iz],
      biome: c[ib], mid: im >= 0 ? c[im] : c[ib],
      distinct: id >= 0 ? +c[id] : 1,
    });
  }
}

const lines = fs.readFileSync(predPath, 'utf8').trim().split(/\r?\n/);
const header = lines[0].split(',');
const iPx = header.indexOf('cx'), iZ = header.indexOf('cz'), iName = header.indexOf('name');
if (iPx < 0 || iZ < 0 || iName < 0) throw new Error('预测 CSV 缺少 cx/cz/name 列: ' + lines[0]);

const pred = new Map();
for (let i = 1; i < lines.length; i++) {
  const p = lines[i].split(',');
  pred.set(`${p[iPx]},${p[iZ]}`, p[iName]);
}

let ok = 0, miss = 0, noPred = 0;
const missPairs = new Map();          // 真值 -> 预测
const perTruthBiome = new Map();      // 真值群系 -> {total, ok}
const perRegion = new Map();          // region -> {total, ok}
let multiCell = 0;                    // 4x4x4 单元内群系不唯一的 chunk（真值口径本身有噪声）

for (const c of truth) {
  const key = `${c.cx},${c.cz}`;
  const t = norm(c.mid ?? c.biome);
  if (!pred.has(key)) { noPred++; continue; }
  const p = norm(pred.get(key));
  if (c.distinct > 1) multiCell++;

  const s = perTruthBiome.get(t) || { total: 0, ok: 0 };
  s.total++;
  const rr = `${Math.floor(c.cx / 32)},${Math.floor(c.cz / 32)}`;
  const rg = perRegion.get(rr) || { total: 0, ok: 0 };
  rg.total++;

  if (p === t) { ok++; s.ok++; rg.ok++; }
  else {
    miss++;
    const k = `${t} -> ${p}`;
    missPairs.set(k, (missPairs.get(k) || 0) + 1);
  }
  perTruthBiome.set(t, s);
  perRegion.set(rr, rg);
}

const total = ok + miss;
const pct = total ? (ok / total * 100).toFixed(2) : '0.00';
console.log(`chunk 对拍: 一致 ${ok} / ${total} = ${pct}%，不一致 ${miss}，无预测 ${noPred}`);
if (multiCell) console.log(`（其中 ${multiCell} 个 chunk 的 4x4x4 单元内群系不唯一，真值取 dominant）`);

console.log('\n=== 按真值群系');
console.log('真值群系'.padEnd(26) + '总数'.padStart(7) + '命中'.padStart(7) + '命中率');
for (const [b, s] of [...perTruthBiome.entries()].sort((a, b) => b[1].total - a[1].total)) {
  console.log(b.padEnd(26) + String(s.total).padStart(7) + String(s.ok).padStart(7) +
    `  ${(s.ok / s.total * 100).toFixed(1)}%`);
}

console.log(`\n=== 错配 TOP ${topPairs}`);
for (const [p, n] of [...missPairs.entries()].sort((a, b) => b[1] - a[1]).slice(0, topPairs)) {
  console.log(String(n).padStart(6), p);
}

if (byRegion) {
  console.log('\n=== 按 region 文件');
  for (const [r, s] of [...perRegion.entries()].sort((a, b) => b[1].total - a[1].total)) {
    console.log(`r.${r.replace(',', '.')}`.padEnd(16) + String(s.total).padStart(7) + String(s.ok).padStart(7) +
      `  ${(s.ok / s.total * 100).toFixed(1)}%`);
  }
}
