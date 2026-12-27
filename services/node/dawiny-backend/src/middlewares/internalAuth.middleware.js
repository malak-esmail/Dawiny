const env = require('../config/env');
const ApiError = require('../utils/apiError');

/**
 * Protects /internal/* service-to-service endpoints (Core / Pharmacy -> Node.js)
 * using the shared x-internal-api-key header.
 */
function requireInternalApiKey(req, res, next) {
  const providedKey = req.header('x-internal-api-key');
  if (!providedKey || providedKey !== env.internalApiKey) {
    return next(
      ApiError.unauthorized(
        'Missing or invalid x-internal-api-key header.',
        'INVALID_INTERNAL_API_KEY'
      )
    );
  }
  return next();
}

module.exports = {
  requireInternalApiKey,
};
