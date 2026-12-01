type MetricsMap = Record<string, number>;
const metrics: MetricsMap = {};

export function incMetric(name: string, delta: number = 1) {
  metrics[name] = (metrics[name] ?? 0) + delta;
}

export function setMetric(name: string, value: number) {
  metrics[name] = value;
}

// Very small Prometheus-like exporter for text format
export function renderPrometheus(): string {
  let out = '';
  for (const [name, value] of Object.entries(metrics)) {
    out += `${name} ${value}\n`;
  }
  return out;
}
