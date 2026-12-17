#!/bin/bash
# Chờ SQL Server sẵn sàng rồi chạy lần lượt các script (idempotent, chạy lại an toàn).
set -euo pipefail
SQLCMD=/opt/mssql-tools18/bin/sqlcmd
ARGS=(-S "${DB_HOST:-sqlserver},1433" -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I)
for i in $(seq 1 60); do
  if $SQLCMD "${ARGS[@]}" -Q "SELECT 1" >/dev/null 2>&1; then break; fi
  echo "Chờ SQL Server ($i)..."; sleep 3
done
$SQLCMD "${ARGS[@]}" -d master -i /db/scripts/000_create_databases.sql
for f in /db/scripts/0*.sql; do
  [ "$(basename "$f")" = "000_create_databases.sql" ] && continue
  echo "Chạy $f"; $SQLCMD "${ARGS[@]}" -d AiQc -i "$f"
done
for f in /db/events/*.sql; do
  echo "Chạy $f"; $SQLCMD "${ARGS[@]}" -d AiQc_Events -i "$f"
done
echo "Khởi tạo database xong."
