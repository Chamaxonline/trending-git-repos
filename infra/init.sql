-- Auto-executed by the postgres Docker container on first start.
-- Mount path: /docker-entrypoint-initdb.d/init.sql

CREATE TABLE IF NOT EXISTS repo_snapshots (
    id               TEXT             PRIMARY KEY,
    repo_full_name   TEXT             NOT NULL,
    stars            INTEGER          NOT NULL DEFAULT 0,
    forks            INTEGER          NOT NULL DEFAULT 0,
    open_prs         INTEGER          NOT NULL DEFAULT 0,
    commit_count_24h INTEGER          NOT NULL DEFAULT 0,
    trend_score      DOUBLE PRECISION NOT NULL DEFAULT 0,
    captured_at      TIMESTAMPTZ      NOT NULL
);

-- Supports GetLatestAsync: filter by name, pick most-recent row cheaply
CREATE INDEX IF NOT EXISTS idx_repo_snapshots_name_time
    ON repo_snapshots (repo_full_name, captured_at DESC);
