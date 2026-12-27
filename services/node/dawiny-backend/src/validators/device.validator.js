const { z } = require('zod');

const registerDeviceSchema = z.object({
  platform: z.enum(['android', 'ios', 'web']),
  device_token: z
    .string()
    .trim()
    .min(8, 'device_token must be at least 8 characters.')
    .max(1024),
});

const deviceIdParamSchema = z.object({
  id: z.string().uuid(),
});

module.exports = {
  registerDeviceSchema,
  deviceIdParamSchema,
};
