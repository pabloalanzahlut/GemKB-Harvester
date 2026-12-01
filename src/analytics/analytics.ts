export function emitAnalyticsEvent(event: string, payload: any) {
  // Placeholder: in production, route to enterprise analytics service or data lake
  console.log('[analytics]', event, JSON.stringify(payload));
}
