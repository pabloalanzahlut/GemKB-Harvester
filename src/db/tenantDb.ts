import { Pool, PoolClient } from 'pg';

// Basic multi-tenant DB with per-tenant schema via search_path

const pool = new Pool({
  host: process.env.PG_HOST || 'localhost',
  port: Number(process.env.PG_PORT) || 5432,
  user: process.env.PG_USER || 'postgres',
  password: process.env.PG_PASSWORD || '',
  database: process.env.PG_DATABASE || 'multitenant',
  max: 20,
  idleTimeoutMillis: 30000,
});

function sanitizeSchema(tenantId: string): string {
  const safe = tenantId.replace(/[^a-zA-Z0-9_]/g, '');
  return safe ? `"${safe}"` : 'public';
}

export async function getTenantClient(tenantId: string): Promise<PoolClient> {
  const client = await pool.connect();
  const schema = sanitizeSchema(tenantId);
  await client.query(`SET search_path TO ${schema}, public`);
  return client;
}

export async function queryTenant(tenantId: string, text: string, params?: any[]) {
  const client = await getTenantClient(tenantId);
  try {
    const res = await client.query(text, params);
    return res.rows;
  } finally {
    client.release();
  }
}
