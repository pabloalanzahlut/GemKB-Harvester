// Lightweight production-ready MQTT broker scaffold (optional)
export async function startMqttBroker() {
  const port = Number(process.env.MQTT_BROKER_PORT) || 1883;
  let brokerLib: any;
  try {
    brokerLib = require('aedes');
  } catch {
    console.warn('[iot] aedes not installed. MQTT broker will not start.');
    return;
  }
  let net: any;
  try {
    net = require('net');
  } catch {
    console.error('[iot] net module not available.');
    return;
  }

  const broker = brokerLib();

  // Basic authentication
  broker.authenticate = (client: any, username: any, password: any, cb: any) => {
    // In production, verify against a user store
    const userOK = username && password && username.toString() === 'admin' && password.toString() === process.env.MQTT_BROKER_PASSWORD;
    cb(null, !!userOK);
  };

  const server = net.createServer(broker.handle);
  server.listen(port, () => {
    // eslint-disable-next-line no-console
    console.log(`[iot] MQTT broker listening on port ${port}`);
  });
  // Simple message logging
  broker.on('publish', (packet: any, client: any) => {
    if (client) {
      // ignore internal broker pages
      console.log('[iot] broker publish', packet.topic, packet.payload?.toString());
    }
  });
}
