-- ============================================================================
-- Dawiny Backend Foundation — Seed Data (001_seed.sql)
-- Idempotent seed script using fixed UUIDs for predictable local testing
-- ============================================================================

-- ----------------------------------------------------------------------------
-- 1. Sample Users (2 Patients, 2 Caregivers)
-- ----------------------------------------------------------------------------
INSERT INTO users (id, full_name, email, phone_number, role, account_type, approval_status)
VALUES
    ('11111111-1111-4111-8111-111111111111', 'Ahmed Hassan',   'ahmed.patient@dawiny.local',  '+201001112233', 'Patient',   'Standard',       'Approved'),
    ('22222222-2222-4222-8222-222222222222', 'Fatma Mahmoud',  'fatma.patient@dawiny.local',  '+201004445566', 'Patient',   'ManagedPatient', 'Approved'),
    ('33333333-3333-4333-8333-333333333333', 'Mona Hassan',    'mona.caregiver@dawiny.local', '+201007778899', 'Caregiver', 'Standard',       'Approved'),
    ('44444444-4444-4444-8444-444444444444', 'Youssef Ali',    'youssef.caregiver@dawiny.local', '+201009990011', 'Caregiver', 'Standard',    'Approved')
ON CONFLICT (id) DO NOTHING;

-- ----------------------------------------------------------------------------
-- 2. Trusted Medicine Catalog Entries
-- ----------------------------------------------------------------------------
INSERT INTO products (id, external_drug_code, name, description, dosage, base_price, control_level, pills_per_pack)
VALUES
    ('aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001', 'EG-EDA-00101', 'Augmentin 1g',      'Amoxicillin / Clavulanic Acid antibiotic tablet', '1000 mg', 110.00, 'Rx',  14),
    ('aaaa0002-aaaa-4aaa-8aaa-aaaaaaaa0002', 'EG-EDA-00102', 'Augmentin 625mg',   'Amoxicillin / Clavulanic Acid antibiotic tablet', '625 mg',   85.00, 'Rx',  10),
    ('aaaa0003-aaaa-4aaa-8aaa-aaaaaaaa0003', 'EG-EDA-00201', 'Panadol Extra',     'Paracetamol 500mg + Caffeine 65mg analgesic',     '500 mg',   45.00, 'OTC', 24),
    ('aaaa0004-aaaa-4aaa-8aaa-aaaaaaaa0004', 'EG-EDA-00202', 'Panadol Advance',   'Paracetamol 500mg rapid-release analgesic',       '500 mg',   38.00, 'OTC', 24),
    ('aaaa0005-aaaa-4aaa-8aaa-aaaaaaaa0005', 'EG-EDA-00301', 'Concor 5mg',        'Bisoprolol fumarate beta-blocker',                '5 mg',     68.00, 'Rx',  30),
    ('aaaa0006-aaaa-4aaa-8aaa-aaaaaaaa0006', 'EG-EDA-00401', 'Glucophage 1000mg', 'Metformin HCl for blood glucose management',      '1000 mg',  52.00, 'Rx',  30)
ON CONFLICT (id) DO NOTHING;

-- ----------------------------------------------------------------------------
-- 3. Caregiver Links (1 Active, 1 Pending)
-- ----------------------------------------------------------------------------
INSERT INTO caregiver_links (
    id, patient_user_id, caregiver_user_id, relationship,
    permission_level, pairing_code, can_view_schedule, can_order,
    status, approved_at
)
VALUES
    (
        'bbbb0001-bbbb-4bbb-8bbb-bbbbbbbb0001',
        '11111111-1111-4111-8111-111111111111',
        '33333333-3333-4333-8333-333333333333',
        'Daughter',
        'FullManage',
        'DWNY-PAIR-1001',
        TRUE,
        TRUE,
        'Active',
        NOW() - INTERVAL '7 days'
    ),
    (
        'bbbb0002-bbbb-4bbb-8bbb-bbbbbbbb0002',
        '22222222-2222-4222-8222-222222222222',
        '44444444-4444-4444-8444-444444444444',
        'Son',
        'ViewOnly',
        'DWNY-PAIR-1002',
        TRUE,
        FALSE,
        'Pending',
        NULL
    )
ON CONFLICT (id) DO NOTHING;

