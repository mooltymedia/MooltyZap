UPDATE profiles
SET updated_at = COALESCE(strftime('%Y-%m-%dT%H:%M:%fZ', updated_at, '+0.001 seconds'), updated_at)
WHERE is_child = 1;

INSERT INTO sync_outbox (entity, record_id)
SELECT 'profile', id FROM profiles WHERE is_child = 1 AND (SELECT is_tracking FROM sync_state) = 1;

DROP TRIGGER trg_profiles_sync_update;

ALTER TABLE profiles DROP COLUMN is_child;

CREATE TRIGGER trg_profiles_sync_update AFTER UPDATE OF name, color, region ON profiles
WHEN (SELECT is_tracking FROM sync_state) = 1
BEGIN
    INSERT INTO sync_outbox (entity, record_id) VALUES ('profile', NEW.id);
END;
