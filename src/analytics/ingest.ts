// Use global fetch when available; fallback to node-fetch if present.
let fetchFn: any = (globalThis as any).fetch;
try {
  // eslint-disable-next-line @typescript-eslint/no-var-requires
  const nf = require('node-fetch');
  fetchFn = nf?.default ?? nf;
} catch {
  // no-op: rely on global fetch if provided by runtime
}

const ENDPOINT = process.env.ANALYTICS_ENDPOINT || '';

async function post(endpoint: string, payload: any) {
  if (!endpoint) return;
  try {
    await fetchFn(endpoint, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
  } catch (e) {
    // Silently ignore analytics failures to avoid blocking primary flows
  }
}

export async function ingestEvent(eventName: string, payload: any) {
  const data = {
    event: eventName,
    payload,
    ts: new Date().toISOString(),
  };
  await post(ENDPOINT, data);
}
