-- ============================================================================
-- Dawiny Backend Foundation (Weeks 1-2)
-- Migration: 001_initial_schema.sql
-- Dialect:   PostgreSQL 14+
-- Aligns with Dawiny_Updated.drawio.xml (v2 relational schema)
-- Note: Cross-service references (users, products, medication_plans) are kept
--       in a single PostgreSQL schema here for Weeks 1-3 local integration,
--       and can be split cleanly into service databases later.
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ----------------------------------------------------------------------------
-- Enums
-- ----------------------------------------------------------------------------
DO $$ BEGIN
    CREATE TYPE user_role AS ENUM ('Patient', 'PharmacyBranch', 'Admin', 'Caregiver');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE account_type AS ENUM ('Standard', 'ManagedPatient');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE approval_status AS ENUM ('Pending', 'Approved', 'Rejected');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE caregiver_permission_level AS ENUM ('ViewOnly', 'FullManage');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE caregiver_link_status AS ENUM ('Pending', 'Active', 'Revoked');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE medicine_control_level AS ENUM ('OTC', 'Rx', 'ScheduleOne');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE prescription_status AS ENUM ('uploaded', 'processing', 'needs_review', 'confirmed', 'failed');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE duration_type AS ENUM ('Days', 'Strips', 'Ongoing');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE medication_plan_status AS ENUM ('Active', 'Completed', 'Stopped');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE dose_log_status AS ENUM ('Pending', 'Snoozed', 'Taken', 'Skipped');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

DO $$ BEGIN
    CREATE TYPE notification_type AS ENUM ('Order', 'Approval', 'MedReminder', 'Rx', 'MissedDose', 'System');
EXCEPTION WHEN duplicate_object THEN NULL; END $$;

