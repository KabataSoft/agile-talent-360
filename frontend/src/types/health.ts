export interface HealthCheckData {
  status: 'Healthy' | 'Degraded' | 'Unhealthy';
  service: string;
  client: string;
  country: string;
  timestamp: string;
  environment: string;
  database: {
    connected: boolean;
    provider: string;
    latencyMs?: string;
    errorMessage?: string;
  };
  modules: Record<string, string>;
}