-- ----------------------------------------------------------------------------
-- 4. Sample Prescription (needs_review state) & Items
-- ----------------------------------------------------------------------------
INSERT INTO prescriptions (
    id, user_id, uploaded_by_user_id, original_image_url, original_filename,
    mime_type, file_size_bytes, raw_ocr_text, doctor_name, issued_date, status
)
VALUES (
    'cccc0001-cccc-4ccc-8ccc-cccccccc0001',
    '11111111-1111-4111-8111-111111111111',
    '11111111-1111-4111-8111-111111111111',
    'uploads/prescriptions/sample-rx-001.jpg',
    'sample-rx-001.jpg',
    'image/jpeg',
    245120,
    'Rx: Augmentin 1g - 1 tab every 12 hours for 7 days. Panadol Extra PRN.',
    'Dr. Karim El-Sayed',
    CURRENT_DATE - INTERVAL '1 day',
    'needs_review'
)
ON CONFLICT (id) DO NOTHING;

INSERT INTO prescription_items (
    id, prescription_id, product_id, extracted_name, product_name_snapshot,
    strength, dose, frequency, frequency_hours, duration_text, duration_type,
    duration_value, candidates, uncertainty_flags, confidence_score, needs_review, is_confirmed
)
VALUES (
    'dddd0001-dddd-4ddd-8ddd-dddddddd0001',
    'cccc0001-cccc-4ccc-8ccc-cccccccc0001',
    'aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001',
    'Augmentin 1g',
    'Augmentin 1g',
    '1000 mg',
    '1 tablet',
    'Every 12 hours',
    12,
    '7 days',
    'Days',
    7,
    '[
        {"catalogId": "aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001", "name": "Augmentin 1g", "confidenceScore": 0.94},
        {"catalogId": "aaaa0002-aaaa-4aaa-8aaa-aaaaaaaa0002", "name": "Augmentin 625mg", "confidenceScore": 0.61}
    ]'::jsonb,
    '[]'::jsonb,
    0.940,
    TRUE,
    FALSE
)
ON CONFLICT (id) DO NOTHING;

-- ----------------------------------------------------------------------------
-- 5. Sample Medication Plan & Dose Log
-- ----------------------------------------------------------------------------
INSERT INTO medication_plans (
    id, user_id, prescription_id, product_id, medication_name, dosage,
    dose_instruction, frequency_hours, first_dose_at, duration_type,
    duration_value, start_date, calculated_end_date, is_confirmed_by_patient, status
)
VALUES (
    'eeee0001-eeee-4eee-8eee-eeeeeeee0001',
    '11111111-1111-4111-8111-111111111111',
    NULL,
    'aaaa0005-aaaa-4aaa-8aaa-aaaaaaaa0005',
    'Concor 5mg',
    '5 mg',
    '1 tablet once daily after breakfast',
    24,
    NOW() - INTERVAL '2 days',
    'Ongoing',
    NULL,
    NOW() - INTERVAL '2 days',
    NULL,
    TRUE,
    'Active'
)
ON CONFLICT (id) DO NOTHING;

INSERT INTO medication_dose_logs (
    id, medication_plan_id, logged_by_user_id, scheduled_at, next_reminder_at, snooze_count, status
)
VALUES (
    'ffff0001-ffff-4fff-8fff-ffffffff0001',
    'eeee0001-eeee-4eee-8eee-eeeeeeee0001',
    NULL,
    NOW() + INTERVAL '2 hours',
    NOW() + INTERVAL '2 hours',
    0,
    'Pending'
)
ON CONFLICT (id) DO NOTHING;

-- ----------------------------------------------------------------------------
-- 6. Sample Notifications
-- ----------------------------------------------------------------------------
INSERT INTO notifications (id, user_id, title, body, type, reference_id, is_read, read_at)
VALUES
    (
        '99990001-9999-4999-8999-999999990001',
        '11111111-1111-4111-8111-111111111111',
        'Upcoming Dose: Concor 5mg',
        'Reminder to take 1 tablet of Concor 5mg in 2 hours.',
        'MedReminder',
        'eeee0001-eeee-4eee-8eee-eeeeeeee0001',
        FALSE,
        NULL
    ),
    (
        '99990002-9999-4999-8999-999999990002',
        '11111111-1111-4111-8111-111111111111',
        'Prescription Ready for Review',
        'Your uploaded prescription scan is ready. Please verify each medicine before activating reminders.',
        'Rx',
        'cccc0001-cccc-4ccc-8ccc-cccccccc0001',
        FALSE,
        NULL
    ),
    (
        '99990003-9999-4999-8999-999999990003',
        '33333333-3333-4333-8333-333333333333',
        'Caregiver Access Approved',
        'You are now linked to Ahmed Hassan with FullManage permissions.',
        'Approval',
        'bbbb0001-bbbb-4bbb-8bbb-bbbbbbbb0001',
        TRUE,
        NOW() - INTERVAL '6 days'
    )
ON CONFLICT (id) DO NOTHING;
