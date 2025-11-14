-- Create additional schemas if needed
CREATE SCHEMA IF NOT EXISTS pmo;

-- Create extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Create audit function
CREATE OR REPLACE FUNCTION pmo.update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
    NEW."UpdatedAt" = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ language 'plpgsql';

-- Grant permissions
GRANT ALL PRIVILEGES ON SCHEMA pmo TO pmo_user;
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA pmo TO pmo_user;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA pmo TO pmo_user;

-- Create indexes for performance
-- These will be created after EF Core migrations run
-- Just placeholders to show where custom indexes would go

-- Sample data (optional - for demo purposes)
-- This will be inserted after EF Core creates tables