const ApiError = require('../utils/apiError');

function validate(schema, source = 'body') {
  return function validateMiddleware(req, res, next) {
    const result = schema.safeParse(req[source]);
    if (!result.success) {
      const details = result.error.issues.map((issue) => ({
        path: issue.path.join('.'),
        message: issue.message,
      }));
      return next(
        ApiError.badRequest('Validation failed.', details, 'VALIDATION_ERROR')
      );
    }
    req[source] = result.data;
    return next();
  };
}

module.exports = validate;
