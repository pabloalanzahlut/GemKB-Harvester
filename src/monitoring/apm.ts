import { Request, Response, NextFunction } from 'express';
import { emitAnalyticsEvent } from '../analytics/analytics';

export function requestTimingMiddleware(req: Request, res: Response, next: NextFunction) {
  const start = process.hrtime.bigint();
  res.on('finish', () => {
    const diff = process.hrtime.bigint() - start;
    const ms = Number(diff) / 1e6;
    emitAnalyticsEvent('http_request', {
      method: req.method,
      path: req.path,
      status: res.statusCode,
      durationMs: ms,
      tenant: (req as any).tenant?.tenantId || null,
    });
  });
  next();
}
