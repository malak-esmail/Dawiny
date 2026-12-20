const fs = require('fs');
const env = require('../config/env');
const db = require('../config/db');
const AppError = require('../utils/apiError');

/**
 * Helper to fetch trusted medicine catalog entries for deterministic mock matching.
 * Never invents catalog IDs — pulls real rows from the `products` table when present.
 */
const fetchCatalogMatches = async (rawName, limit = 3) => {
  const token = String(rawName || '').trim().split(/\s+/)[0];
  if (!token) return [];

  const result = await db.query(
    `
    SELECT id, name, dosage
    FROM products
    WHERE is_deleted = FALSE
      AND is_active = TRUE
      AND LOWER(name) LIKE LOWER($1)
    ORDER BY name ASC
    LIMIT $2
    `,
    [`%${token}%`, limit]
  );

  return result.rows;
};

/**
 * Deterministic mock extractor used when `AI_EXTRACTOR_MODE=mock`.
 * Returns the exact contract expected from the Python/OCR teammate service.
 *
 * Trigger scenarios via:
 * - Form field `mockScenario`: "normal" | "low_confidence" | "timeout" | "error"
 * - Or filename containing "blur", "low", "timeout", or "fail"
 */
const runMockExtractor = async ({ originalFilename, scenarioHint }) => {
  const lowerName = String(originalFilename || '').toLowerCase();
  const scenario =
    scenarioHint ||
    (lowerName.includes('timeout')
      ? 'timeout'
      : lowerName.includes('fail') || lowerName.includes('error')
      ? 'error'
      : lowerName.includes('blur') || lowerName.includes('low')
      ? 'low_confidence'
      : 'normal');

  if (scenario === 'timeout') {
    const err = new AppError(
      504,
      'AI_TIMEOUT',
      `AI prescription extraction timed out after ${env.aiExtractorTimeoutMs}ms.`
    );
    err.isTimeout = true;
    throw err;
  }

  if (scenario === 'error') {
    throw new AppError(
      502,
      'AI_EXTRACTION_ERROR',
      'AI OCR service returned an unreadable response while parsing the prescription.'
    );
  }

  const augmentinMatches = await fetchCatalogMatches('Augmentin', 2);
  const panadolMatches = await fetchCatalogMatches('Panadol', 2);
  const concorMatches = await fetchCatalogMatches('Concor', 2);

  if (scenario === 'low_confidence') {
    return {
      rawOcrText: 'Rx: Augm??t?n ... 1 tab ?? hrs ... Pan??ol? PRN (blurry handwriting)',
      doctorName: null,
      issuedDate: null,
      items: [
        {
          medicine: 'Augmntn',
          strength: null,
          dose: '1 tablet',
          frequency: null,
          duration: null,
          candidates: augmentinMatches.map((m, idx) => ({
            catalogId: m.id,
            name: m.name,
            confidenceScore: idx === 0 ? 0.48 : 0.41,
          })),
          uncertaintyFlags: [
            'blurry_text',
            'low_confidence_match',
            'missing_strength',
            'missing_frequency',
            'missing_duration',
          ],
        },
        {
          medicine: 'Panad?',
          strength: null,
          dose: null,
          frequency: 'As needed',
          duration: null,
          candidates: panadolMatches.map((m, idx) => ({
            catalogId: m.id,
            name: m.name,
            confidenceScore: idx === 0 ? 0.52 : 0.44,
          })),
          uncertaintyFlags: [
            'blurry_text',
            'low_confidence_match',
            'missing_dose',
            'missing_strength',
            'missing_duration',
          ],
        },
      ],
    };
  }

  // Normal clear prescription scenario
  return {
    rawOcrText:
      'Rx: Augmentin 1g - 1 tablet every 12 hours for 7 days. Concor 5mg - 1 tablet once daily after breakfast.',
    doctorName: 'Dr. Tarek Mansour',
    issuedDate: new Date().toISOString().slice(0, 10),
    items: [
      {
        medicine: 'Augmentin 1g',
        strength: '1000 mg',
        dose: '1 tablet',
        frequency: 'Every 12 hours',
        duration: '7 days',
        candidates: augmentinMatches.map((m, idx) => ({
          catalogId: m.id,
          name: m.name,
          confidenceScore: idx === 0 ? 0.94 : 0.62,
        })),
        uncertaintyFlags: [],
      },
      {
        medicine: 'Concor 5mg',
        strength: '5 mg',
        dose: '1 tablet',
        frequency: 'Once daily',
        duration: 'Ongoing',
        candidates: concorMatches.map((m) => ({
          catalogId: m.id,
          name: m.name,
          confidenceScore: 0.91,
        })),
        uncertaintyFlags: ['confirm_ongoing_duration'],
      },
    ],
  };
};

