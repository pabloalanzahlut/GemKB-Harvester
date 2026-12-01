import request from 'supertest';
import appFactory from '../src/server';

const app = appFactory();

describe('Health endpoints', () => {
  test('GET /health should respond with status ok', async () => {
    const res = await request(app).get('/health');
    expect(res.status).toBe(200);
    expect(res.body).toHaveProperty('status', 'ok');
  });
  test('GET /ready should respond ready', async () => {
    const res = await request(app).get('/ready');
    expect(res.status).toBe(200);
    expect(res.body).toHaveProperty('ready', true);
  });
  test('GET /metrics should respond text', async () => {
    const res = await request(app).get('/metrics');
    expect(res.status).toBe(200);
    expect(typeof res.text).toBe('string');
  });
});
