const path = require('path');
const dotenv = require('dotenv');

dotenv.config();

const parseIntWithDefault = (value, fallback) => {
  const parsed = Number.parseInt(value, 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
};

const env = {
  nodeEnv: process.env.NODE_ENV || 'development',
  port: parseIntWithDefault(process.env.PORT, 4000),
  corsOrigin: process.env.CORS_ORIGIN || '*',

  databaseUrl:
    process.env.DATABASE_URL || 'postgresql://postgres:postgres@localhost:5432/dawiny_db',
  dbSsl: String(process.env.DB_SSL || 'false').toLowerCase() === 'true',
  dbPoolMax: parseIntWithDefault(process.env.DB_POOL_MAX, 10),

  uploadStorageDir: path.resolve(
    process.cwd(),
    process.env.UPLOAD_STORAGE_DIR || './uploads/prescriptions'
  ),
  maxPrescriptionFileSizeMb: parseIntWithDefault(
    process.env.MAX_PRESCRIPTION_FILE_SIZE_MB,
    5
  ),
  allowedPrescriptionMimeTypes: (
    process.env.ALLOWED_PRESCRIPTION_MIME_TYPES ||
    'image/jpeg,image/png,image/webp,application/pdf'
  )
    .split(',')
    .map((m) => m.trim().toLowerCase())
    .filter(Boolean),

  aiExtractorMode: (process.env.AI_EXTRACTOR_MODE || 'mock').toLowerCase(),
  aiExtractorUrl: process.env.AI_EXTRACTOR_URL || 'http://localhost:8000/api/v1/extract-prescription',
  aiExtractorApiKey: process.env.AI_EXTRACTOR_API_KEY || '',
  aiExtractorTimeoutMs: parseIntWithDefault(process.env.AI_EXTRACTOR_TIMEOUT_MS, 8000),

  authMode: (process.env.AUTH_MODE || 'header_dev').toLowerCase(),
};

module.exports = env;