/**
 * HTTP adapter for plugging in the AI teammate's Python/OCR microservice.
 * Uses native Node 18+ `fetch` + `AbortController` timeout.
 */
const runHttpExtractor = async ({ filePath, originalFilename, mimeType }) => {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), env.aiExtractorTimeoutMs);

  try {
    const fileBuffer = await fs.promises.readFile(filePath);
    const formData = new FormData();
    const blob = new Blob([fileBuffer], { type: mimeType });
    formData.append('image', blob, originalFilename);

    const headers = {};
    if (env.aiExtractorApiKey) {
      headers['x-api-key'] = env.aiExtractorApiKey;
    }

    const response = await fetch(env.aiExtractorUrl, {
      method: 'POST',
      headers,
      body: formData,
      signal: controller.signal,
    });

    if (!response.ok) {
      const errorText = await response.text().catch(() => '');
      throw new AppError(
        502,
        'AI_SERVICE_HTTP_ERROR',
        `AI extraction service returned HTTP ${response.status}.`,
        errorText ? { upstream: errorText.slice(0, 300) } : null
      );
    }

    const payload = await response.json();
    if (!payload || !Array.isArray(payload.items)) {
      throw new AppError(
        502,
        'AI_INVALID_CONTRACT',
        'AI extraction service response did not match the expected contract (missing items array).'
      );
    }

    return {
      rawOcrText: payload.rawOcrText || null,
      doctorName: payload.doctorName || null,
      issuedDate: payload.issuedDate || null,
      items: payload.items.map((item) => ({
        medicine: String(item.medicine || '').trim() || 'Unknown medicine',
        strength: item.strength ?? null,
        dose: item.dose ?? null,
        frequency: item.frequency ?? null,
        duration: item.duration ?? null,
        candidates: Array.isArray(item.candidates)
          ? item.candidates.map((c) => ({
              catalogId: c.catalogId ?? null,
              name: String(c.name || ''),
              confidenceScore:
                typeof c.confidenceScore === 'number' ? c.confidenceScore : null,
            }))
          : [],
        uncertaintyFlags: Array.isArray(item.uncertaintyFlags)
          ? item.uncertaintyFlags.map(String)
          : [],
      })),
    };
  } catch (err) {
    if (err.name === 'AbortError') {
      const timeoutErr = new AppError(
        504,
        'AI_TIMEOUT',
        `AI prescription extraction timed out after ${env.aiExtractorTimeoutMs}ms.`
      );
      timeoutErr.isTimeout = true;
      throw timeoutErr;
    }
    if (err.isOperational) throw err;
    throw new AppError(
      502,
      'AI_SERVICE_UNREACHABLE',
      `Could not reach AI extraction service: ${err.message}`
    );
  } finally {
    clearTimeout(timeoutId);
  }
};

/**
 * Public extraction entrypoint.
 * Always returns the normalized extraction contract:
 * {
 *   rawOcrText,
 *   doctorName,
 *   issuedDate,
 *   items: [
 *     {
 *       medicine,
 *       strength,
 *       dose,
 *       frequency,
 *       duration,
 *       candidates: [{ catalogId, name, confidenceScore }],
 *       uncertaintyFlags: []
 *     }
 *   ]
 * }
 */
const extractPrescription = async ({
  filePath,
  originalFilename,
  mimeType,
  mockScenario,
}) => {
  if (env.aiExtractorMode === 'http') {
    return runHttpExtractor({ filePath, originalFilename, mimeType });
  }
  return runMockExtractor({ originalFilename, scenarioHint: mockScenario });
};

module.exports = {
  extractPrescription,
};
