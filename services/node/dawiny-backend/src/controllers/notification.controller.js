const notificationService = require('../services/notification.service');
const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');

const listNotifications = asyncHandler(async (req, res) => {
  const { items, meta } = await notificationService.listNotifications(
    req.user.id,
    req.query
  );
  return sendSuccess(res, items, 200, meta);
});

const markNotificationRead = asyncHandler(async (req, res) => {
  const notification = await notificationService.markNotificationRead(
    req.params.id,
    req.user.id,
    req.user.role
  );
  return sendSuccess(res, notification, 200);
});

module.exports = {
  listNotifications,
  markNotificationRead,
};
