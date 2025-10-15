-- 001_create_roles.sql (must run before 001_create_upgrade_history.sql)

DO $$ 
BEGIN
    -- Ensure the "tasks" role exists
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tasks') THEN
        CREATE ROLE tasks WITH LOGIN PASSWORD 'your_secure_password';
        COMMENT ON ROLE tasks IS 'Application role for task services';
    END IF;
    
    -- Ensure the "task" database exists
    IF NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'task') THEN
        CREATE DATABASE task;
        COMMENT ON DATABASE task IS 'Database for task services';
    END IF;

    -- Grant privileges to "task" role on "task" database
    GRANT ALL PRIVILEGES ON DATABASE task TO tasks;

    -- Ensure the "upgrade" role exists
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'upgrade') THEN
        CREATE ROLE upgrade WITH NOLOGIN;
        COMMENT ON ROLE upgrade IS 'Role for managing database upgrade infrastructure';
    END IF;
END $$;

