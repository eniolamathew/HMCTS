-- 003_create_tasks_table.sql
DO $$
BEGIN
    -- Create the role if it doesn't exist (corrected role name)
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tasks') THEN
        CREATE ROLE tasks WITH NOLOGIN;
        COMMENT ON ROLE tasks IS 'Role for task data management';
    END IF;

    -- Create the schema with explicit authorization
    IF NOT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = 'task') THEN
        CREATE SCHEMA task AUTHORIZATION tasks;  -- Changed to task role
    END IF;

    -- Create the tasks table with columns matching TaskEntity
    CREATE TABLE IF NOT EXISTS task.tasks (
        id INT NOT NULL GENERATED ALWAYS AS IDENTITY (START WITH 1 INCREMENT BY 1),
        casenumber VARCHAR(255) NOT NULL CHECK (casenumber <> ''),
        title VARCHAR(255) NOT NULL CHECK (title <> ''),
        description TEXT NOT NULL CHECK (description <> ''),
        status VARCHAR(10) NOT NULL CHECK (status <> ''),
        createddate TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
        isdeleted BOOLEAN NOT NULL DEFAULT FALSE,
        CONSTRAINT pk_tasks PRIMARY KEY (id)
    );

    -- Set ownership and permissions
    ALTER TABLE task.tasks OWNER TO tasks;
    
    -- Grant permissions
    GRANT ALL PRIVILEGES ON TABLE task.tasks TO tasks;
    GRANT USAGE, SELECT ON SEQUENCE task.tasks_id_seq TO tasks;
    
    -- Add indexes for better performance
    CREATE INDEX IF NOT EXISTS idx_tasks_casenumber ON task.tasks(casenumber);
    CREATE INDEX IF NOT EXISTS idx_tasks_isdeleted ON task.tasks(isdeleted);
    
    -- Add comments for documentation
    COMMENT ON TABLE task.tasks IS 'Stores task information';
    COMMENT ON COLUMN task.tasks.isdeleted IS 'Soft delete flag';
END $$;