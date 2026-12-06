#!/usr/bin/env bash
set -euo pipefail

: "${PG_CRON_WORKER_PASSWORD:?PG_CRON_WORKER_PASSWORD is not set or empty}"
: "${EVENT_STORE_APP_PASSWORD:?EVENT_STORE_APP_PASSWORD is not set or empty}"
: "${PROJECTION_STORE_APP_PASSWORD:?PROJECTION_STORE_APP_PASSWORD is not set or empty}"

ln -sfn /etc/postgresql "${PGDATA}/conf.d"

if ! grep -qxF "include_dir = 'conf.d'" "${PGDATA}/postgresql.conf"; then
    echo "include_dir = 'conf.d'" >> "${PGDATA}/postgresql.conf"
fi

pg_ctl -D "${PGDATA}" -m fast -w restart

psql_args=(
    -v ON_ERROR_STOP=1
    --username "${POSTGRES_USER}"
    --dbname "${POSTGRES_DB}"
    -v worker_pass="${PG_CRON_WORKER_PASSWORD}"
    -v cron_db="${PG_CRON_DB:-${POSTGRES_DB:-${POSTGRES_USER:-postgres}}}"
    -v event_store_db="${EVENT_STORE_DB:-filin}"
    -v event_store_schema="${EVENT_STORE_SCHEMA:-event_store}"
    -v event_store_app_user="${EVENT_STORE_APP_USER:-svc_event_store_app}"
    -v event_store_app_pass="${EVENT_STORE_APP_PASSWORD}"
    -v projection_store_db="${PROJECTION_STORE_DB:-filin}"
    -v projection_store_schema="${PROJECTION_STORE_SCHEMA:-projection_store}"
    -v projection_store_app_user="${PROJECTION_STORE_APP_USER:-svc_projection_store_app}"
    -v projection_store_app_pass="${PROJECTION_STORE_APP_PASSWORD}"
)

# Execute all SQL scripts in strict alphabetical order against the default database
shopt -s nullglob
for f in /etc/postgresql/init/*.sql; do
    psql "${psql_args[@]}" -f "${f}"
done
