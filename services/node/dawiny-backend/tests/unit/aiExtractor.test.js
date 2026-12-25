const { describe, it } = require('node:test');
const assert = require('node:assert/strict');
const {
  normalizeExtractionPayload,
  normalizeConfidence,
  computeAggregateConfidence,
  extractPrescription,
} = require('../../src/services/aiExtractor.service');

describe('aiExtractor.service', () => {
  it('maps string confidence labels to numeric scores', () => {
    assert.equal(normalizeConfidence('high'), 0.92);
    assert.equal(normalizeConfidence('medium'), 0.72);
    assert.equal(normalizeConfidence('low'), 0.45);
    assert.equal(normalizeConfidence(0.87654), 0.8765);
    assert.equal(normalizeConfidence(1.5), 1);
    assert.equal(normalizeConfidence(-0.3), 0);
  });

  it('normalizes Rewan real OCR output cleanly', () => {
    const rewanSample = {
      medications: [
        {
          name: 'Vit C now',
          dose: '',
          frequency: '',
          duration: '',
          confidence: 'medium',
          raw_text: 'Vit C now',
        },
        {
          name: 'Starville cream',
          dose: '',
          frequency: '',
          duration: '',
          confidence: 'medium',
          raw_text: 'starville cream',
        },
      ],
      unreadable_parts: [],
    };

    const out = normalizeExtractionPayload(rewanSample);
    assert.equal(out.result.medications.length, 2);
    assert.equal(out.result.medications[0].name, 'Vit C now');
    assert.equal(out.result.medications[1].raw_text, 'starville cream');
    assert.deepEqual(out.result.unreadable_parts, []);
    assert.deepEqual(out.result.warnings, []);
    assert.equal(out.confidence, 0.72);
  });

  it('adds a warning automatically when unreadable_parts is non-empty', () => {
    const out = normalizeExtractionPayload({
      medications: [{ name: 'Paracetamol', confidence: 'high' }],
      unreadable_parts: ['bottom line'],
    });
    assert.equal(out.result.warnings.length, 1);
    assert.equal(out.confidence, 0.92);
  });

  it('computes aggregate confidence fallback when empty', () => {
    assert.equal(computeAggregateConfidence([]), 0.5);
  });

  it('returns mock extraction for sample_text', async () => {
    const extracted = await extractPrescription({
      inputStorageKey: 'prescriptions/test.webp',
      sampleText: 'Vit C now; Starville cream',
    });
    assert.equal(extracted.modelName, 'mock-extractor-v1');
    assert.equal(extracted.result.medications.length, 2);
    assert.equal(extracted.confidence, 0.72);
  });
});
