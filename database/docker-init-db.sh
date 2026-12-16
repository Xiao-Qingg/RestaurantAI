#!/bin/bash
set -e

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
if [ ! -x "$SQLCMD" ]; then
  SQLCMD="/opt/mssql-tools/bin/sqlcmd"
fi

echo "[db-init] Waiting for SQL Server at db:1433..."
for i in $(seq 1 60); do
  if "$SQLCMD" -S db,1433 -U sa -P "$MSSQL_SA_PASSWORD" -C -Q "SELECT 1" >/dev/null 2>&1; then
    echo "[db-init] SQL Server is ready."
    break
  fi
  sleep 2
done

DB_EXISTS=$("$SQLCMD" -S db,1433 -U sa -P "$MSSQL_SA_PASSWORD" -C -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.databases WHERE name = N'RestaurantAIReviewDB';" | tr -d '[:space:]')

if [ "$DB_EXISTS" = "1" ]; then
  echo "[db-init] Database RestaurantAIReviewDB already exists. Skipping init."
  exit 0
fi

echo "[db-init] Initializing RestaurantAIReviewDB from /sql scripts..."
for f in $(ls /sql/[0-9][0-9]_*.sql | sort); do
  echo "[db-init] Running $f ..."
  "$SQLCMD" -S db,1433 -U sa -P "$MSSQL_SA_PASSWORD" -C -I -f 65001 -i "$f"
done

echo "[db-init] Database initialization completed successfully."