-- ----------------------------------------------------------------------------
-- Trigger helper for automatic updated_at timestamps
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- ----------------------------------------------------------------------------
-- 1. Minimal Users Reference (Identity Service v2 mirror)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS users (
    id                UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    full_name         VARCHAR(150) NOT NULL,
    email             VARCHAR(256) NOT NULL UNIQUE,
    phone_number      VARCHAR(20) UNIQUE,
    role              user_role NOT NULL DEFAULT 'Patient',
    account_type      account_type NOT NULL DEFAULT 'Standard',
    approval_status   approval_status NOT NULL DEFAULT 'Approved',
    is_active         BOOLEAN NOT NULL DEFAULT TRUE,
    is_deleted        BOOLEAN NOT NULL DEFAULT FALSE,
    created_at        TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at        TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- ----------------------------------------------------------------------------
-- 2. Trusted Medicine Catalog Reference (Catalog Service v2 mirror)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS products (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    external_drug_code  VARCHAR(100) UNIQUE,
    name                VARCHAR(150) NOT NULL,
    description         VARCHAR(500),
    dosage              VARCHAR(50),
    base_price          NUMERIC(18, 2) NOT NULL DEFAULT 0.00,
    control_level       medicine_control_level NOT NULL DEFAULT 'OTC',
    pills_per_pack      INTEGER,
    is_active           BOOLEAN NOT NULL DEFAULT TRUE,
    is_deleted          BOOLEAN NOT NULL DEFAULT FALSE,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_products_name_lower ON products (LOWER(name));

-- ----------------------------------------------------------------------------
-- 3. CaregiverLinks (Identity Service v2)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS caregiver_links (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    patient_user_id     UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    caregiver_user_id   UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    relationship        VARCHAR(50) NOT NULL,
    permission_level    caregiver_permission_level NOT NULL DEFAULT 'ViewOnly',
    pairing_code        VARCHAR(20) UNIQUE,
    can_view_schedule   BOOLEAN NOT NULL DEFAULT TRUE,
    can_order           BOOLEAN NOT NULL DEFAULT FALSE,
    status              caregiver_link_status NOT NULL DEFAULT 'Pending',
    approved_at         TIMESTAMPTZ,
    revoked_at          TIMESTAMPTZ,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_caregiver_not_self CHECK (patient_user_id <> caregiver_user_id),
    CONSTRAINT uq_patient_caregiver UNIQUE (patient_user_id, caregiver_user_id)
);

CREATE INDEX IF NOT EXISTS idx_caregiver_links_caregiver ON caregiver_links (caregiver_user_id, status);
CREATE INDEX IF NOT EXISTS idx_caregiver_links_patient ON caregiver_links (patient_user_id, status);

-- ----------------------------------------------------------------------------
-- 4. Prescriptions & PrescriptionItems (Prescription & AI Service v2)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS prescriptions (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id               UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    uploaded_by_user_id   UUID REFERENCES users(id) ON DELETE SET NULL,
    original_image_url    VARCHAR(500) NOT NULL,
    cropped_image_url     VARCHAR(500),
    original_filename     VARCHAR(255) NOT NULL,
    mime_type             VARCHAR(100) NOT NULL,
    file_size_bytes       INTEGER NOT NULL CHECK (file_size_bytes > 0),
    raw_ocr_text          TEXT,
    doctor_name           VARCHAR(150),
    issued_date           DATE,
    status                prescription_status NOT NULL DEFAULT 'uploaded',
    failure_reason        TEXT,
    confirmed_at          TIMESTAMPTZ,
    created_at            TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_prescriptions_user_status ON prescriptions (user_id, status);

CREATE TABLE IF NOT EXISTS prescription_items (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    prescription_id       UUID NOT NULL REFERENCES prescriptions(id) ON DELETE CASCADE,
    product_id            UUID REFERENCES products(id) ON DELETE SET NULL,
    extracted_name        VARCHAR(150) NOT NULL,
    product_name_snapshot VARCHAR(150),
    strength              VARCHAR(80),
    dose                  VARCHAR(100),
    frequency             VARCHAR(100),
    frequency_hours       INTEGER CHECK (frequency_hours IS NULL OR frequency_hours > 0),
    duration_text         VARCHAR(100),
    duration_type         duration_type,
    duration_value        INTEGER CHECK (duration_value IS NULL OR duration_value > 0),
    candidates            JSONB NOT NULL DEFAULT '[]'::jsonb,
    uncertainty_flags     JSONB NOT NULL DEFAULT '[]'::jsonb,
    confidence_score      NUMERIC(4, 3) CHECK (confidence_score IS NULL OR (confidence_score >= 0 AND confidence_score <= 1)),
    needs_review          BOOLEAN NOT NULL DEFAULT TRUE,
    is_confirmed          BOOLEAN NOT NULL DEFAULT FALSE,
    is_selected           BOOLEAN NOT NULL DEFAULT TRUE,
    created_at            TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at            TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_prescription_items_rx ON prescription_items (prescription_id);

-- ----------------------------------------------------------------------------
-- 5. Minimal MedicationPlans & MedicationDoseLogs (Schedule & Tracker v2)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS medication_plans (
    id                        UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id                   UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    prescription_id           UUID REFERENCES prescriptions(id) ON DELETE SET NULL,
    product_id                UUID REFERENCES products(id) ON DELETE SET NULL,
    medication_name           VARCHAR(150) NOT NULL,
    dosage                    VARCHAR(80),
    dose_instruction          VARCHAR(100),
    frequency_hours           INTEGER NOT NULL CHECK (frequency_hours > 0),
    first_dose_at             TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    duration_type             duration_type NOT NULL DEFAULT 'Days',
    duration_value            INTEGER CHECK (duration_value IS NULL OR duration_value > 0),
    start_date                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    calculated_end_date       TIMESTAMPTZ,
    is_confirmed_by_patient   BOOLEAN NOT NULL DEFAULT TRUE,
    snooze_interval_minutes   INTEGER NOT NULL DEFAULT 5 CHECK (snooze_interval_minutes > 0),
    status                    medication_plan_status NOT NULL DEFAULT 'Active',
    created_at                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at                TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_medication_plans_user_status ON medication_plans (user_id, status);
CREATE INDEX IF NOT EXISTS idx_medication_plans_prescription ON medication_plans (prescription_id);

CREATE TABLE IF NOT EXISTS medication_dose_logs (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    medication_plan_id  UUID NOT NULL REFERENCES medication_plans(id) ON DELETE CASCADE,
    logged_by_user_id   UUID REFERENCES users(id) ON DELETE SET NULL,
    scheduled_at        TIMESTAMPTZ NOT NULL,
    next_reminder_at    TIMESTAMPTZ NOT NULL,
    snooze_count        INTEGER NOT NULL DEFAULT 0 CHECK (snooze_count >= 0),
    status              dose_log_status NOT NULL DEFAULT 'Pending',
    taken_at            TIMESTAMPTZ,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_dose_logs_plan_scheduled ON medication_dose_logs (medication_plan_id, scheduled_at);

-- ----------------------------------------------------------------------------
-- 6. Notifications (Notification & Orchestration Service v2)
-- ----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS notifications (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id       UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    title         VARCHAR(150) NOT NULL,
    body          TEXT NOT NULL,
    type          notification_type NOT NULL,
    reference_id  UUID,
    is_read       BOOLEAN NOT NULL DEFAULT FALSE,
    read_at       TIMESTAMPTZ,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_notifications_user_unread ON notifications (user_id, is_read, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_notifications_user_type ON notifications (user_id, type);

-- ----------------------------------------------------------------------------
-- Attach updated_at triggers
-- ----------------------------------------------------------------------------
DO $$
DECLARE
    tbl TEXT;
BEGIN
    FOREACH tbl IN ARRAY ARRAY[
        'users',
        'products',
        'caregiver_links',
        'prescriptions',
        'prescription_items',
        'medication_plans',
        'medication_dose_logs',
        'notifications'
    ] LOOP
        EXECUTE format(
            'DROP TRIGGER IF EXISTS trg_%I_updated_at ON %I; CREATE TRIGGER trg_%I_updated_at BEFORE UPDATE ON %I FOR EACH ROW EXECUTE FUNCTION set_updated_at();',
            tbl, tbl, tbl, tbl
        );
    END LOOP;
END $$;
