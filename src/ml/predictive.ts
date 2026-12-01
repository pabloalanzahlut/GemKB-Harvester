// Simple placeholder for machine learning / predictive analytics
type DataPoint = { features: number[]; target?: number };

let model: { weights: number[]; bias: number } | null = null;

export function trainModel(data: DataPoint[]) {
  // Very naive linear model with one feature dimension for demonstration
  const n = data[0]?.features.length ?? 1;
  const weights = Array(n).fill(0);
  let bias = 0;
  // Simple placeholder: compute mean of targets as bias
  const targets = data.map(d => d.target ?? 0);
  const meanTarget = targets.reduce((a, b) => a + b, 0) / Math.max(targets.length, 1);
  bias = meanTarget;
  // Save model
  model = { weights, bias };
  return model;
}

export function predict(input: number[]): number {
  if (!model) {
    // default fallback
    return 0;
  }
  const wSum = model.weights.reduce((acc, w, i) => acc + w * (input[i] ?? 0), 0);
  return wSum + model.bias;
}

// Enhanced: train from explicit dataset for simple linear relation y = a*x + b
export function trainFromDataset(dataset: { x: number; y: number }[]) {
  // Fit y = a*x + b using least squares for single feature x
  const n = dataset.length;
  if (n === 0) return null;
  let sumX = 0, sumY = 0, sumXX = 0, sumXY = 0;
  for (const p of dataset) {
    sumX += p.x;
    sumY += p.y;
    sumXX += p.x * p.x;
    sumXY += p.x * p.y;
  }
  const denom = (n * sumXX) - (sumX * sumX);
  const a = denom === 0 ? 0 : ((n * sumXY) - (sumX * sumY)) / denom;
  const b = (sumY - a * sumX) / n;
  model = { weights: [a], bias: b };
  return model;
}
