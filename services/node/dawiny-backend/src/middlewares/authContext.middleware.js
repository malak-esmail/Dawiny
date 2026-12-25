const ApiError = require('../utils/apiError');

const UUID_REGEX =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function isValidUuid(value) {
  return typeof value === 'string' && UUID_REGEX.test(value.trim());
}

/**
 * Resolves req.user from headers in header_dev mode until Identity.API JWT
 * verification middleware is wired in.
 */
function requireAuthContext(req, res, next) {
  const userId = req.header('x-user-id');
  if (!userId || !isValidUuid(userId)) {
    return next(
      ApiError.unauthorized(
        'Missing or invalid x-user-id header (must be a valid UUID).',
        'INVALID_AUTH_CONTEXT'
      )
    );
  }

  const role = (req.header('x-user-role') || 'patient').toLowerCase().trim();
  req.user = {
    id: userId.trim(),
    role,
  };
  return next();
}

module.exports = {
  requireAuthContext,
  isValidUuid,
};
