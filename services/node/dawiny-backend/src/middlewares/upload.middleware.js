const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const multer = require('multer');
const env = require('../config/env');
const AppError = require('../utils/apiError');

// Ensure upload directory exists at startup
fs.mkdirSync(env.uploadStorageDir, { recursive: true });

const MIME_TO_EXT = {
  'image/jpeg': '.jpg',
  'image/png': '.png',
  'image/webp': '.webp',
  'application/pdf': '.pdf',
};

const storage = multer.diskStorage({
  destination: (req, file, cb) => {
    cb(null, env.uploadStorageDir);
  },
  filename: (req, file, cb) => {
    const ext = MIME_TO_EXT[file.mimetype.toLowerCase()] || path.extname(file.originalname) || '.bin';
    const uniqueName = `rx_${Date.now()}_${crypto.randomBytes(6).toString('hex')}${ext}`;
    cb(null, uniqueName);
  },
});

const fileFilter = (req, file, cb) => {
  const mime = String(file.mimetype || '').toLowerCase();
  if (!env.allowedPrescriptionMimeTypes.includes(mime)) {
    return cb(
      new AppError(
        400,
        'INVALID_FILE_TYPE',
        `Unsupported file type "${mime}". Allowed types: ${env.allowedPrescriptionMimeTypes.join(', ')}.`
      )
    );
  }
  return cb(null, true);
};

const upload = multer({
  storage,
  fileFilter,
  limits: {
    fileSize: env.maxPrescriptionFileSizeMb * 1024 * 1024,
    files: 1,
  },
});

const handlePrescriptionUpload = (req, res, next) => {
  upload.single('image')(req, res, (err) => {
    if (!err) {
      return next();
    }

    if (err instanceof multer.MulterError) {
      if (err.code === 'LIMIT_FILE_SIZE') {
        return next(
          new AppError(
            413,
            'FILE_TOO_LARGE',
            `Prescription file exceeds the maximum allowed size of ${env.maxPrescriptionFileSizeMb} MB.`
          )
        );
      }
      if (err.code === 'LIMIT_UNEXPECTED_FILE') {
        return next(
          new AppError(
            400,
            'INVALID_UPLOAD_FIELD',
            'Upload the prescription file under the form-data field name "image".'
          )
        );
      }
      return next(new AppError(400, 'UPLOAD_ERROR', err.message));
    }

    return next(err);
  });
};

module.exports = {
  handlePrescriptionUpload,
};
