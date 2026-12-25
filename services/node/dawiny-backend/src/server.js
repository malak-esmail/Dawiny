const app = require('./app');
const env = require('./config/env');
const { pool } = require('./config/db');

const server = app.listen(env.port, () => {
  console.log(
    `[dawiny-backend] running on http://localhost:${env.port} (${env.nodeEnv})`
  );
  console.log(`[dawiny-backend] Swagger UI: http://localhost:${env.port}/api-docs`);
  console.log(`[dawiny-backend] AI extractor mode: ${env.aiExtractorMode}`);
});

function shutdown(signal) {
  console.log(`[dawiny-backend] received ${signal}, shutting down...`);
  server.close(async () => {
    await pool.end();
    process.exit(0);
  });
}

process.on('SIGINT', () => shutdown('SIGINT'));
process.on('SIGTERM', () => shutdown('SIGTERM'));
