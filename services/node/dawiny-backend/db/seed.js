const fs = require('fs');
const path = require('path');
const { pool } = require('../src/config/db');

async function runSeeds() {
  const seedDir = path.join(__dirname, 'seed');
  const files = fs
    .readdirSync(seedDir)
    .filter((f) => f.endsWith('.sql'))
    .sort();

  const client = await pool.connect();
  try {
    for (const file of files) {
      const sql = fs.readFileSync(path.join(seedDir, file), 'utf8');
      console.log(`[seed] running: ${file}`);
      await client.query('BEGIN');
      try {
        await client.query(sql);
        await client.query('COMMIT');
        console.log(`[seed] done: ${file}`);
      } catch (err) {
        await client.query('ROLLBACK');
        throw err;
      }
    }
    console.log('[seed] all seeds applied.');
  } finally {
    client.release();
    await pool.end();
  }
}

runSeeds().catch((err) => {
  console.error('[seed] failed:', err);
  process.exit(1);
});
