const { z } = require('zod');

const internalEventSchema = z.object({
  source_event_id: z.string().uuid(),
  event_type: z.string().trim().min(2).max(60),
  recipient_user_id: z.string().uuid(),
  patient_user_id: z.string().uuid().nullable().optional(),
  channel: z.enum(['in_app', 'push', 'both']).optional().default('both'),
  title: z.string().trim().min(1).max(160),
  body: z.string().trim().min(1).max(2000),
  related_entity_type: z.string().trim().max(40).nullable().optional(),
  related_entity_id: z.string().uuid().nullable().optional(),
  scheduled_at: z.string().datetime({ offset: true }).nullable().optional(),
});

module.exports = {
  internalEventSchema,
};
