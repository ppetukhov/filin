\c :event_store_db
SET search_path TO :"event_store_schema", public, pg_temp;

BEGIN;

-- ==============================================================================
-- 📅 2. AUTOMATED DECLARATIVE PARTITION EXPANSION (PREVENTIVE DDL ENGINE)
-- ==============================================================================

-- Run inside the event_store database as table owner (e.g., postgres)
CREATE OR REPLACE PROCEDURE dcb_check_and_create_partitions()
LANGUAGE plpgsql
SECURITY DEFINER
-- Lock down search_path to prevent privilege escalation
SET search_path = :"event_store_schema", public, pg_temp
AS $$
DECLARE
    v_current_pos bigint;                             -- Native integer offset baseline tracking reference
    v_partition_size bigint := 2000000;               -- Hard-coded architectural partition range step factor
    v_current_section_idx bigint;                     
    v_target_section_idx bigint;                      
    v_section_start bigint;                           
    v_section_end bigint;                             
    v_partition_name text;                            
    v_sql text;                                       
BEGIN
    -- Query active timeline status metrics directly from core counter sequences
    SELECT current_position INTO v_current_pos FROM dcb_global_counter WHERE counter_name = 'main_sequence';
    v_current_section_idx := v_current_pos / v_partition_size;
    
    -- Guarantee proactive allocation boundaries for current and next upcoming logs segments
    FOR i IN 0..1 LOOP
        v_target_section_idx := v_current_section_idx + i;
        v_section_start := v_target_section_idx * v_partition_size;
        v_section_end := v_section_start + v_partition_size;
        v_partition_name := 'dcb_events_p' || (v_target_section_idx + 1);
        
        v_sql := format(
            'CREATE TABLE IF NOT EXISTS %I PARTITION OF dcb_events FOR VALUES FROM (%s) TO (%s);',
            v_partition_name, v_section_start, v_section_end
        );
        EXECUTE v_sql;
        
        -- Optimize physical block layout to eliminate fragmentation overhead completely
        EXECUTE format('ALTER TABLE %I SET (fillfactor = 100);', v_partition_name);
    END LOOP;
END;
$$;

-- 2. Lock down procedure ownership and grant execution to domain cron role
ALTER PROCEDURE dcb_check_and_create_partitions() OWNER TO role_event_store_owner;
REVOKE ALL ON PROCEDURE dcb_check_and_create_partitions() FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE dcb_check_and_create_partitions() TO role_event_store_cron;

-- 3. Immediately create partitions
CALL dcb_check_and_create_partitions();

COMMIT;