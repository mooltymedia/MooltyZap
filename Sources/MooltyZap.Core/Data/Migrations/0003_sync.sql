ALTER TABLE profiles ADD COLUMN updated_at TEXT NOT NULL DEFAULT '';

UPDATE profiles SET updated_at = created_at;

CREATE TABLE deleted_profiles (
    id TEXT NOT NULL PRIMARY KEY
) STRICT, WITHOUT ROWID;

CREATE TABLE sync_state (
    id              INTEGER PRIMARY KEY CHECK (id = 1),
    device_id       TEXT    NOT NULL,
    device_location TEXT,
    group_id        TEXT,
    group_key       BLOB,
    cursor          INTEGER NOT NULL DEFAULT 0,
    cursor_proof    BLOB,
    is_tracking     INTEGER NOT NULL DEFAULT 0 CHECK (is_tracking IN (0, 1)),
    last_synced_at  TEXT,
    CHECK ((group_id IS NULL) = (group_key IS NULL))
) STRICT;

INSERT INTO sync_state (id, device_id) VALUES (1, lower(hex(randomblob(16))));

CREATE TABLE sync_outbox (
    seq       INTEGER PRIMARY KEY AUTOINCREMENT,
    entity    TEXT NOT NULL,
    record_id TEXT NOT NULL
) STRICT;

CREATE TRIGGER trg_profiles_sync_insert AFTER INSERT ON profiles
WHEN (SELECT is_tracking FROM sync_state) = 1
BEGIN
    INSERT INTO sync_outbox (entity, record_id) VALUES ('profile', NEW.id);
END;

CREATE TRIGGER trg_profiles_sync_update AFTER UPDATE OF name, color, is_child, region ON profiles
WHEN (SELECT is_tracking FROM sync_state) = 1
BEGIN
    INSERT INTO sync_outbox (entity, record_id) VALUES ('profile', NEW.id);
END;

CREATE TRIGGER trg_profiles_sync_delete AFTER DELETE ON profiles
WHEN (SELECT is_tracking FROM sync_state) = 1
BEGIN
    INSERT OR IGNORE INTO deleted_profiles (id) VALUES (OLD.id);
    INSERT INTO sync_outbox (entity, record_id) VALUES ('profile', OLD.id);
END;

CREATE TRIGGER trg_rounds_sync_insert AFTER INSERT ON rounds
WHEN (SELECT is_tracking FROM sync_state) = 1
BEGIN
    INSERT INTO sync_outbox (entity, record_id) VALUES ('round', NEW.game_id || ':' || NEW.position);
END;
