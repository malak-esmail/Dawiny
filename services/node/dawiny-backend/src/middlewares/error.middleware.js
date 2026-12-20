const env = require('../config/env');
const { sendError } = require('../utils/response');

const notFoundHandler = (req, res) => {
  return sendError(res, {
    statusCode: 404,
    code: 'NOT_FOUND',
    message: `Route ${req.method} ${req.originalUrl} not found.`,
  });
};

// eslint-disable-next-line no-unused-vars
const errorHandler = (err, req, res, next) => {
  // Operational AppError
  if (err.isOperational) {
    return sendError(res, {
      statusCode: err.statusCode,
      code: err.code,
      message: err.message,
      details: err.details,
    });
  }

  // PostgreSQL error mappings
  if (err.code === '23505') {
    return sendError(res, {
      statusCode: 409,
      code: 'CONFLICT',
      message: 'A record with the same unique value already exists.',
      details: env.nodeEnv === 'development' ? err.detail : undefined,
    });
  }

  if (err.code === '23503') {
    return sendError(res, {
      statusCode: 400,
      code: 'FOREIGN_KEY_VIOLATION',
      message: 'Referenced record does not exist.',
      details: env.nodeEnv === 'development' ? err.detail : undefined,
    });
  }

  if (err.code === '22P02') {
    return sendError(res, {
      statusCode: 400,
      code: 'INVALID_INPUT_SYNTAX',
      message: 'Invalid identifier or field format.',
    });
  }

  // Malformed JSON body
  if (err instanceof SyntaxError && err.status === 400 && 'body' in err) {
    return sendError(res, {
      statusCode: 400,
      code: 'INVALID_JSON',
      message: 'Malformed JSON payload.',
    });
  }

  console.error('[error]', err);

  return sendError(res, {
    statusCode: 500,
    code: 'INTERNAL_ERROR',
    message: 'An unexpected server error occurred.',
    details: env.nodeEnv === 'development' ? err.message : undefined,
  });
};

module.exports = {
  notFoundHandler,
  errorHandler,
};
