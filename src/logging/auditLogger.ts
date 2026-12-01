import fs from 'fs';
import path from 'path';

function auditLogDir(tenantId: string) {
  const dir = path.join(process.cwd(), 'audits', tenantId);
  if (!fs.existsSync(dir)) fs.mkdirSync(dir, { recursive: true });
  return dir;
}

export default function auditLog(tenantId: string, payload: any) {
  const dir = auditLogDir(tenantId);
  const date = new Date().toISOString().slice(0, 10);
  const file = path.join(dir, `audit-${date}.log`);
  const line = `${new Date().toISOString()} ${JSON.stringify(payload)}\n`;
  fs.appendFileSync(file, line);
}
