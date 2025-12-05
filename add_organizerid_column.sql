-- Manual SQL script to add OrganizerId column if migration didn't apply
-- Run this in your PostgreSQL database if the migration didn't work

-- Check if column already exists
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 
        FROM information_schema.columns 
        WHERE table_name = 'Events' 
        AND column_name = 'OrganizerId'
    ) THEN
        -- Add the column
        ALTER TABLE "Events" ADD COLUMN "OrganizerId" text;
        
        -- Create index
        CREATE INDEX IF NOT EXISTS "IX_Events_OrganizerId" ON "Events" ("OrganizerId");
        
        -- Add foreign key
        ALTER TABLE "Events" 
        ADD CONSTRAINT "FK_Events_AspNetUsers_OrganizerId" 
        FOREIGN KEY ("OrganizerId") 
        REFERENCES "AspNetUsers" ("Id") 
        ON DELETE SET NULL;
        
        RAISE NOTICE 'OrganizerId column added successfully';
    ELSE
        RAISE NOTICE 'OrganizerId column already exists';
    END IF;
END $$;

