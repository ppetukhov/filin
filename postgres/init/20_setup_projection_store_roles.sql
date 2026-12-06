\c :projection_store_db

-- Create domain group roles (NOLOGIN) and configurable application login (USER)
CREATE ROLE role_projection_store_owner NOLOGIN;
CREATE ROLE role_projection_store_app NOLOGIN;

SELECT EXISTS (
    SELECT 1 FROM pg_catalog.pg_roles WHERE rolname = :'projection_store_app_user'
) AS role_exists \gset

\if :role_exists
    ALTER USER :"projection_store_app_user" WITH PASSWORD :'projection_store_app_pass';
\else
    CREATE USER :"projection_store_app_user" WITH PASSWORD :'projection_store_app_pass';
\endif


-- CREATE USER :"projection_store_app_user" WITH PASSWORD :'projection_store_app_pass';

GRANT role_projection_store_app TO :"projection_store_app_user";

-- Check if the target schema differs from 'public'
SELECT :'projection_store_schema' <> 'public' AS is_custom_schema \gset

\if :is_custom_schema
-- Set default search_path for the application user in this database
    ALTER USER :"projection_store_app_user" IN DATABASE :"projection_store_db"
        SET search_path TO :"projection_store_schema", public;
\endif

-- Create target schema owned by role_projection_store_owner and enforce ownership
CREATE SCHEMA IF NOT EXISTS :"projection_store_schema" AUTHORIZATION role_projection_store_owner;
ALTER SCHEMA :"projection_store_schema" OWNER TO role_projection_store_owner;

-- Grant database connect privileges
DO $$
BEGIN
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO role_projection_store_app', current_database());
END
$$;

-- Grant schema usage only
GRANT USAGE ON SCHEMA :"projection_store_schema" TO role_projection_store_app;

-- Grant read-only (SELECT) access to all existing and future tables created by owner
GRANT SELECT ON ALL TABLES IN SCHEMA :"projection_store_schema" TO role_projection_store_app;

ALTER DEFAULT PRIVILEGES FOR ROLE role_projection_store_owner IN SCHEMA :"projection_store_schema"
    GRANT SELECT ON TABLES TO role_projection_store_app;

-- Revoke default public execution on future functions created by owner
ALTER DEFAULT PRIVILEGES FOR ROLE role_projection_store_owner IN SCHEMA :"projection_store_schema"
    REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
