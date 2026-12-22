\c :projection_store_db
SET search_path TO :"projection_store_schema", public, pg_temp;
SET ROLE role_projection_store_owner;

BEGIN;

CREATE TABLE IF NOT EXISTS Filin_query
(
    query_key text NOT NULL,
    query_text text NOT NULL
);

-- Table: projections

-- DROP TABLE IF EXISTS projections;

CREATE TABLE IF NOT EXISTS projections
(
    id_hash bigint NOT NULL,
    id_name text,
    type_hash bigint NOT NULL,
    type_name text NOT NULL,
    "position" bigint NOT NULL,
    timestamp_utc timestamp NOT NULL,
    payload bytea  COMPRESSION lz4
);

-- Index: ix_projections

-- DROP INDEX IF EXISTS ix_projections;

CREATE INDEX IF NOT EXISTS ix_projections
    ON projections USING btree
    (id_hash ASC NULLS LAST, type_hash ASC NULLS LAST)
    WITH (fillfactor=50, deduplicate_items=True);

-- Index: ux_projections_identity

CREATE UNIQUE INDEX IF NOT EXISTS ux_projections_identity
    ON projections USING btree
    (id_hash ASC NULLS LAST, type_hash ASC NULLS LAST, id_name ASC NULLS LAST, type_name ASC NULLS LAST)
    NULLS NOT DISTINCT;

CREATE OR REPLACE FUNCTION upsert_projection(
    p_id_hash bigint,
    p_id_name text,
    p_type_hash bigint,
    p_type_name text,
    p_position bigint,
    p_timestamp_utc timestamp,
    p_payload bytea
)
RETURNS VOID
-- Lock down search_path to prevent privilege escalation
SET search_path = :"projection_store_schema", public, pg_temp
AS $$
BEGIN
    INSERT INTO projections (id_hash, id_name, type_hash, type_name, position, timestamp_utc, payload)
    VALUES (p_id_hash, p_id_name, p_type_hash, p_type_name, p_position, p_timestamp_utc, p_payload)
    ON CONFLICT (id_hash, type_hash, id_name, type_name) DO UPDATE
    SET
        position = EXCLUDED.position,
        timestamp_utc = EXCLUDED.timestamp_utc,
        payload = EXCLUDED.payload
    WHERE
        projections.position < EXCLUDED.position
        OR (projections.position <= EXCLUDED.position AND projections.payload IS NULL);
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE FUNCTION upsert_projections_batch(
    p_id_hashes bigint[],
    p_id_names text[],
    p_type_hashes bigint[],
    p_type_names text[],
    p_positions bigint[],
    p_timestamps_utc timestamp[],
    p_payloads bytea[]
)
RETURNS VOID
-- Lock down search_path to prevent privilege escalation
SET search_path = :"projection_store_schema", public, pg_temp
AS $$
BEGIN
    INSERT INTO projections (id_hash, id_name, type_hash, type_name, position, timestamp_utc, payload)
    SELECT
        d.id_hash, d.id_name, d.type_hash, d.type_name, d.new_position, d.new_timestamp_utc, d.new_payload
    FROM (
        SELECT DISTINCT ON (id_hash, type_hash, id_name, type_name)
            id_hash, id_name, type_hash, type_name, new_position, new_timestamp_utc, new_payload
        FROM (
            SELECT
                unnest(p_id_hashes) as id_hash,
                unnest(p_id_names) as id_name,
                unnest(p_type_hashes) as type_hash,
                unnest(p_type_names) as type_name,
                unnest(p_positions) as new_position,
                unnest(p_timestamps_utc) as new_timestamp_utc,
                unnest(p_payloads) as new_payload
        ) incoming
        ORDER BY
            id_hash,
            type_hash,
            id_name NULLS LAST,
            type_name,
            new_position DESC,
            (new_payload IS NULL),
            new_timestamp_utc DESC
    ) d
    ON CONFLICT (id_hash, type_hash, id_name, type_name) DO UPDATE
    SET
        position = EXCLUDED.position,
        timestamp_utc = EXCLUDED.timestamp_utc,
        payload = EXCLUDED.payload
    WHERE
        projections.position < EXCLUDED.position
        OR (projections.position <= EXCLUDED.position AND projections.payload IS NULL);
END;
$$ LANGUAGE plpgsql;

INSERT INTO Filin_query
    VALUES ('ReadStorageKey',
    'SELECT
        position,
        timestamp_utc,
        payload
    FROM
        projections
    WHERE
        id_hash = @id_hash
        AND type_hash = @type_hash
        AND (@id_name IS NOT NULL AND id_name = @id_name OR @id_name IS NULL AND id_name IS NULL)
        AND type_name = @type_name
        AND payload IS NOT NULL');

INSERT INTO Filin_query
    VALUES ('UpsertStorageKey',
    'SELECT upsert_projection(
        @id_hash::bigint,
        @id_name::text,
        @type_hash::bigint,
        @type_name::text,
        @position::bigint,
        @timestamp_utc::timestamp,
        @payload::bytea)');

INSERT INTO Filin_query
    VALUES ('UpsertBatchStorageKey',
    'SELECT upsert_projections_batch(
        ARRAY[@id_hash]::bigint[],
        ARRAY[@id_name]::text[],
        ARRAY[@type_hash]::bigint[],
        ARRAY[@type_name]::text[],
        ARRAY[@position]::bigint[],
        ARRAY[@timestamp_utc]::timestamp[],
        ARRAY[@payload]::bytea[])');

INSERT INTO Filin_query
    VALUES ('ClearStorageKey',
    'UPDATE
        projections
    SET
        payload = NULL       
    WHERE
        id_hash = @id_hash
        AND type_hash = @type_hash
        AND (@id_name IS NOT NULL AND id_name = @id_name OR @id_name IS NULL AND id_name IS NULL)
        AND type_name = @type_name
        AND payload IS NOT NULL
        AND position <= @position');


-- Lock down ownership and grant execution to role_projection_store_app
-- Note: specify the exact argument types of your function in ALTER/GRANT
-- ALTER FUNCTION upsert_projection(bigint, text, bigint, text, bigint, timestamp, bytea) OWNER TO role_projection_store_owner;
REVOKE ALL ON FUNCTION upsert_projection(bigint, text, bigint, text, bigint, timestamp, bytea) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION upsert_projection(bigint, text, bigint, text, bigint, timestamp, bytea) TO role_projection_store_app;

-- ALTER FUNCTION upsert_projections_batch(bigint[], text[], bigint[], text[], bigint[], timestamp[], bytea[]) OWNER TO role_projection_store_owner;
REVOKE ALL ON FUNCTION upsert_projections_batch(bigint[], text[], bigint[], text[], bigint[], timestamp[], bytea[]) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION upsert_projections_batch(bigint[], text[], bigint[], text[], bigint[], timestamp[], bytea[]) TO role_projection_store_app;

-- ALTER TABLE Filin_query OWNER TO role_projection_store_owner;
-- GRANT SELECT ON TABLE Filin_query TO role_projection_store_app;

-- ALTER TABLE projections OWNER TO role_projection_store_owner;
GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE projections TO role_projection_store_app;

COMMIT;

RESET ROLE;