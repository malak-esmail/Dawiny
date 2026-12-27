const env = require('../config/env');

const CONFIDENCE_MAP = {
  high: 0.92,
  medium: 0.72,
  low: 0.45,
};

function normalizeConfidence(value) {
  if (typeof value === 'number' && !Number.isNaN(value)) {
    return Math.min(1, Math.max(0, Number(value.toFixed(4))));
  }
  if (typeof value === 'string') {
    const key = value.toLowerCase().trim();
    if (CONFIDENCE_MAP[key] !== undefined) {
      return CONFIDENCE_MAP[key];
    }
    const parsed = Number(key);
    if (!Number.isNaN(parsed)) {
      return Math.min(1, Math.max(0, Number(parsed.toFixed(4))));
    }
  }
  return null;
}

function computeAggregateConfidence(medications = [], explicitConfidence = null) {
  if (explicitConfidence !== null && explicitConfidence !== undefined) {
    return normalizeConfidence(explicitConfidence);
  }
  const scores = medications
    .map((m) => normalizeConfidence(m.confidence))
    .filter((s) => s !== null);
  if (scores.length === 0) return 0.5;
  const avg = scores.reduce((sum, s) => sum + s, 0) / scores.length;
  return Number(avg.toFixed(4));
}

function normalizeExtractionPayload(raw) {
  const medications = Array.isArray(raw?.medications)
    ? raw.medications.map((item) => ({
        name: String(item?.name || '').trim(),
        strength: String(item?.strength || '').trim(),
        dose: String(item?.dose || '').trim(),
        frequency: String(item?.frequency || '').trim(),
        duration: String(item?.duration || '').trim(),
        instructions: String(item?.instructions || '').trim(),
        confidence: item?.confidence ?? 'medium',
        raw_text: String(item?.raw_text || item?.name || '').trim(),
      })).filter((m) => m.name.length > 0)
    : [];

  const unreadable_parts = Array.isArray(raw?.unreadable_parts)
    ? raw.unreadable_parts.map(String)
    : [];
  const warnings = Array.isArray(raw?.warnings)
    ? raw.warnings.map(String)
    : [];

  if (unreadable_parts.length > 0 && warnings.length === 0) {
    warnings.push('Some parts of the prescription could not be read clearly.');
  }

  return {
    result: {
      medications,
      unreadable_parts,
      warnings,
    },
    confidence: computeAggregateConfidence(medications, raw?.confidence ?? null),
  };
}

function buildMockExtraction(inputStorageKey, sampleText = '') {
  if (sampleText && sampleText.trim().length > 0) {
    const lines = sampleText
      .split(/\r?\n|;/)
      .map((l) => l.trim())
      .filter(Boolean);
    const medications = lines.map((line) => ({
      name: line.split(/\s+-\s+|\s+\d/)[0].trim() || line,
      strength: '',
      dose: '',
      frequency: '',
      duration: '',
      instructions: '',
      confidence: 'medium',
      raw_text: line,
    }));
    return {
      modelName: 'mock-extractor-v1',
      ...normalizeExtractionPayload({
        medications,
        unreadable_parts: [],
        warnings: [],
      }),
    };
  }

  return {
    modelName: 'mock-extractor-v1',
    ...normalizeExtractionPayload({
      medications: [
        {
          name: 'Paracetamol',
          strength: '500 mg',
          dose: '1 tablet',
          frequency: 'every 8 hours',
          duration: '5 days',
          instructions: 'After meals',
          confidence: 'high',
          raw_text: `Paracetamol 500 mg - 1 tab every 8 hours (${inputStorageKey})`,
        },
      ],
      unreadable_parts: [],
      warnings: [],
    }),
  };
}

async function extractPrescription({ inputStorageKey, sampleText = '' }) {
  if (env.aiExtractorMode === 'http') {
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), env.aiExtractorTimeoutMs);
    try {
      const response = await fetch(env.aiExtractorUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...(env.aiExtractorApiKey
            ? { Authorization: `Bearer ${env.aiExtractorApiKey}` }
            : {}),
        },
        body: JSON.stringify({
          input_storage_key: inputStorageKey,
        }),
        signal: controller.signal,
      });

      if (!response.ok) {
        const err = new Error(`AI OCR service returned HTTP ${response.status}`);
        err.code = 'AI_SERVICE_HTTP_ERROR';
        throw err;
      }

      const payload = await response.json();
      return {
        modelName: payload.model_name || env.aiDefaultModel,
        ...normalizeExtractionPayload(payload),
      };
    } catch (err) {
      if (err.name === 'AbortError') {
        const timeoutErr = new Error('AI OCR service request timed out.');
        timeoutErr.code = 'AI_SERVICE_TIMEOUT';
        throw timeoutErr;
      }
      throw err;
    } finally {
      clearTimeout(timeout);
    }
  }

  return buildMockExtraction(inputStorageKey, sampleText);
}

module.exports = {
  extractPrescription,
  normalizeExtractionPayload,
  normalizeConfidence,
  computeAggregateConfidence,
};
