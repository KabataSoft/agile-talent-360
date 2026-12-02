import { HealthCheckData } from '../types/health';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export async function fetchHealthCheck(): Promise<HealthCheckData> {
  try {
    const controller = new AbortController();
    const timeoutId = setTimeout(() => controller.abort(), 4000);

    const response = await fetch(`${API_BASE_URL}/health`, {
      headers: {
        'Accept': 'application/json',
      },
      signal: controller.signal,
    });

    clearTimeout(timeoutId);

    if (!response.ok) {
      const errorJson = await response.json().catch(() => null);
      if (errorJson && errorJson.status) {
        return errorJson as HealthCheckData;
      }
      throw new Error(`Error HTTP: ${response.status} ${response.statusText}`);
    }

    const data: HealthCheckData = await response.json();
    return data;
  } catch (error: any) {
    // Si la API no está alcanzable, devolvemos un estado informativo real y transparente
    return {
      status: 'Unhealthy',
      service: 'Agile Talent 360 Core API (No disponible)',
      client: 'Agile Talent Partner S.A.',
      country: 'Costa Rica',
      timestamp: new Date().toISOString(),
      environment: 'Offline / Modo Autónomo',
      database: {
        connected: false,
        provider: 'PostgreSQL (Pendiente de conexión)',
        errorMessage: error.name === 'AbortError' 
          ? 'Tiempo de espera agotado al conectar con backend' 
          : (error.message || 'El servicio ASP.NET Core no respondió en /api/health'),
      },
      modules: {
        'Core / Health': 'Inactivo (Verificar contenedor API o backend local)',
        'Dashboard Gerencial de Inicio': 'Indisponible (Requiere conexión activa con PostgreSQL)',
        'Auditoría Transaccional': 'Inactivo',
        'CRM': 'Indisponible sin API',
        'Reclutamiento y BPM': 'Indisponible sin API',
        'Operación ERP': 'Indisponible sin API',
        'Reportes Gerenciales': 'Indisponible sin API',
      }
    };
  }
}
