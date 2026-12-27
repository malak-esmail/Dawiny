-- ============================================================================
-- Dawiny AI & Notification Integration Database (Node.js)
-- Migration: 001_ai_notifications_schema.sql
-- Dialect:   PostgreSQL 14+ (Neon / Render / Local)
-- Spec:      AI_Notifications_DB_Design.docx (Final Locked Schema)
-- Tables:    ai_jobs, ai_job_attempts, notifications, notification_devices
-- Note:      patient_user_id, recipient_user_id, user_id, prescription_id,
--            and related_entity_id are UUID cross-service references to
--            Identity / Laravel Core (no cross-DB foreign keys).
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- Trigger helper for automatic updated_at timestamps
CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- ----------------------------------------------------------------------------
-- 1. ai_jobs
-- One prescription OCR processing job per uploaded image.
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ai_jobs (
    id                 UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    patient_user_id    UUID NOT NULL,
    prescription_id    UUID NULL,
    status             VARCHAR(24) NOT NULL DEFAULT 'pending',
    input_storage_key  TEXT NOT NULL,
    result             JSONB NULL,
    confidence         NUMERIC(5, 4) NULL,
    failure_code       VARCHAR(60) NULL,
    failure_reason     TEXT NULL,
    max_attempts       SMALLINT NOT NULL DEFAULT 5,
    attempt_count      SMALLINT NOT NULL DEFAULT 0,
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    started_at         TIMESTAMPTZ NULL,
    completed_at       TIMESTAMPTZ NULL,
    updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT chk_ai_jobs_status
        CHECK (status IN ('pending', 'processing', 'review_required', 'confirmed', 'failed', 'cancelled')),
    CONSTRAINT chk_ai_jobs_confidence
        CHECK (confidence IS NULL OR (confidence >= 0 AND confidence <= 1)),
    CONSTRAINT chk_ai_jobs_max_attempts
        CHECK (max_attempts BETWEEN 1 AND 5),
    CONSTRAINT chk_ai_jobs_attempt_count
        CHECK (attempt_count >= 0 AND attempt_count <= max_attempts)
);

CREATE INDEX IF NOT EXISTS idx_ai_jobs_patient_created
    ON ai_jobs (patient_user_id, created_at DESC);

CREATE INDEX IF NOT EXISTS idx_ai_jobs_active_queue
    ON ai_jobs (status, created_at)
    WHERE status IN ('pending', 'processing');

-- ----------------------------------------------------------------------------
-- 2. ai_job_attempts
-- Tracks each execution attempt (1..5) for an AI job.
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS ai_job_attempts (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    job_id          UUID NOT NULL REFERENCES ai_jobs(id) ON DELETE CASCADE,
    attempt_number  SMALLINT NOT NULL,
    status          VARCHAR(16) NOT NULL,
    model_name      VARCHAR(100) NULL,
    error_code      VARCHAR(60) NULL,
    error_message   TEXT NULL,
    started_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    completed_at    TIMESTAMPTZ NULL,

    CONSTRAINT chk_ai_job_attempts_number
        CHECK (attempt_number BETWEEN 1 AND 5),
    CONSTRAINT chk_ai_job_attempts_status
        CHECK (status IN ('started', 'succeeded', 'failed')),
    CONSTRAINT uq_ai_job_attempt_number
        UNIQUE (job_id, attempt_number)
);

CREATE INDEX IF NOT EXISTS idx_ai_job_attempts_job_number
    ON ai_job_attempts (job_id, attempt_number);

-- ----------------------------------------------------------------------------
-- 3. notifications
-- One logical notification per recipient (idempotent per source_event_id + recipient).
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS notifications (
    id                   UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    recipient_user_id    UUID NOT NULL,
    patient_user_id      UUID NULL,
    source_event_id      UUID NULL,
    event_type           VARCHAR(60) NOT NULL,
    channel              VARCHAR(16) NOT NULL DEFAULT 'both',
    title                VARCHAR(160) NOT NULL,
    body                 TEXT NOT NULL,
    related_entity_type  VARCHAR(40) NULL,
    related_entity_id    UUID NULL,
    status               VARCHAR(20) NOT NULL DEFAULT 'pending',
    send_attempt_count   SMALLINT NOT NULL DEFAULT 0,
    last_error_code      VARCHAR(60) NULL,
    scheduled_at         TIMESTAMPTZ NULL,
    sent_at              TIMESTAMPTZ NULL,
    read_at              TIMESTAMPTZ NULL,
    created_at           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at           TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT chk_notifications_channel
        CHECK (channel IN ('in_app', 'push', 'both')),
    CONSTRAINT chk_notifications_status
        CHECK (status IN ('pending', 'sent', 'failed', 'read', 'cancelled')),
    CONSTRAINT chk_notifications_send_attempts
        CHECK (send_attempt_count >= 0),
    CONSTRAINT uq_notifications_event_recipient
        UNIQUE (source_event_id, recipient_user_id)
);

CREATE INDEX IF NOT EXISTS idx_notifications_recipient_created
    ON notifications (recipient_user_id, created_at DESC);

CREATE INDEX IF NOT EXISTS idx_notifications_recipient_status_created
    ON notifications (recipient_user_id, status, created_at DESC);

CREATE INDEX IF NOT EXISTS idx_notifications_pending_schedule
    ON notifications (status, scheduled_at)
    WHERE status = 'pending';

CREATE INDEX IF NOT EXISTS idx_notifications_related_entity
    ON notifications (related_entity_type, related_entity_id);

-- ----------------------------------------------------------------------------
-- 4. notification_devices
-- Stores FCM push registration tokens per user device.
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS notification_devices (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id       UUID NOT NULL,
    platform      VARCHAR(12) NOT NULL,
    device_token  TEXT NOT NULL,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,
    last_seen_at  TIMESTAMPTZ NULL,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT chk_notification_devices_platform
        CHECK (platform IN ('android', 'ios', 'web')),
    CONSTRAINT uq_notification_devices_token
        UNIQUE (device_token)
);

CREATE INDEX IF NOT EXISTS idx_notification_devices_active_user
    ON notification_devices (user_id)
    WHERE is_active = TRUE;

-- ----------------------------------------------------------------------------
-- Attach updated_at triggers
-- ----------------------------------------------------------------------------
DO $$
DECLARE
    tbl TEXT;
BEGIN
    FOREACH tbl IN ARRAY ARRAY['ai_jobs', 'notifications', 'notification_devices'] LOOP
        EXECUTE format(
            'DROP TRIGGER IF EXISTS trg_%I_updated_at ON %I; CREATE TRIGGER trg_%I_updated_at BEFORE UPDATE ON %I FOR EACH ROW EXECUTE FUNCTION set_updated_at();',
            tbl, tbl, tbl, tbl
        );
    END LOOP;
END $$;
