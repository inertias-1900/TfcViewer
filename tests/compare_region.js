// region 层对拍：tfcviewer --dump-region 的输出 vs 服务器导出的 region point 快照
//
// 用法:
//   node tests/compare_region.js <本地产出.csv> <真值.csv>
//
//   本地产出: tfcviewer.exe --dump-region 4829447027606615135 -32 -32
//   真值:     gunzip -c tests/truth/tfg_region_102x130.csv.gz > srv.csv
//
// 规则: float 列容差 0.01；布尔列忽略大小写；其余按字符串比较。19 字段全一致才算通过。

const fs = require('fs');

const csLines = fs.readFileSync(process.argv[2], 'utf8').trim().split(/\r?\n/);
const srvLines = fs.readFileSync(process.argv[3], 'utf8').trim().split(/\r?\n/);

const header = csLines[0].split(',');
const srvHeader = srvLines[0].split(',');
if (header.length !== srvHeader.length) {
  console.log(`列数不同: 本地 ${header.length} / 真值 ${srvHeader.length}`);
  process.exit(1);
}
for (let i = 0; i < header.length; i++) {
  if (header[i] !== srvHeader[i]) console.log(`列名不同 @${i}: ${header[i]} vs ${srvHeader[i]}`);
}

const BOOL = new Set(['land', 'island', 'mountain', 'coastalMountain', 'lake', 'river', 'shore', 'karst']);
const FLOAT = new Set(['temperature', 'rainfall']);

const fieldDiff = new Map();     // 字段 -> 不同数
let rowDiff = 0, same = 0;
const examples = [];

if (csLines.length !== srvLines.length) {
  console.log(`行数不同: 本地 ${csLines.length - 1} / 真值 ${srvLines.length - 1}`);
}

const n = Math.min(csLines.length, srvLines.length);
for (let r = 1; r < n; r++) {
  const a = csLines[r].split(',');
  const b = srvLines[r].split(',');
  if (a[0] !== b[0] || a[1] !== b[1]) {
    console.log(`行 ${r} 坐标不同: ${a[0]},${a[1]} vs ${b[0]},${b[1]}`);
    break;
  }
  let rowOk = true;
  for (let i = 2; i < header.length; i++) {
    const f = header[i];
    let equal;
    if (FLOAT.has(f)) equal = Math.abs(parseFloat(a[i]) - parseFloat(b[i])) <= 0.01;
    else if (BOOL.has(f)) equal = String(a[i]).toLowerCase() === String(b[i]).toLowerCase();
    else equal = String(a[i]) === String(b[i]);
    if (!equal) {
      rowOk = false;
      fieldDiff.set(f, (fieldDiff.get(f) || 0) + 1);
      if (examples.length < 8) examples.push(`(${a[0]},${a[1]}) ${f}: 本地=${a[i]} 真值=${b[i]}`);
    }
  }
  if (rowOk) same++; else rowDiff++;
}

const rows = n - 1;
console.log(`region 对拍: 全字段一致 ${same} / ${rows} 行 = ${(same / rows * 100).toFixed(2)}%；有差异 ${rowDiff} 行`);
if (fieldDiff.size) {
  console.log('\n=== 按字段');
  for (const [f, c] of [...fieldDiff.entries()].sort((x, y) => y[1] - x[1]))
    console.log(String(c).padStart(7) + '  ' + f);
  console.log('\n=== 样例');
  for (const e of examples) console.log('  ' + e);
  process.exitCode = 1;
} else {
  console.log(`\n19 字段全部一致（float 容差 0.01）`);
}
