import fs from 'fs';
import path from 'path';

class CentralLogger {
  private logDir: string;
  private logFile: string;

  constructor() {
    this.logDir = path.join(process.cwd(), 'logs');
    this.logFile = path.join(this.logDir, 'app.log');
    this.ensureDir();
  }

  private ensureDir() {
    if (!fs.existsSync(this.logDir)) {
      fs.mkdirSync(this.logDir, { recursive: true });
    }
  }

  private now(): string {
    return new Date().toISOString();
  }

  log(level: string, message: string, context?: any) {
    const ctx = context ? ` ${JSON.stringify(context)}` : '';
    const line = `${this.now()} [${level}] ${message}${ctx}\n`;
    // Console output for immediate feedback
    // eslint-disable-next-line no-console
    console.log(line.trim());
    // Persist to file
    fs.appendFileSync(this.logFile, line);
  }

  info(message: string, context?: any) {
    this.log('INFO', message, context);
  }

  warn(message: string, context?: any) {
    this.log('WARN', message, context);
  }

  error(message: string, context?: any) {
    this.log('ERROR', message, context);
  }
}

const logger = new CentralLogger();
export default logger;

// Audit log helper (per-tenant)
import auditLog from './auditLogger';
export function auditLogEntry(action: string, details: any, tenantId?: string) {
  auditLog(tenantId || 'shared', { action, details, ts: new Date().toISOString() });
}
