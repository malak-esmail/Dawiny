const dotenv = require('dotenv');

dotenv.config();

const toInt = (val, fallback) => {
  const parsed = parseInt(val, 10);
  return Number.isNaN(parsed) ? fallback : parsed;
};

const env = {
  nodeEnv: process.env.NODE_ENV || 'development',
  port: toInt(process.env.PORT, 4000),
  corsOrigin: process.env.CORS_ORIGIN || '*',
  databaseUrl:
    process.env.DATABASE_URL ||
    'postgresql://postgres:postgres@localhost:5432/dawiny_db',
  dbSsl: process.env.DB_SSL === 'true',
  dbPoolMax: toInt(process.env.DB_POOL_MAX, 10),
  internalApiKey: process.env.INTERNAL_API_KEY || 'dev_internal_api_key',
  aiExtractorMode: process.env.AI_EXTRACTOR_MODE || 'mock',
  aiExtractorUrl:
    process.env.AI_EXTRACTOR_URL ||
    'http://localhost:8000/api/v1/extract-prescription',
  aiExtractorApiKey: process.env.AI_EXTRACTOR_API_KEY || '',
  aiExtractorTimeoutMs: toInt(process.env.AI_EXTRACTOR_TIMEOUT_MS, 8000),
  aiDefaultModel: process.env.AI_DEFAULT_MODEL || 'gemini-3.8-flash',
  authMode: process.env.AUTH_MODE || 'header_dev',
  jwtSecret: process.env.JWT_SECRET || '',
  jwtIssuer: process.env.JWT_ISSUER || 'Dawiny.Identity',
  jwtAudience: process.env.JWT_AUDIENCE || 'Dawiny.Clients',

  
};

module.exports = env;
 