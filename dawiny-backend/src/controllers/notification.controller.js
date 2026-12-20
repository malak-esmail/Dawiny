const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');
const notificationService = require('../services/notification.service');

const listNotifications = asyncHandler(async (req, res) => {
  const { items, meta } = await notificationService.listNotifications(
    req.auth.userId,
    req.query
  );
  return sendSuccess(res, {
    message: 'Notifications retrieved.',
    data: items,
    meta,
  });
});

const createNotification = asyncHandler(async (req, res) => {
  const notification = await notificationService.createNotification(
    req.auth.userId,
    req.body
  );
  return sendSuccess(res, {
    statusCode: 201,
    message: 'Notification created.',
    data: notification,
  });
});

const markAsRead = asyncHandler(async (req, res) => {
  const updated = await notificationService.markAsRead(
    req.auth.userId,
    req.params.id
  );
  return sendSuccess(res, {
    message: 'Notification marked as read.',
    data: updated,
  });
});

module.exports = {
  listNotifications,
  createNotification,
  markAsRead,
};
