-- Create cron database if they do not exist
SELECT format('CREATE DATABASE %I', :'cron_db')
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = :'cron_db')\gexec

\c :cron_db

CREATE EXTENSION IF NOT EXISTS pg_cron;

-- Create Event Store and Projection Store databases if they do not exist
SELECT format('CREATE DATABASE %I', :'event_store_db')
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = :'event_store_db')\gexec

SELECT format('CREATE DATABASE %I', :'projection_store_db')
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = :'projection_store_db')\gexec

-- Create service account for pg_cron jobs
CREATE USER svc_cron_worker WITH PASSWORD :'worker_pass';

-- Grant connect to cron database and schema access
DO $$
BEGIN
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO svc_cron_worker', current_database());
END
$$;

GRANT USAGE ON SCHEMA cron TO svc_cron_worker;