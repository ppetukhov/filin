#!/bin/sh
set -e

: "${PGDATA:?PGDATA is not set or empty}"

# Resolve target database for pg_cron: PG_CRON_DB -> POSTGRES_DB -> POSTGRES_USER -> postgres
export PG_CRON_DB="${PG_CRON_DB:-${POSTGRES_DB:-${POSTGRES_USER:-postgres}}}"

mkdir -p "$PGDATA"
chmod 700 "$PGDATA"

# Create symlink only on an already initialized cluster so initial initdb sees an empty directory
if [ -f "$PGDATA/PG_VERSION" ] && [ ! -L "$PGDATA/conf.d" ]; then
    ln -s /etc/postgresql "$PGDATA/conf.d"
fi

if [ "$(id -u)" = "0" ]; then
    chown postgres:postgres "$PGDATA"
fi

exec docker-entrypoint.sh "$@" -c "cron.database_name=$PG_CRON_DB"