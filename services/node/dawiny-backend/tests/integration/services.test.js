const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const { createAiJobService } = require('../../src/services/aiJob.service');
const { createDeviceService } = require('../../src/services/device.service');
const {
  createNotificationService,
} = require('../../src/services/notification.service');

const PATIENT_ID = '11111111-1111-4111-8111-111111111111';
const OTHER_ID = '22222222-2222-4222-8222-222222222222';
const CAREGIVER_ID = '33333333-3333-4333-8333-333333333333';

function createStubAiDb() {
  const jobs = new Map();
  const attempts = [];
  let jobCounter = 1;
  let attemptCounter = 1;

  return {
    async query(sql, params = []) {
      if (sql.startsWith('INSERT INTO ai_jobs')) {
        const id = `aaaa100${jobCounter++}-aaaa-4aaa-8aaa-aaaaaaaa1001`;
        const row = {
          id,
          patient_user_id: params[0],
          prescription_id: params[1],
          status: 'processing',
          input_storage_key: params[2],
          max_attempts: params[3],
          attempt_count: 1,
          result: null,
          confidence: null,
          failure_code: null,
          failure_reason: null,
        };
        jobs.set(id, row);
        return { rows: [row], rowCount: 1 };
      }
      if (sql.startsWith('INSERT INTO ai_job_attempts')) {
        const row = {
          id: `bbbb100${attemptCounter++}-bbbb-4bbb-8bbb-bbbbbbbb1001`,
          job_id: params[0],
          attempt_number: 1,
          status: 'started',
          model_name: null,
        };
        attempts.push(row);
        return { rows: [row], rowCount: 1 };
      }
      if (sql.startsWith('UPDATE ai_job_attempts')) {
        const attempt = attempts.find((a) => a.id === params[0]);
        if (sql.includes("status = 'succeeded'")) {
          attempt.status = 'succeeded';
          attempt.model_name = params[1];
        } else {
          attempt.status = 'failed';
          attempt.error_code = params[1];
          attempt.error_message = params[2];
        }
        return { rows: [attempt], rowCount: 1 };
      }
      if (sql.startsWith('UPDATE ai_jobs')) {
        const job = jobs.get(params[0]);
        if (sql.includes("status = 'review_required'")) {
          job.status = 'review_required';
          job.result = JSON.parse(params[1]);
          job.confidence = params[2];
        } else if (sql.includes("status = 'failed'")) {
          job.status = 'failed';
          job.failure_code = params[1];
          job.failure_reason = params[2];
        } else if (sql.includes("status = 'confirmed'")) {
          job.status = 'confirmed';
          job.prescription_id = params[1] || job.prescription_id;
          job.result = JSON.parse(params[2]);
        }
        return { rows: [{ ...job }], rowCount: 1 };
      }
      if (sql.startsWith('SELECT * FROM ai_jobs WHERE id = $1')) {
        const job = jobs.get(params[0]);
        return { rows: job ? [{ ...job }] : [], rowCount: job ? 1 : 0 };
      }
      if (sql.startsWith('SELECT * FROM ai_job_attempts')) {
        const rows = attempts.filter((a) => a.job_id === params[0]);
        return { rows, rowCount: rows.length };
      }
      throw new Error(`Unexpected SQL in stub AI DB: ${sql}`);
    },
  };
}

describe('aiJob.service integration (stub DB)', () => {
  it('creates job, records attempt 1, transitions to review_required, and confirms', async () => {
    const db = createStubAiDb();
    const extractor = {
      async extractPrescription() {
        return {
          modelName: 'gemini-3.8-flash',
          result: {
            medications: [{ name: 'Paracetamol', dose: '1 tab', confidence: 'high' }],
            unreadable_parts: [],
            warnings: [],
          },
          confidence: 0.92,
        };
      },
    };
    const service = createAiJobService({ db, extractor });

    const created = await service.createAiJob(PATIENT_ID, {
      input_storage_key: 'prescriptions/rx_01.webp',
    });
    assert.equal(created.status, 'review_required');
    assert.equal(created.confidence, 0.92);
    assert.equal(created.attempts.length, 1);
    assert.equal(created.attempts[0].status, 'succeeded');

    await assert.rejects(
      () => service.getAiJobById(created.id, OTHER_ID, 'patient'),
      (err) => err.statusCode === 403
    );

    const confirmed = await service.confirmAiJob(created.id, PATIENT_ID, 'patient', {
      medications: [{ name: 'Paracetamol', dose: '1 tab' }],
    });
    assert.equal(confirmed.status, 'confirmed');

    await assert.rejects(
      () =>
        service.confirmAiJob(created.id, PATIENT_ID, 'patient', {
          medications: [{ name: 'Paracetamol' }],
        }),
      (err) => err.statusCode === 409
    );
  });

  it('marks job and attempt failed when extractor throws', async () => {
    const db = createStubAiDb();
    const extractor = {
      async extractPrescription() {
        const err = new Error('OCR timeout');
        err.code = 'AI_SERVICE_TIMEOUT';
        throw err;
      },
    };
    const service = createAiJobService({ db, extractor });
    const created = await service.createAiJob(PATIENT_ID, {
      input_storage_key: 'prescriptions/rx_fail.webp',
    });
    assert.equal(created.status, 'failed');
    assert.equal(created.failure_code, 'AI_SERVICE_TIMEOUT');
    assert.equal(created.attempts[0].status, 'failed');
  });
});

