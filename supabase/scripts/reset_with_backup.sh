#!/usr/bin/env bash
# ============================================================================
# reset_with_backup.sh - backup → reset → restore を 1 コマンドで
#   仕様: backup.sh でプレイヤーデータ export → supabase db reset → restore.sh で復元
#   使い方: ./supabase/scripts/reset_with_backup.sh
#
#   安全機構:
#     - backup 0 件 → 確認プロンプトで中止可能
#     - タイムスタンプ付きで履歴保存 (復元失敗時の手動復旧用)
# ============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/../.." && pwd)"
cd "$ROOT_DIR"

TS=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR='supabase/scripts/backups'
mkdir -p "$BACKUP_DIR"

# 1. backup (プレイヤーデータを全行ダンプ)
echo "→ [1/3] backup..."
set +e
./supabase/scripts/backup.sh
BACKUP_EXIT=$?
set -e

if [[ $BACKUP_EXIT -eq 2 ]]; then
  # backup 0 件: ユーザーに確認
  echo ""
  echo "⚠️  バックアップが 0 件でした。 このまま reset すると現在の DB データが消失します。"
  read -p "それでも続行しますか? (y/N): " ans
  if [[ "$ans" != "y" && "$ans" != "Y" ]]; then
    echo "中止しました。"
    exit 1
  fi
elif [[ $BACKUP_EXIT -eq 3 ]]; then
  # backup mismatch: 一部テーブルが silent failure している可能性
  echo ""
  echo "⚠️  バックアップで一部テーブルの件数が DB と一致しませんでした。"
  echo "   reset を強行すると 該当テーブルのデータが失われます。"
  echo "   詳細: supabase/scripts/dev_player_backup.err.log を確認"
  read -p "それでも続行しますか? (y/N): " ans
  if [[ "$ans" != "y" && "$ans" != "Y" ]]; then
    echo "中止しました。"
    exit 1
  fi
elif [[ $BACKUP_EXIT -ne 0 ]]; then
  echo "Error: backup.sh が失敗 (exit $BACKUP_EXIT)" >&2
  exit 1
fi

# タイムスタンプ付きで履歴保存
cp 'supabase/scripts/dev_player_backup.sql' "$BACKUP_DIR/backup_$TS.sql"
echo "  履歴保存: $BACKUP_DIR/backup_$TS.sql"

# 2. db reset
echo "→ [2/3] supabase db reset..."
supabase db reset

# 3. restore
echo "→ [3/3] restore..."
./supabase/scripts/restore.sh

echo ""
echo "✓ 完了。 backup → reset → restore が成功しました。"
echo "  万一 restore が失敗した場合は $BACKUP_DIR/backup_$TS.sql から手動復元可能"
