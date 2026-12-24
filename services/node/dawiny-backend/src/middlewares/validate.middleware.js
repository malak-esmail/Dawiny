const AppError = require('../utils/apiError');

const validate = (schemas = {}) => (req, res, next) => {
  const details = [];

  ['params', 'query', 'body'].forEach((part) => {
    if (!schemas[part]) return;
    const parsed = schemas[part].safeParse(req[part]);
    if (!parsed.success) {
      parsed.error.issues.forEach((issue) => {
        details.push({
          location: part,
          field: issue.path.join('.'),
          message: issue.message,
        });
      });
    } else {
      req[part] = parsed.data;
    }
  });

  if (details.length > 0) {
    return next(
      new AppError(400, 'VALIDATION_ERROR', 'Request validation failed.', details)
    );
  }

  return next();
};

module.exports = validate;
