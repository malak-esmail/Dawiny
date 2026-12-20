const AppError = require('../utils/apiError');

const UUID_REGEX =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

/**
 * Extracts caller identity into `req.auth`.
 *
 * Weeks 1-3 local/dev mode (`AUTH_MODE=header_dev`):
 * Reads `x-user-id` (UUID) and optional `x-user-role` header.
 * When central JWT Auth (F28) is ready from the Identity Service (.NET / Laravel),
 * replace the body of this middleware with JWT verification populating the same `req.auth` shape.
 */
const requireAuthContext = (req, res, next) => {
  const userId = req.header('x-user-id');
  const role = req.header('x-user-role') || null;

  if (!userId) {
    return next(
      new AppError(
        401,
        'MISSING_AUTH_CONTEXT',
        'Authentication required. Provide the x-user-id header (UUID) in dev mode.'
      )
    );
  }

  if (!UUID_REGEX.test(userId)) {
    return next(
      new AppError(400, 'INVALID_USER_ID', 'Header x-user-id must be a valid UUID.')
    );
  }

  req.auth = {
    userId,
    role,
  };

  return next();
};

module.exports = {
  requireAuthContext,
  UUID_REGEX,
};
