import express from 'express';
import { tenantMiddleware } from './tenancy/multitenancy';
import { setupSsoRoutes } from './auth/sso';
import { router as webhookRouter } from './integrations/webhooks';
import { requestTimingMiddleware } from './monitoring/apm';
import { renderPrometheus } from './metrics/collector';
import { queryTenant } from './db/tenantDb';
import { ingestEvent } from './analytics/ingest';
import { startMqttBridge } from './iot/mqtt_bridge';
import logger from './logging/centralLogger';

export function createApp(): express.Express {
  const app = express();
  const PORT = process.env.PORT ? Number(process.env.PORT) : 3000;

  app.use(express.json());
  // Multi-tenant context
  app.use(tenantMiddleware);
  // Basic observability
  app.use(requestTimingMiddleware);

  // Optional SSO routes
  try {
    setupSsoRoutes(app);
  } catch (e) {
    // If SSO dependencies are missing, continue without SSO
    logger.warn('SSO routes not configured: ' + (e as any).toString());
  }

  // Webhooks
  app.use('/hook', webhookRouter);

  // IoT bridge (optional)
  startMqttBridge();

  // Health checks
  app.get('/health', (_req, res) => {
    res.json({ status: 'ok', ts: new Date().toISOString() });
  });

  app.get('/ready', (_req, res) => {
    res.json({ ready: true, ts: new Date().toISOString() });
  });

  // Metrics (Prometheus format)
  app.get('/metrics', (_req, res) => {
    res.setHeader('Content-Type', 'text/plain; version=0.0.4; charset=utf-8');
    res.send(renderPrometheus());
  });

  // Enterprise endpoint example: validate tenant exists (basic stub)
  app.get('/enterprise', async (req, res) => {
    const id = (req as any).tenant?.tenantId || req.header('x-tenant-id');
    if (!id) {
      return res.status(400).json({ error: 'TenantId missing' });
    }
    try {
      const rows = await queryTenant(id, 'SELECT 1 as ok');
      res.json({ tenant: id, ok: true, rows });
    } catch (err) {
      res.status(503).json({ error: 'db_error', details: (err as any).message });
    }
  });

  // Simple start hook (not required if you import createApp in tests)
  const server = app.listen(PORT, () => {
    // eslint-disable-next-line no-console
    console.log(`Server listening on port ${PORT}`);
  });

  // Docker/k8s friendly: export stop function on demand (optional)
  (app as any)._server = server;
  return app;
}

// If run directly, start the server
if (require.main === module) {
  createApp();
}

export default createApp;
