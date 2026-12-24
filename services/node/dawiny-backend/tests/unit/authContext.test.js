const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const {
  requireAuthContext,
  UUID_REGEX,
} = require('../../src/middlewares/authContext.middleware');

const makeMockReq = (headers = {}) => ({
  header(name) {
    return headers[name.toLowerCase()];
  },
});

describe('Unit: authContext middleware', () => {
  it('UUID_REGEX accepts valid UUIDs and rejects invalid values', () => {
    assert.equal(UUID_REGEX.test('11111111-1111-4111-8111-111111111111'), true);
    assert.equal(UUID_REGEX.test('not-a-uuid'), false);
    assert.equal(UUID_REGEX.test(''), false);
  });

  it('rejects requests missing x-user-id with 401 MISSING_AUTH_CONTEXT', () => {
    const req = makeMockReq({});
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });

    assert.ok(capturedErr);
    assert.equal(capturedErr.statusCode, 401);
    assert.equal(capturedErr.code, 'MISSING_AUTH_CONTEXT');
  });

  it('rejects malformed x-user-id with 400 INVALID_USER_ID', () => {
    const req = makeMockReq({ 'x-user-id': 'abc-123' });
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });

    assert.ok(capturedErr);
    assert.equal(capturedErr.statusCode, 400);
    assert.equal(capturedErr.code, 'INVALID_USER_ID');
  });

  it('sets req.auth and calls next() when x-user-id is valid', () => {
    const userId = '11111111-1111-4111-8111-111111111111';
    const req = makeMockReq({ 'x-user-id': userId, 'x-user-role': 'Patient' });
    let calledWithErr = null;

    requireAuthContext(req, {}, (err) => {
      calledWithErr = err || null;
    });

    assert.equal(calledWithErr, null);
    assert.deepEqual(req.auth, { userId, role: 'Patient' });
  });
});
