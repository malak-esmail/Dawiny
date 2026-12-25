-- ============================================================================
-- Dawiny AI & Notification Integration Database — Seed Data (Idempotent)
-- Uses deterministic UUIDs matching local dev & Postman collection variables.
-- ============================================================================

INSERT INTO ai_jobs (
    id,
    patient_user_id,
    prescription_id,
    status,
    input_storage_key,
    result,
    confidence,
    max_attempts,
    attempt_count,
    started_at,
    completed_at
) VALUES (
    'aaaa1001-aaaa-4aaa-8aaa-aaaaaaaa1001',
    '11111111-1111-4111-8111-111111111111',
    NULL,
    'review_required',
    'prescriptions/sample_rx_001.webp',
    '{
      "medications": [
        {
          "name": "Paracetamol",
          "strength": "500 mg",
          "dose": "1 tablet",
          "frequency": "every 8 hours",
          "duration": "5 days",
          "instructions": "After meals",
          "confidence": "high",
          "raw_text": "Paracetamol 500 mg - 1 tab every 8 hours"
        }
      ],
      "unreadable_parts": [],
      "warnings": []
    }'::jsonb,
    0.9200,
    5,
    1,
    NOW() - INTERVAL '2 minutes',
    NOW() - INTERVAL '1 minute'
) ON CONFLICT (id) DO NOTHING;

INSERT INTO ai_job_attempts (
    id,
    job_id,
    attempt_number,
    status,
    model_name,
    started_at,
    completed_at
) VALUES (
    'bbbb1001-bbbb-4bbb-8bbb-bbbbbbbb1001',
    'aaaa1001-aaaa-4aaa-8aaa-aaaaaaaa1001',
    1,
    'succeeded',
    'mock-extractor-v1',
    NOW() - INTERVAL '2 minutes',
    NOW() - INTERVAL '1 minute'
) ON CONFLICT (job_id, attempt_number) DO NOTHING;

INSERT INTO notifications (
    id,
    recipient_user_id,
    patient_user_id,
    source_event_id,
    event_type,
    channel,
    title,
    body,
    related_entity_type,
    related_entity_id,
    status,
    sent_at
) VALUES (
    '99990001-9999-4999-8999-999999990001',
    '33333333-3333-4333-8333-333333333333',
    '11111111-1111-4111-8111-111111111111',
    'eeee0001-eeee-4eee-8eee-eeeeeeee0001',
    'missed_dose_alert',
    'both',
    'Medication Alert',
    'A scheduled dose needs attention. Open the app to view details.',
    'dose_log',
    'dddd0001-dddd-4ddd-8ddd-dddddddd0001',
    'sent',
    NOW() - INTERVAL '10 minutes'
) ON CONFLICT (source_event_id, recipient_user_id) DO NOTHING;

INSERT INTO notification_devices (
    id,
    user_id,
    platform,
    device_token,
    is_active,
    last_seen_at
) VALUES (
    'cccc1001-cccc-4ccc-8ccc-cccccccc1001',
    '11111111-1111-4111-8111-111111111111',
    'android',
    'fcm_demo_token_patient_1_replace_in_prod',
    TRUE,
    NOW()
) ON CONFLICT (device_token) DO NOTHING;
