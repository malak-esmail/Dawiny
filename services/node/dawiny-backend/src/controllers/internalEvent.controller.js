const notificationService = require('../services/notification.service');
const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');

const ingestInternalEvent = asyncHandler(async (req, res) => {
  const { notification, deduplicated } =
    await notificationService.ingestInternalEvent(req.body);
  return sendSuccess(
    res,
    { notification, deduplicated },
    deduplicated ? 200 : 201
  );
});

module.exports = {
  ingestInternalEvent,
};
