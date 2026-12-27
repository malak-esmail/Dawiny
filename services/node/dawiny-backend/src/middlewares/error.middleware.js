const ApiError = require('../utils/apiError');
const { sendError } = require('../utils/response');

function notFoundHandler(req, res, next) {
  next(ApiError.notFound(`Route not found: ${req.method} ${req.originalUrl}`));
}

// eslint-disable-next-line no-unused-vars
function errorHandler(err, req, res, next) {
  if (err && err.code === '22P02') {
    return sendError(
      res,
      ApiError.badRequest('Invalid UUID or input format.', null, 'INVALID_INPUT')
    );
  }
  if (err && err.code === '23505') {
    return sendError(
      res,
      ApiError.conflict('Duplicate record already exists.', 'DUPLICATE_RECORD')
    );
  }
  if (err && err.code === '23514') {
    return sendError(
      res,
      ApiError.badRequest('Database constraint violation.', null, 'CHECK_VIOLATION')
    );
  }

  if (err instanceof ApiError) {
    return sendError(res, err);
  }

  console.error('[error]', err);
  return sendError(res, {
    statusCode: 500,
    code: 'INTERNAL_SERVER_ERROR',
    message: 'An unexpected server error occurred.',
  });
}

module.exports = {
  notFoundHandler,
  errorHandler,
};
