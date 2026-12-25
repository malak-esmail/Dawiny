const path = require('path');
const express = require('express');
const cors = require('cors');
const helmet = require('helmet');
const morgan = require('morgan');
const swaggerUi = require('swagger-ui-express');
const YAML = require('yamljs');

const env = require('./config/env');
const apiRoutes = require('./routes');
const internalRoutes = require('./routes/internal.routes');
const { notFoundHandler, errorHandler } = require('./middlewares/error.middleware');

const app = express();

app.use(helmet());
app.use(
  cors({
    origin: env.corsOrigin === '*' ? true : env.corsOrigin.split(',').map((s) => s.trim()),
  })
);
app.use(express.json({ limit: '2mb' }));
if (env.nodeEnv !== 'test') {
  app.use(morgan(env.nodeEnv === 'production' ? 'combined' : 'dev'));
}

// Swagger UI documentation
const openApiPath = path.join(__dirname, '../docs/openapi.yaml');
const swaggerDocument = YAML.load(openApiPath);
app.use('/api-docs', swaggerUi.serve, swaggerUi.setup(swaggerDocument));
app.get('/api-docs.json', (req, res) => res.json(swaggerDocument));

// Public + authenticated v1 API
app.use('/api', apiRoutes);

// Service-to-service internal event ingestion (x-internal-api-key)
app.use('/internal', internalRoutes);

app.get('/', (req, res) => {
  res.json({
    service: 'Dawiny Node.js AI Orchestration & Notifications Service',
    docs: '/api-docs',
    health: '/api/health',
  });
});

app.use(notFoundHandler);
app.use(errorHandler);

module.exports = app;
