#!/usr/bin/env bash
# TFG 三层回归：region(19 字段) + chunk + quart + TFC 冒烟
#
# 用法（仓库根目录）:
#   bash tests/regress_tfg.sh
#   可选环境变量: DOTNET_ROOT（默认用 .pi/tooling/dotnet-sdk）、SEED
#
# 前提: 已 `dotnet build -c Release`（脚本只跑已有产物）。
set -euo pipefail

DOTNET_ROOT="${DOTNET_ROOT:-E:/RmDownloads/Codex/pi-agent/.pi/tooling/dotnet-sdk}"
DN="$DOTNET_ROOT/dotnet.exe"
EXE=bin/Release/net8.0/tfcviewer.dll
SEED="${SEED:-4829447027606615135}"
W=tmp/regress
mkdir -p "$W"

# 15 个 region 文件（与真值基线同一批），归档在 tests/truth/regions.txt
if [ ! -s tests/truth/regions.txt ]; then
  echo "缺少 tests/truth/regions.txt（每行 'rx rz'）" >&2
  exit 1
fi

gunzip -c tests/truth/tfg_region_102x130.csv.gz > "$W/truth_region.csv"
gunzip -c tests/truth/tfg_chunks_15regions_truth.csv.gz > "$W/truth_chunks.csv"
gunzip -c tests/truth/tfg_quarts_15regions_truth.csv.gz > "$W/truth_quarts.csv"

echo "cx,cz,rawId,biomeId,name" > "$W/pred_chunks.csv"
echo "qx,qz,rawId,biomeId,name" > "$W/pred_quarts.csv"
while read -r rx rz; do
  [ -z "$rx" ] && continue
  "$DN" $EXE --dump-chunks "$SEED" $((rx*32)) $((rz*32)) 32 32 --tfg | tail -n +2 >> "$W/pred_chunks.csv"
  "$DN" $EXE --dump-quarts "$SEED" $((rx*128)) $((rz*128)) 128 128 --tfg | tail -n +2 >> "$W/pred_quarts.csv"
done < tests/truth/regions.txt
"$DN" $EXE --dump-region "$SEED" -32 -32 > "$W/pred_region.csv"

rc=0
node tests/compare_region.js "$W/pred_region.csv" "$W/truth_region.csv" | tail -3 || rc=1
node tests/compare_chunks.js "$W/truth_chunks.csv" "$W/pred_chunks.csv" | head -1 || rc=1
node tests/compare_quarts.js "$W/truth_quarts.csv" "$W/pred_quarts.csv" | head -2 || rc=1

# TFC 冒烟（共用层链代码，走 TFCLayers 表）
"$DN" $EXE testseed2 512 16 biome "$W/tfc.png" > /dev/null 2>&1
md5="$(md5sum "$W/tfc.png" | cut -d' ' -f1)"
EXPECT=49eacd23c9d430886f3716a77e42d2fa
if [ "$md5" = "$EXPECT" ]; then echo "TFC md5: $md5 (ok)"; else echo "TFC md5: $md5 ≠ $EXPECT（TFC 路径行为变了）"; rc=1; fi

exit $rc
