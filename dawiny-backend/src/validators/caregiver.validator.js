const { z } = require('zod');

const uuid = z.string().uuid('Must be a valid UUID');

const createLinkSchema = {
  body: z
    .object({
      patientUserId: uuid,
      caregiverUserId: uuid,
      relationship: z.string().trim().min(2).max(50),
      permissionLevel: z.enum(['ViewOnly', 'FullManage']).default('ViewOnly'),
      canViewSchedule: z.boolean().optional(),
      canOrder: z.boolean().optional(),
      pairingCode: z.string().trim().min(4).max(20).optional(),
    })
    .refine((data) => data.patientUserId !== data.caregiverUserId, {
      message: 'A user cannot link to themselves as a caregiver.',
      path: ['caregiverUserId'],
    }),
};

const listPatientsSchema = {
  params: z.object({
    caregiverId: uuid,
  }),
  query: z.object({
    status: z.enum(['Pending', 'Active', 'Revoked']).optional(),
  }),
};

const updateLinkSchema = {
  params: z.object({
    linkId: uuid,
  }),
  body: z
    .object({
      status: z.enum(['Active', 'Revoked']).optional(),
      permissionLevel: z.enum(['ViewOnly', 'FullManage']).optional(),
      canViewSchedule: z.boolean().optional(),
      canOrder: z.boolean().optional(),
    })
    .refine((data) => Object.keys(data).length > 0, {
      message: 'Provide at least one field to update.',
    }),
};

module.exports = {
  createLinkSchema,
  listPatientsSchema,
  updateLinkSchema,
};
