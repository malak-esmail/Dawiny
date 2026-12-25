const { z } = require('zod');

const uuidSchema = z.string().uuid();

const createAiJobSchema = z.object({
  patient_user_id: uuidSchema.optional(),
  prescription_id: uuidSchema.nullable().optional(),
  input_storage_key: z
    .string()
    .trim()
    .min(3, 'input_storage_key is required.')
    .max(500),
  max_attempts: z.number().int().min(1).max(5).optional().default(5),
  sample_text: z.string().max(4000).optional(),
});

const jobIdParamSchema = z.object({
  id: uuidSchema,
});

const medicationItemSchema = z.object({
  name: z.string().trim().min(1),
  strength: z.string().optional().default(''),
  dose: z.string().optional().default(''),
  frequency: z.string().optional().default(''),
  duration: z.string().optional().default(''),
  instructions: z.string().optional().default(''),
  confidence: z.union([z.number().min(0).max(1), z.string()]).optional(),
  raw_text: z.string().optional().default(''),
});

const confirmAiJobSchema = z.object({
  prescription_id: uuidSchema.nullable().optional(),
  medications: z.array(medicationItemSchema).min(1, 'At least one medication is required.'),
  unreadable_parts: z.array(z.string()).optional().default([]),
  warnings: z.array(z.string()).optional().default([]),
});

module.exports = {
  createAiJobSchema,
  jobIdParamSchema,
  confirmAiJobSchema,
};
