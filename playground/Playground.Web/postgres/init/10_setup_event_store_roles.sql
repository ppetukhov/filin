\c :event_store_db

-- Create domain group roles (NOLOGIN) and configurable application login (USER)
CREATE ROLE role_event_store_owner NOLOGIN;
CREATE ROLE role_event_store_cron NOLOGIN;
CREATE ROLE role_event_store_app NOLOGIN;

---- Transfer database ownership to role_event_store_owner
-- ALTER DATABASE :"event_store_db" OWNER TO role_event_store_owner;

CREATE USER :"event_store_app_user" WITH PASSWORD :'event_store_app_pass';
GRANT role_event_store_app TO :"event_store_app_user";

-- Check if the target schema differs from 'public'
SELECT :'event_store_schema' <> 'public' AS is_custom_schema \gset

-- Set default search_path for the application user in this database
\if :is_custom_schema
    ALTER USER :"event_store_app_user" IN DATABASE :"event_store_db"
        SET search_path TO :"event_store_schema", public;
\endif

-- Create target schema owned by role_event_store_owner and enforce ownership
CREATE SCHEMA IF NOT EXISTS :"event_store_schema" AUTHORIZATION role_event_store_owner;
ALTER SCHEMA :"event_store_schema" OWNER TO role_event_store_owner;

-- Grant database connect privileges
DO $$
BEGIN
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO role_event_store_cron, role_event_store_app', current_database());
END
$$;

-- Grant schema usage only (no direct table privileges for app)
GRANT USAGE ON SCHEMA :"event_store_schema" TO role_event_store_cron, role_event_store_app;

-- Revoke default public execution on future functions created by owner
ALTER DEFAULT PRIVILEGES FOR ROLE role_event_store_owner IN SCHEMA :"event_store_schema"
    REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
