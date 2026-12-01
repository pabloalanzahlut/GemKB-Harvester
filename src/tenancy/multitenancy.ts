// Multi-tenancy scaffolding: extract tenant context from request
import { Request, Response, NextFunction } from 'express';

export interface TenantContext {
  tenantId: string;
}

export const TENANT_HEADER = 'x-tenant-id';

// Very lightweight tenant extraction: header first, then JWT payload (unsafe placeholder)
export function extractTenantFromRequest(req: Request): string | null {
  const headerVal = req.header(TENANT_HEADER);
  if (headerVal) return headerVal;
  // Optional: extract from Authorization Bearer JWT (payload.tenants[0])
  const auth = req.headers['authorization'];
  if (typeof auth === 'string' && auth.startsWith('Bearer ')) {
    try {
      const token = auth.substring(7);
      const parts = token.split('.');
      if (parts.length >= 2) {
        const payload = Buffer.from(parts[1], 'base64').toString('utf8');
        const parsed = JSON.parse(payload);
        if (parsed?.tenantId) return parsed.tenantId;
        if (Array.isArray(parsed?.tenants) && parsed.tenants[0]) return parsed.tenants[0];
      }
    } catch {
      // ignore parsing errors
    }
  }
  return null;
}

// Middleware to attach tenant context to the request
export function tenantMiddleware(req: Request, res: Response, next: NextFunction) {
  const tenantId = extractTenantFromRequest(req);
  if (!tenantId) {
    res.status(400).json({ error: 'TenantId missing' });
    return;
  }
  (req as any).tenant = { tenantId } as TenantContext;
  next();
}
