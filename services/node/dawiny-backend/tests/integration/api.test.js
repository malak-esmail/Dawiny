const { describe, it, before, after, beforeEach } = require('node:test');
const assert = require('node:assert/strict');
const http = require('node:http');

process.env.NODE_ENV = 'test';

const db = require('../../src/config/db');
const app = require('../../src/app');

const PATIENT_1 = '11111111-1111-4111-8111-111111111111';
const PATIENT_2 = '22222222-2222-4222-8222-222222222222';
const CAREGIVER_PENDING = '44444444-4444-4444-8444-444444444444';
const MISSING_NOTIFICATION = '99999999-9999-4999-8999-999999999999';

describe('Integration: Dawiny Express API', () => {
  let server;
  let baseUrl;
  let originalQuery;
  let originalPoolQuery;

  before(async () => {
    originalQuery = db.query;
    originalPoolQuery = db.pool.query;

    server = http.createServer(app);
    await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
    const { port } = server.address();
    baseUrl = `http://127.0.0.1:${port}`;
  });

  beforeEach(() => {
    // Default safe stub so tests never require a live database in CI
    db.query = async () => ({ rows: [], rowCount: 0 });
    db.pool.query = async (sql) => {
      if (String(sql).includes('SELECT NOW()')) {
        return { rows: [{ server_time: '2026-12-20T12:00:00.000Z' }] };
      }
      return { rows: [], rowCount: 0 };
    };
  });

  after(async () => {
    db.query = originalQuery;
    db.pool.query = originalPoolQuery;
    await new Promise((resolve) => server.close(resolve));
  });

  it('GET /api/health returns 200 OK with dbConnected=true', async () => {
    const res = await fetch(`${baseUrl}/api/health`);
    const body = await res.json();

    assert.equal(res.status, 200);
    assert.equal(body.success, true);
    assert.equal(body.data.status, 'ok');
    assert.equal(body.data.dbConnected, true);
  });

  it('GET /api/notifications returns 401 when x-user-id header is missing', async () => {
    const res = await fetch(`${baseUrl}/api/notifications`);
    const body = await res.json();

    assert.equal(res.status, 401);
    assert.equal(body.success, false);
    assert.equal(body.error.code, 'MISSING_AUTH_CONTEXT');
  });

  it('GET /api/notifications returns 400 when x-user-id is not a valid UUID', async () => {
    const res = await fetch(`${baseUrl}/api/notifications`, {
      headers: { 'x-user-id': 'bad-uuid' },
    });
    const body = await res.json();

    assert.equal(res.status, 400);
    assert.equal(body.error.code, 'INVALID_USER_ID');
  });

  it('GET /api/notifications returns 403 for a pending caregiver without Active link', async () => {
    db.query = async () => ({ rows: [], rowCount: 0 });

    const res = await fetch(`${baseUrl}/api/notifications?userId=${PATIENT_2}`, {
      headers: { 'x-user-id': CAREGIVER_PENDING },
    });
    const body = await res.json();

    assert.equal(res.status, 403);
    assert.equal(body.success, false);
    assert.equal(body.error.code, 'FORBIDDEN');
  });

  it('POST /api/caregivers/links returns 400 when linking a user to themselves', async () => {
    const res = await fetch(`${baseUrl}/api/caregivers/links`, {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        'x-user-id': PATIENT_1,
      },
      body: JSON.stringify({
        patientUserId: PATIENT_1,
        caregiverUserId: PATIENT_1,
        relationship: 'Self',
      }),
    });
    const body = await res.json();

    assert.equal(res.status, 400);
    assert.equal(body.success, false);
  });

  it('PATCH /api/notifications/:id/read returns 404 when notification does not exist', async () => {
    db.query = async () => ({ rows: [], rowCount: 0 });

    const res = await fetch(
      `${baseUrl}/api/notifications/${MISSING_NOTIFICATION}/read`,
      {
        method: 'PATCH',
        headers: { 'x-user-id': PATIENT_1 },
      }
    );
    const body = await res.json();

    assert.equal(res.status, 404);
    assert.equal(body.error.code, 'NOTIFICATION_NOT_FOUND');
  });

  it('GET /api/does-not-exist returns 404 JSON error', async () => {
    const res = await fetch(`${baseUrl}/api/does-not-exist`);
    const body = await res.json();

    assert.equal(res.status, 404);
    assert.equal(body.success, false);
  });
});
