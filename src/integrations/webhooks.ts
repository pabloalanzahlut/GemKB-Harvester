import express, { Request, Response } from 'express';
import crypto from 'crypto';

export const router = express.Router();

function verifySignature(body: any, signature: string, secret: string): boolean {
  try {
    const hmac = crypto.createHmac('sha256', secret);
    const payload = typeof body === 'string' ? body : JSON.stringify(body);
    hmac.update(payload);
    const digest = hmac.digest('hex');
    return digest === signature;
  } catch {
    return false;
  }
}

router.post('/webhooks/enterprise', express.json(), (req: Request, res: Response) => {
  const signature = req.headers['x-signature'] as string | undefined;
  const secret = process.env.WEBHOOK_SECRET || 'CHANGE_ME';

  const isValid = signature ? verifySignature(req.body, signature, secret) : false;
  if (!isValid) {
    res.status(400).send('Invalid signature');
    return;
  }

  // Process the webhook payload (placeholder)
  console.log('[webhook] enterprise payload received', req.body);
  res.status(200).send('OK');
});
