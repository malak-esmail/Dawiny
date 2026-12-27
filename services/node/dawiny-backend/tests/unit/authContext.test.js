const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const {
  requireAuthContext,
  isValidUuid,
} = require('../../src/middlewares/authContext.middleware');

function mockReq(headers = {}) {
  const lower = Object.fromEntries(
    Object.entries(headers).map(([k, v]) => [k.toLowerCase(), v])
  );
  return {
    header(name) {
      return lower[name.toLowerCase()];
    },
  };
}

describe('authContext.middleware', () => {
  it('validates UUID v4 strings accurately', () => {
    assert.equal(isValidUuid('11111111-1111-4111-8111-111111111111'), true);
    assert.equal(isValidUuid('not-a-uuid'), false);
    assert.equal(isValidUuid(''), false);
    assert.equal(isValidUuid(null), false);
  });

  it('rejects missing x-user-id header with 401', () => {
    const req = mockReq();
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });
    assert.ok(capturedErr);
    assert.equal(capturedErr.statusCode, 401);
    assert.equal(capturedErr.code, 'INVALID_AUTH_CONTEXT');
  });

  it('rejects invalid x-user-id header with 401', () => {
    const req = mockReq({ 'x-user-id': 'abc-123' });
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });
    assert.ok(capturedErr);
    assert.equal(capturedErr.statusCode, 401);
  });

  it('attaches req.user with default role patient', () => {
    const id = '11111111-1111-4111-8111-111111111111';
    const req = mockReq({ 'x-user-id': id });
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });
    assert.equal(capturedErr, undefined);
    assert.deepEqual(req.user, { id, role: 'patient' });
  });

  it('lowercases and trims explicit x-user-role header', () => {
    const id = '33333333-3333-4333-8333-333333333333';
    const req = mockReq({ 'x-user-id': id, 'x-user-role': ' Caregiver ' });
    let capturedErr = null;
    requireAuthContext(req, {}, (err) => {
      capturedErr = err;
    });
    assert.equal(capturedErr, undefined);
    assert.deepEqual(req.user, { id, role: 'caregiver' });
  });
});
