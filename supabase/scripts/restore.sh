#!/usr/bin/env bash
# ============================================================================
# restore.sh - backup.sh で export したプレイヤーデータを投入
#   入力: supabase/scripts/dev_player_backup.sql
#   前提: supabase db reset 済み (マイグレーションでスキーマとマスタが存在)
#   使い方: ./supabase/scripts/restore.sh
#   処理: プレイヤー系テーブルを TRUNCATE → 国庫の UPDATE と INSERT を 1 トランザクションで流す
# ============================================================================
set -euo pipefail

IN='supabase/scripts/dev_player_backup.sql'
DB_URL='postgresql://postgres:postgres@127.0.0.1:55322/postgres'

if [[ ! -f "$IN" ]]; then
  echo "Error: $IN not found. Run backup.sh first." >&2
  exit 1
fi

psql "$DB_URL" -v ON_ERROR_STOP=1 --single-transaction \
  -c "truncate game.receipt, game.reward, game.run, game.hunt_progress, game.training, game.owned, game.restart_grant, game.account" \
  -f "$IN"

echo "Restore completed from $IN"
