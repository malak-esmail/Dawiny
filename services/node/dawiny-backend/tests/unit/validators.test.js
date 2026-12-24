const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const {
  createLinkSchema,
  updateLinkSchema,
} = require('../../src/validators/caregiver.validator');
const {
  createNotificationSchema,
} = require('../../src/validators/notification.validator');
const {
  scanPrescriptionSchema,
  confirmPrescriptionSchema,
} = require('../../src/validators/prescription.validator');

const PATIENT_ID = '11111111-1111-4111-8111-111111111111';
const CAREGIVER_ID = '33333333-3333-4333-8333-333333333333';
const ITEM_ID = 'dddd0001-dddd-4ddd-8ddd-dddddddd0001';
const CATALOG_ID = 'aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001';

describe('Unit: Zod request validators', () => {
  it('caregiver createLinkSchema rejects linking a user to themselves', () => {
    const result = createLinkSchema.body.safeParse({
      patientUserId: PATIENT_ID,
      caregiverUserId: PATIENT_ID,
      relationship: 'Self',
    });
    assert.equal(result.success, false);
  });

  it('caregiver createLinkSchema accepts valid patient-caregiver link', () => {
    const result = createLinkSchema.body.safeParse({
      patientUserId: PATIENT_ID,
      caregiverUserId: CAREGIVER_ID,
      relationship: 'Daughter',
      permissionLevel: 'FullManage',
    });
    assert.equal(result.success, true);
  });

  it('caregiver updateLinkSchema rejects an empty body', () => {
    const result = updateLinkSchema.body.safeParse({});
    assert.equal(result.success, false);
  });

  it('notification createNotificationSchema rejects unsupported notification type', () => {
    const result = createNotificationSchema.body.safeParse({
      userId: PATIENT_ID,
      title: 'Test alert',
      body: 'Body content',
      type: 'InvalidType',
    });
    assert.equal(result.success, false);
  });

  it('prescription scanPrescriptionSchema enforces YYYY-MM-DD issuedDate format', () => {
    assert.equal(
      scanPrescriptionSchema.body.safeParse({ issuedDate: '20-12-2026' }).success,
      false
    );
    assert.equal(
      scanPrescriptionSchema.body.safeParse({ issuedDate: '2026-12-20' }).success,
      true
    );
  });

  it('prescription confirmPrescriptionSchema requires at least one item', () => {
    const empty = confirmPrescriptionSchema.body.safeParse({ items: [] });
    assert.equal(empty.success, false);

    const valid = confirmPrescriptionSchema.body.safeParse({
      items: [
        {
          itemId: ITEM_ID,
          selectedCatalogId: CATALOG_ID,
          medicineName: 'Augmentin 1g',
          dose: '1 tablet',
          frequencyHours: 12,
        },
      ],
    });
    assert.equal(valid.success, true);
  });
});
