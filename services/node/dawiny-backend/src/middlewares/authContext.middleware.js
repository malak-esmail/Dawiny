const jwt = require('jsonwebtoken');
const env = require('../config/env');
const ApiError = require('../utils/apiError');

const UUID_REGEX =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

const NAME_ID_CLAIM =
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';
const ROLE_CLAIM =
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
const NAME_CLAIM =
  'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name';

function isValidUuid(value) {
  return typeof value === 'string' && UUID_REGEX.test(value.trim());
}

function resolveFromHeaders(req, next) {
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

function resolveFromJwt(authHeader, req, next) {
  if (!env.jwtSecret) {
    return next(
      ApiError.unauthorized(
        'JWT verification is not configured (missing JWT_SECRET).',
        'JWT_NOT_CONFIGURED'
      )
    );
  }

  if (!authHeader || !authHeader.startsWith('Bearer ')) {
    return next(
      ApiError.unauthorized(
        'Missing or malformed Authorization Bearer token.',
        'MISSING_BEARER_TOKEN'
      )
    );
  }

  const token = authHeader.slice(7).trim();
  let payload;
  try {
    payload = jwt.verify(token, env.jwtSecret, {
      algorithms: ['HS256'],
      issuer: env.jwtIssuer,
      audience: env.jwtAudience,
    });
  } catch (err) {
    const code =
      err.name === 'TokenExpiredError' ? 'TOKEN_EXPIRED' : 'INVALID_TOKEN';
    return next(ApiError.unauthorized('Invalid or expired JWT token.', code));
  }

  const userId = payload.sub || payload[NAME_ID_CLAIM];
  if (!userId || !isValidUuid(userId)) {
    return next(
      ApiError.unauthorized(
        'JWT token is missing a valid UUID user identifier.',
        'INVALID_TOKEN_CLAIMS'
      )
    );
  }

  const rawRole = payload.role || payload[ROLE_CLAIM] || 'patient';
  req.user = {
    id: userId.trim(),
    role: String(rawRole).toLowerCase().trim(),
    email: payload.email || null,
    name: payload[NAME_CLAIM] || null,
  };
  return next();
}

function requireAuthContext(req, res, next) {
  const mode = env.authMode;
  const authHeader = req.header('authorization');

  if (mode === 'jwt') {
    return resolveFromJwt(authHeader, req, next);
  }

  if (mode === 'jwt_with_dev_fallback') {
    if (authHeader) {
      return resolveFromJwt(authHeader, req, next);
    }
    return resolveFromHeaders(req, next);
  }

  return resolveFromHeaders(req, next);
}

module.exports = {
  requireAuthContext,
  isValidUuid,
};