describe('device.service integration (stub DB)', () => {
  it('registers, enforces ownership, and soft-deactivates a device', async () => {
    const devices = new Map();
    const db = {
      async query(sql, params = []) {
        if (sql.startsWith('INSERT INTO notification_devices')) {
          const row = {
            id: 'cccc1001-cccc-4ccc-8ccc-cccccccc1001',
            user_id: params[0],
            platform: params[1],
            device_token: params[2],
            is_active: true,
          };
          devices.set(row.id, row);
          return { rows: [row], rowCount: 1 };
        }
        if (sql.startsWith('SELECT * FROM notification_devices')) {
          const row = devices.get(params[0]);
          return { rows: row ? [{ ...row }] : [], rowCount: row ? 1 : 0 };
        }
        if (sql.startsWith('UPDATE notification_devices')) {
          const row = devices.get(params[0]);
          row.is_active = false;
          return { rows: [{ ...row }], rowCount: 1 };
        }
        throw new Error(`Unexpected SQL: ${sql}`);
      },
    };

    const service = createDeviceService({ db });
    const reg = await service.registerDevice(PATIENT_ID, {
      platform: 'android',
      device_token: 'fcm_token_xyz_1234',
    });
    assert.equal(reg.is_active, true);

    await assert.rejects(
      () => service.deactivateDevice(reg.id, OTHER_ID, 'patient'),
      (err) => err.statusCode === 403
    );

    const deactivated = await service.deactivateDevice(reg.id, PATIENT_ID, 'patient');
    assert.equal(deactivated.is_active, false);
  });
});

describe('notification.service integration (stub DB)', () => {
  it('ingests internal events idempotently and marks notifications read', async () => {
    const rows = [];
    const db = {
      async query(sql, params = []) {
        if (sql.startsWith('INSERT INTO notifications')) {
          const duplicate = rows.find(
            (r) =>
              r.source_event_id === params[2] && r.recipient_user_id === params[0]
          );
          if (duplicate) return { rows: [], rowCount: 0 };
          const row = {
            id: `9999000${rows.length + 1}-9999-4999-8999-999999990001`,
            recipient_user_id: params[0],
            patient_user_id: params[1],
            source_event_id: params[2],
            event_type: params[3],
            channel: params[4],
            title: params[5],
            body: params[6],
            related_entity_type: params[7],
            related_entity_id: params[8],
            status: 'pending',
            read_at: null,
          };
          rows.push(row);
          return { rows: [{ ...row }], rowCount: 1 };
        }
        if (sql.includes('WHERE source_event_id = $1 AND recipient_user_id = $2')) {
          const found = rows.find(
            (r) =>
              r.source_event_id === params[0] && r.recipient_user_id === params[1]
          );
          return { rows: found ? [{ ...found }] : [], rowCount: found ? 1 : 0 };
        }
        if (sql.startsWith('SELECT * FROM notifications WHERE id = $1')) {
          const found = rows.find((r) => r.id === params[0]);
          return { rows: found ? [{ ...found }] : [], rowCount: found ? 1 : 0 };
        }
        if (sql.startsWith('UPDATE notifications')) {
          const found = rows.find((r) => r.id === params[0]);
          found.status = 'read';
          found.read_at = new Date().toISOString();
          return { rows: [{ ...found }], rowCount: 1 };
        }
        if (sql.startsWith('SELECT COUNT(*)')) {
          return { rows: [{ total: rows.length }], rowCount: 1 };
        }
        if (sql.includes('FROM notifications')) {
          return { rows: rows.filter((r) => r.recipient_user_id === params[0]), rowCount: rows.length };
        }
        throw new Error(`Unexpected SQL: ${sql}`);
      },
    };

    const service = createNotificationService({ db });
    const eventPayload = {
      source_event_id: 'eeee0002-eeee-4eee-8eee-eeeeeeee0002',
      event_type: 'missed_dose_alert',
      recipient_user_id: CAREGIVER_ID,
      patient_user_id: PATIENT_ID,
      channel: 'both',
      title: 'Medication Alert',
      body: 'A scheduled dose needs attention.',
    };

    const first = await service.ingestInternalEvent(eventPayload);
    assert.equal(first.deduplicated, false);
    assert.equal(first.notification.status, 'pending');

    const second = await service.ingestInternalEvent(eventPayload);
    assert.equal(second.deduplicated, true);
    assert.equal(second.notification.id, first.notification.id);

    const list = await service.listNotifications(CAREGIVER_ID, { limit: 20, offset: 0 });
    assert.equal(list.items.length, 1);
    assert.equal(list.meta.total, 1);

    const read = await service.markNotificationRead(
      first.notification.id,
      CAREGIVER_ID,
      'caregiver'
    );
    assert.equal(read.status, 'read');
    assert.ok(read.read_at);
  });
});
