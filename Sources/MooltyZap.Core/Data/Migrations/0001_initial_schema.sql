CREATE TABLE profiles (
    id         TEXT    NOT NULL PRIMARY KEY,
    name       TEXT    NOT NULL CHECK (length(trim(name)) BETWEEN 1 AND 30),
    color      TEXT    NOT NULL,
    is_child   INTEGER NOT NULL DEFAULT 0 CHECK (is_child IN (0, 1)),
    region     TEXT    NOT NULL,
    position   INTEGER NOT NULL,
    created_at TEXT    NOT NULL
) STRICT;

CREATE TABLE games (
    id          TEXT NOT NULL PRIMARY KEY,
    profile_id  TEXT NOT NULL REFERENCES profiles (id) ON DELETE CASCADE,
    is_child    INTEGER NOT NULL CHECK (is_child IN (0, 1)),
    started_at  TEXT NOT NULL,
    finished_at TEXT
) STRICT;

CREATE INDEX ix_games_profile ON games (profile_id, started_at);

CREATE TABLE rounds (
    game_id   TEXT    NOT NULL REFERENCES games (id) ON DELETE CASCADE,
    position  INTEGER NOT NULL CHECK (position > 0),
    movie_id  TEXT    NOT NULL,
    stars     INTEGER NOT NULL CHECK (stars BETWEEN 1 AND 3),
    outcome   TEXT    NOT NULL CHECK (outcome IN ('Found', 'Failed', 'Skipped', 'TimedOut')),
    attempts  INTEGER NOT NULL CHECK (attempts BETWEEN 0 AND 3),
    points    INTEGER NOT NULL,
    played_at TEXT    NOT NULL,
    PRIMARY KEY (game_id, position)
) STRICT, WITHOUT ROWID;

CREATE INDEX ix_rounds_movie ON rounds (movie_id);
