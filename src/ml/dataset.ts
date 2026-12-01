// Simple synthetic dataset generator for ML pipelines
type Point = { x: number; y: number };

function rand(seed: number) {
  // Simple LCG for deterministic pseudo-random values
  let s = seed % 2147483647;
  if (s <= 0) s += 2147483646;
  s = (s * 16807) % 2147483647;
  return (s - 1) / 2147483646;
}

export function generateSyntheticDataset(n: number = 1000, seed: number = 42): Point[] {
  const data: Point[] = [];
  for (let i = 0; i < n; i++) {
    const x = i / Math.max(n - 1, 1) * 10; // 0..10
    const noise = rand(seed + i) * 0.5 - 0.25; // +/-0.25
    const y = 2 * x + 1 + noise; // linear relation with slope 2, intercept 1
    data.push({ x, y });
  }
  return data;
}

export function saveDatasetToFile(path: string, data: Point[]) {
  const fs = require('fs');
  const json = JSON.stringify(data, null, 2);
  fs.writeFileSync(path, json);
}
