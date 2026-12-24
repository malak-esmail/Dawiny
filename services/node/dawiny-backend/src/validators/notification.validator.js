const { z } = require('zod');

const uuid = z.string().uuid('Must be a valid UUID');

const notificationTypes = [
  'Order',
  'Approval',
  'MedReminder',
  'Rx',
  'MissedDose',
  'System',
];

const listNotificationsSchema = {
  query: z.object({
    userId: uuid.optional(),
    unread: z
      .enum(['true', 'false'])
      .transform((v) => v === 'true')
      .optional(),
    type: z.enum(notificationTypes).optional(),
    limit: z.coerce.number().int().min(1).max(100).default(25),
    offset: z.coerce.number().int().min(0).default(0),
  }),
};

const createNotificationSchema = {
  body: z.object({
    userId: uuid,
    title: z.string().trim().min(2).max(150),
    body: z.string().trim().min(2).max(1000),
    type: z.enum(notificationTypes),
    referenceId: uuid.optional().nullable(),
  }),
};

const markReadSchema = {
  params: z.object({
    id: uuid,
  }),
};

module.exports = {
  listNotificationsSchema,
  createNotificationSchema,
  markReadSchema,
};
