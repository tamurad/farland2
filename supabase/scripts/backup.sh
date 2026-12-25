#!/usr/bin/env bash
# ============================================================================
# backup.sh - ローカル DB のプレイヤーデータを export (前作 farland と同じ運用)
#   出力: supabase/scripts/dev_player_backup.sql
#   使い方: ./supabase/scripts/backup.sh
#
#   対象: game スキーマのうちプレイヤー操作で変わるもの
#     - 国庫 (game.country.treasury) は UPDATE 文で保存 (国は町のマスタが参照するため)
#     - プレイヤー系テーブルは依存関係順 (parents → children) の INSERT 文
#   除外: マスタ (town / road / gear / catalog / opponent / ability / hunt / destination)
#         → マイグレーションで復元
#
#   失敗検出: 各テーブルの「DB 上の実件数」 と 「dump された INSERT 行数」 を照合し、
#             mismatch は exit 3、 0 件は exit 2 で reset_with_backup.sh に伝える
# ============================================================================
set -euo pipefail

OUT='supabase/scripts/dev_player_backup.sql'
ERR_LOG='supabase/scripts/dev_player_backup.err.log'
DB_URL='postgresql://postgres:postgres@127.0.0.1:55322/postgres'

# 依存関係順 (parents → children)
TABLES=(account restart_grant owned training hunt_progress run reward receipt)

> "$ERR_LOG"
ACTUAL_COUNTS=()
DUMPED_COUNTS=()

{
  echo "-- Farland History II player backup"
  echo "-- 生成日時: $(date -u +%Y-%m-%dT%H:%M:%SZ)"
  echo ""
  echo "-- == country (treasury) =="
  psql "$DB_URL" -At -c "select format('update game.country set treasury=%s where id=%s;',treasury,id) from game.country order by id" 2>>"$ERR_LOG"
  echo ""
  for tbl in "${TABLES[@]}"; do
    actual=$(psql "$DB_URL" -At -c "select count(*) from game.$tbl" 2>>"$ERR_LOG" || echo "ERR")
    ACTUAL_COUNTS+=("$actual")
    echo "-- == $tbl =="
    # --column-inserts: 列名付き INSERT (列順が変わっても流し込める)
    dump=$(pg_dump "$DB_URL" --data-only --column-inserts --no-owner --no-acl \
      --table="game.$tbl" 2>>"$ERR_LOG") || {
      echo "-- (pg_dump failed, see $ERR_LOG)"
      DUMPED_COUNTS+=("ERR")
      continue
    }
    inserts=$(echo "$dump" | grep -E "^INSERT INTO game\.$tbl " || true)
    if [[ -n "$inserts" ]]; then
      echo "$inserts"
      DUMPED_COUNTS+=("$(echo "$inserts" | wc -l | tr -d ' ')")
    else
      DUMPED_COUNTS+=("0")
    fi
    echo ""
  done
} > "$OUT"

LINES=$(grep -c "^INSERT" "$OUT" || true)
echo "=== Backup verification ==="
MISMATCH=0
for i in "${!TABLES[@]}"; do
  a="${ACTUAL_COUNTS[$i]:-?}"; d="${DUMPED_COUNTS[$i]:-?}"
  if [[ "$a" == "ERR" || "$d" == "ERR" || "$a" != "$d" ]]; then
    printf "  ⚠️  %-15s actual=%-5s dumped=%-5s (MISMATCH)\n" "${TABLES[$i]}" "$a" "$d" >&2
    MISMATCH=$((MISMATCH + 1))
  else
    printf "  OK %-15s rows=%s\n" "${TABLES[$i]}" "$a"
  fi
done
if [[ -s "$ERR_LOG" ]]; then
  echo "⚠️  pg_dump errors detected (see $ERR_LOG):" >&2
  head -20 "$ERR_LOG" >&2
fi
if [[ "$MISMATCH" -gt 0 ]]; then
  echo "❌ $MISMATCH table(s) had mismatching counts — backup may be incomplete" >&2
  exit 3
fi
if [[ "$LINES" -eq 0 ]]; then
  echo "⚠️  バックアップ 0 件。 DB にプレイヤーデータが無い可能性" >&2
  exit 2
fi
echo "✅ Backup completed: $OUT ($LINES insert statements)"
