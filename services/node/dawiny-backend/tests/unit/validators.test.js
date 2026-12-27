const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const {
  createAiJobSchema,
  confirmAiJobSchema,
} = require('../../src/validators/aiJob.validator');
const { registerDeviceSchema } = require('../../src/validators/device.validator');
const {
  listNotificationsQuerySchema,
} = require('../../src/validators/notification.validator');
const {
  internalEventSchema,
} = require('../../src/validators/internalEvent.validator');

describe('Zod validators', () => {
  it('accepts valid createAiJob payload and defaults max_attempts to 5', () => {
    const parsed = createAiJobSchema.parse({
      input_storage_key: 'prescriptions/rx_001.webp',
    });
    assert.equal(parsed.max_attempts, 5);
  });

  it('rejects max_attempts greater than 5', () => {
    const result = createAiJobSchema.safeParse({
      input_storage_key: 'prescriptions/rx_001.webp',
      max_attempts: 6,
    });
    assert.equal(result.success, false);
  });

  it('requires at least one medication on confirmAiJob', () => {
    const result = confirmAiJobSchema.safeParse({ medications: [] });
    assert.equal(result.success, false);
  });

  it('validates supported device platforms', () => {
    assert.equal(
      registerDeviceSchema.safeParse({
        platform: 'android',
        device_token: 'fcm_token_123456',
      }).success,
      true
    );
    assert.equal(
      registerDeviceSchema.safeParse({
        platform: 'desktop',
        device_token: 'fcm_token_123456',
      }).success,
      false
    );
  });

  it('coerces notification pagination query params', () => {
    const parsed = listNotificationsQuerySchema.parse({
      limit: '10',
      offset: '20',
      status: 'sent',
    });
    assert.equal(parsed.limit, 10);
    assert.equal(parsed.offset, 20);
    assert.equal(parsed.status, 'sent');
  });

  it('validates internal event ingestion payload', () => {
    const result = internalEventSchema.safeParse({
      source_event_id: 'eeee0002-eeee-4eee-8eee-eeeeeeee0002',
      event_type: 'order_status_update',
      recipient_user_id: '11111111-1111-4111-8111-111111111111',
      title: 'Order Update',
      body: 'Your order is ready.',
    });
    assert.equal(result.success, true);
    assert.equal(result.data.channel, 'both');
  });
});
