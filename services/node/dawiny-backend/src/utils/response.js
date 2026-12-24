const sendSuccess = (res, { statusCode = 200, message = 'OK', data = null, meta = null } = {}) => {
  const payload = {
    success: true,
    message,
    data,
  };
  if (meta !== null) {
    payload.meta = meta;
  }
  return res.status(statusCode).json(payload);
};

const sendError = (res, { statusCode = 500, code = 'INTERNAL_ERROR', message = 'Internal server error', details = null } = {}) => {
  const error = { code, message };
  if (details !== null && details !== undefined) {
    error.details = details;
  }
  return res.status(statusCode).json({
    success: false,
    error,
  });
};

module.exports = {
  sendSuccess,
  sendError,
};
