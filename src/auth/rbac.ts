import { Request, Response, NextFunction } from 'express';

export type Role = 'superadmin' | 'tenant_admin' | 'user';

export function requireRole(required: Role | Role[]) {
  const allowed = Array.isArray(required) ? required : [required];
  return (req: Request, res: Response, next: NextFunction) => {
    const user: any = (req as any).user || {};
    const userRoles: Role[] = Array.isArray(user.roles)
      ? user.roles
      : typeof user.roles === 'string'
      ? [user.roles as Role]
      : [];
    const ok = userRoles.filter((r) => allowed.includes(r)).length > 0;
    if (ok) {
      return next();
    }
    res.status(403).json({ error: 'Forbidden: insufficient role' });
  };
}
