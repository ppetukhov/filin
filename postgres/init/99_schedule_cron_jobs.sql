\c :cron_db

-- Grant Event Store cron execution group to the cron worker service account
GRANT role_event_store_cron TO svc_cron_worker;

-- Register cron routine executing daily preventive validation sequences at 02:00 AM server time
SELECT cron.schedule_in_database(
    job_name => 'event-store-create-next-partition',
    schedule => '0 2 15 * *',
    command  => format('CALL %I.dcb_check_and_create_partitions()', :'event_store_schema'),
    database => :'event_store_db',
    username => 'svc_cron_worker'
);