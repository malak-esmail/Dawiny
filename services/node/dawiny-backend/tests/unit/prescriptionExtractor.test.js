const { describe, it, beforeEach, afterEach } = require('node:test');
const assert = require('node:assert/strict');
const db = require('../../src/config/db');
const env = require('../../src/config/env');
const {
  extractPrescription,
} = require('../../src/services/prescriptionExtractor.service');

describe('Unit: prescriptionExtractor service (mock mode)', () => {
  let originalQuery;
  let originalMode;

  beforeEach(() => {
    originalQuery = db.query;
    originalMode = env.aiExtractorMode;
    env.aiExtractorMode = 'mock';
    db.query = async () => ({
      rows: [
        {
          id: 'aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001',
          name: 'Augmentin 1g',
          dosage: '1000 mg',
        },
      ],
    });
  });

  afterEach(() => {
    db.query = originalQuery;
    env.aiExtractorMode = originalMode;
  });

  it('normal scenario returns structured items contract', async () => {
    const result = await extractPrescription({
      originalFilename: 'clear_rx.jpg',
      mockScenario: 'normal',
    });

    assert.equal(typeof result.rawOcrText, 'string');
    assert.equal(Array.isArray(result.items), true);
    assert.ok(result.items.length >= 1);
    assert.equal(result.items[0].medicine, 'Augmentin 1g');
    assert.equal(result.items[0].candidates[0].confidenceScore, 0.94);
  });

  it('low_confidence scenario includes blurry_text and low_confidence_match flags', async () => {
    const result = await extractPrescription({
      originalFilename: 'blurry.webp',
      mockScenario: 'low_confidence',
    });

    assert.ok(result.items[0].uncertaintyFlags.includes('blurry_text'));
    assert.ok(result.items[0].uncertaintyFlags.includes('low_confidence_match'));
  });

  it('timeout scenario throws 504 AI_TIMEOUT', async () => {
    await assert.rejects(
      () =>
        extractPrescription({
          originalFilename: 'rx.jpg',
          mockScenario: 'timeout',
        }),
      (err) => err.statusCode === 504 && err.code === 'AI_TIMEOUT' && err.isTimeout === true
    );
  });

  it('error scenario throws 502 AI_EXTRACTION_ERROR', async () => {
    await assert.rejects(
      () =>
        extractPrescription({
          originalFilename: 'rx.jpg',
          mockScenario: 'error',
        }),
      (err) => err.statusCode === 502 && err.code === 'AI_EXTRACTION_ERROR'
    );
  });
});
