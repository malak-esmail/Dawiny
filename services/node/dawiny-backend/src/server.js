const app = require('./app');
const env = require('./config/env');
const { pool, checkConnection } = require('./config/db');

const startServer = async () => {
  try {
    await checkConnection();
    console.log('[server] PostgreSQL connection verified.');
  } catch (err) {
    console.warn(
      `[server] Warning: PostgreSQL not reachable yet (${err.message}). Server will still start.`
    );
  }

  const server = app.listen(env.port, () => {
    console.log(
      `[server] Dawiny backend running on http://localhost:${env.port} (${env.nodeEnv}, ai=${env.aiExtractorMode})`
    );
  });

  const shutdown = (signal) => {
    console.log(`\n[server] Received ${signal}. Closing server and DB pool...`);
    server.close(async () => {
      await pool.end().catch(() => {});
      process.exit(0);
    });
  };

  process.on('SIGINT', () => shutdown('SIGINT'));
  process.on('SIGTERM', () => shutdown('SIGTERM'));
};

startServer();
