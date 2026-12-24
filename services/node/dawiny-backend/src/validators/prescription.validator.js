const { z } = require('zod');

const uuid = z.string().uuid('Must be a valid UUID');

const scanPrescriptionSchema = {
  body: z.object({
    patientUserId: uuid.optional(),
    doctorName: z.string().trim().max(150).optional(),
    issuedDate: z
      .string()
      .regex(/^\d{4}-\d{2}-\d{2}$/, 'issuedDate must be formatted as YYYY-MM-DD')
      .optional(),
    // Optional testing hint used only when AI_EXTRACTOR_MODE=mock
    mockScenario: z.enum(['normal', 'low_confidence', 'timeout', 'error']).optional(),
  }),
};

const getPrescriptionSchema = {
  params: z.object({
    id: uuid,
  }),
};

const confirmItemSchema = z.object({
  itemId: uuid,
  selectedCatalogId: uuid,
  medicineName: z.string().trim().min(1).max(150),
  strength: z.string().trim().max(80).optional().nullable(),
  dose: z.string().trim().min(1).max(100),
  frequencyHours: z.coerce.number().int().min(1).max(168),
  durationType: z.enum(['Days', 'Strips', 'Ongoing']).default('Days'),
  durationValue: z.coerce.number().int().min(1).max(365).optional().nullable(),
  firstDoseAt: z.string().datetime({ offset: true }).optional(),
  isSelected: z.boolean().default(true),
});

const confirmPrescriptionSchema = {
  params: z.object({
    id: uuid,
  }),
  body: z.object({
    doctorName: z.string().trim().max(150).optional().nullable(),
    issuedDate: z
      .string()
      .regex(/^\d{4}-\d{2}-\d{2}$/, 'issuedDate must be formatted as YYYY-MM-DD')
      .optional()
      .nullable(),
    items: z
      .array(confirmItemSchema)
      .min(1, 'At least one reviewed prescription item is required.'),
  }),
};

module.exports = {
  scanPrescriptionSchema,
  getPrescriptionSchema,
  confirmPrescriptionSchema,
};
