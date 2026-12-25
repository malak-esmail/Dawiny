const { z } = require('zod');

const listNotificationsQuerySchema = z.object({
  status: z
    .enum(['pending', 'sent', 'failed', 'read', 'cancelled'])
    .optional(),
  patient_user_id: z.string().uuid().optional(),
  event_type: z.string().trim().max(60).optional(),
  limit: z.coerce.number().int().min(1).max(100).optional().default(20),
  offset: z.coerce.number().int().min(0).optional().default(0),
});

const notificationIdParamSchema = z.object({
  id: z.string().uuid(),
});

module.exports = {
  listNotificationsQuerySchema,
  notificationIdParamSchema,
};
