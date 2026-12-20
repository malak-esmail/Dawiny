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
      console.log(`[seed] Running ${file}...`);
      await client.query('BEGIN');
      await client.query(sql);
      await client.query('COMMIT');
      console.log(`[seed] Completed ${file}`);
    }
    console.log('[seed] All seed scripts complete.');
  } catch (err) {
    await client.query('ROLLBACK').catch(() => {});
    console.error('[seed] Failed:', err.message);
    process.exitCode = 1;
  } finally {
    client.release();
    await pool.end();
  }
}

runSeeds();
