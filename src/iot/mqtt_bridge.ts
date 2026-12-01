// Lightweight IoT MQTT bridge scaffold
export function startMqttBridge() {
  const broker = process.env.MQTT_BROKER;
  if (!broker) {
    console.log('[iot] MQTT bridge not configured (MQTT_BROKER missing)');
    return;
  }
  let mqtt: any;
  try {
    // Dynamically require to avoid hard dependency if unused
    mqtt = require('mqtt');
  } catch {
    console.warn('[iot] mqtt package not available. Install it to enable IoT bridge.');
    return;
  }

  const client = mqtt.connect(broker);
  client.on('connect', () => {
    console.log('[iot] MQTT bridge connected to', broker);
    client.subscribe('#', (err: any) => {
      if (err) console.error('[iot] subscribe error', err);
    });
  });
  client.on('message', (topic: string, message: Buffer) => {
    const payload = message.toString();
    console.log('[iot] message', topic, payload);
    // Emit to analytics or trigger actions as needed
  });
  client.on('error', (err: any) => {
    console.error('[iot] MQTT error', err);
  });
}
