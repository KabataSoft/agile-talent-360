# Agile Talent 360

Sistema integral empresarial diseñado exclusivamente para **Agile Talent Partner S.A.** (San José, Costa Rica).

La plataforma integra de manera modular los procesos de **CRM Comercial**, **Reclutamiento y Selección**, **BPM Operativo**, **ERP Ligero**, **Dashboard Ejecutivo** y **Auditoría & Trazabilidad**.

---

## 🏗️ Estado del Proyecto: Fase 1 — Base del Sistema

Esta versión corresponde a la **Fase 1**, enfocada en establecer los cimientos de arquitectura, el diseño visual corporativo, la contenedorización y la comprobación de salud de los servicios.

### Módulos del Sistema y Estado de Entrega:

| Módulo | Alcance | Estado en Fase 1 |
| :--- | :--- | :---: |
| **Layout & Visual** | Barra lateral azul noche muy oscuro, ondas abstractas violeta/eléctrico, responsive |  **Completado** |
| **Navegación** | Enrutamiento entre módulos con estados y badges |  **Completado** |
| **Dashboard** | Resumen ejecutivo con métricas de talento y panel de infraestructura |  **Completado (Sintético)** |
| **Auditoría Base** | Entidad y tabla PostgreSQL `audit_logs` con endpoints de trazabilidad |  **Completado** |
| **API Health Check** | Endpoint `/api/health` con verificación activa de PostgreSQL y latencia |  **Completado** |
| **CRM Comercial** | Gestión de clientes, pipeline comercial y contratos marco | ⏳ *Planificado para Fase 2* |
| **Reclutamiento** | Vacantes, candidatos, etapas de evaluación y entrevistas | ⏳ *Planificado para Fase 2* |
| **BPM & Tiempos** | Flujos de trabajo, cronómetros SLA y cuellos de botella | ⏳ *Planificado para Fase 3* |
| **ERP Ligero** | Facturación de servicios, comisiones y rentabilidad | ⏳ *Planificado para Fase 3* |

>  **Aviso de Transparencia de Datos:** Todos los datos mostrados en el dashboard corresponden a **datos sintéticos demostrativos** generados para validar proporciones y estética. No representan información contractual real ni alteran ninguna instancia externa de Odoo.

---

## 🛠️ Stack Tecnológico

- **Frontend:** React 18, TypeScript, Vite, Tailwind CSS (Paleta personalizada: azul noche `#080C16`, acentos violeta `#8B5CF6` y azul eléctrico `#3B82F6`).
- **Backend:** ASP.NET Core 8 Web API.
- **Base de Datos:** PostgreSQL 16 con Entity Framework Core 8 (`Npgsql.EntityFrameworkCore.PostgreSQL`).
- **Contenedores:** Docker & Docker Compose con persistencia en volumen `agile_talent_postgres_data`.
- **Control de Versiones:** Git con `.gitignore` que protege credenciales y secretos.

---

## 📁 Estructura del Repositorio

```text
agile-talent-360/
├── .env.example                     # Plantilla de variables de entorno
├── .gitignore                       # Exclusión de credenciales y dependencias
├── docker-compose.yml               # Orquestación de db, backend y frontend
├── README.md                        # Documentación técnica de arquitectura
│
├── frontend/                        # Aplicación React + TypeScript + Vite + Tailwind
│   ├── Dockerfile                   # Construcción multi-etapa con Nginx
│   ├── nginx.conf                   # Reverse proxy y entrega de estáticos
│   ├── package.json
│   ├── tailwind.config.js           # Paleta oficial y tokens de diseño
│   ├── vite.config.ts
│   └── src/
│       ├── components/              # Layout, Sidebar, TopWaveBanner, Header, Metrics
│       ├── pages/                   # Dashboard, CRM, Reclutamiento, BPM, ERP, Auditoría
│       ├── services/api.ts          # Integración con Health Check
│       ├── mock/syntheticData.ts    # Datos sintéticos etiquetados
│       └── types/                   # Tipos de navegación y telemetría
│
└── backend/                         # Solución ASP.NET Core 8
    ├── AgileTalent360.sln
    └── src/AgileTalent360.WebApi/
        ├── Dockerfile               # Imagen Linux multi-etapa con curl
        ├── Program.cs               # Inyección de dependencias, CORS y Swagger
        ├── appsettings.json         # Configuración y cadena de conexión
        ├── Controllers/
        │   ├── HealthController.cs     # /api/health (chequeo DB activo)
        │   └── SystemInfoController.cs # /api/systeminfo y /api/systeminfo/audit-logs
        ├── Data/
        │   ├── ApplicationDbContext.cs # DbContext EF Core para PostgreSQL
        │   └── DbInitializer.cs        # Semillero de datos de auditoría
        └── Models/
            ├── HealthCheckResponse.cs
            └── AuditLog.cs             # Modelo de auditoría y trazabilidad
```

---

## 🚀 Guía de Ejecución

### Opción A: Despliegue con Docker Compose (Recomendado)

Esta opción levanta PostgreSQL, la API ASP.NET Core y el Frontend Nginx de forma integrada y aislada.

1. **Configurar el archivo de entorno:**
   ```bash
   cp .env.example .env
   ```

2. **Iniciar todos los servicios:**
   ```bash
   docker compose up --build -d
   ```

3. **Verificar el estado de los contenedores:**
   ```bash
   docker compose ps
   ```

4. **Acceder a las aplicaciones:**
   - **Frontend (Web):** [http://localhost:3000](http://localhost:3000)
   - **Backend API (Swagger):** [http://localhost:5000/swagger](http://localhost:5000/swagger)
   - **Health Check Endpoint:** [http://localhost:5000/api/health](http://localhost:5000/api/health)
   - **PostgreSQL:** `localhost:5432` (Base de datos: `agile_talent_360_db`)

5. **Detener el sistema:**
   ```bash
   # Detener contenedores manteniendo los datos intactos
   docker compose down

   # Para reiniciar desde cero eliminando el volumen de datos:
   # docker compose down -v
   ```

---

### Opción B: Ejecución Local para Desarrollo

Si tienes las herramientas instaladas localmente en tu estación de trabajo (macOS / Linux / Windows):

#### 1. Levantar únicamente la Base de Datos PostgreSQL:
```bash
docker compose up -d db
```

#### 2. Ejecutar el Backend (ASP.NET Core Web API):
```bash
cd backend/src/AgileTalent360.WebApi
dotnet restore
dotnet run
```
*La API iniciará en `http://localhost:5000` y Swagger estará disponible en `http://localhost:5000/swagger`.*

#### 3. Ejecutar el Frontend (React + Vite):
```bash
cd frontend
npm install
npm run dev
```
*El frontend estará disponible en `http://localhost:3000` y redirigirá las peticiones `/api` al backend.*

---

## 🩺 Comprobación de Salud (Health Check)

El endpoint `/api/health` realiza una prueba de conexión activa contra PostgreSQL mediante Entity Framework Core:

**Petición:**
```bash
curl -i http://localhost:5000/api/health
```

**Respuesta esperada (HTTP 200 OK):**
```json
{
  "status": "Healthy",
  "service": "Agile Talent 360 Core API",
  "client": "Agile Talent Partner S.A.",
  "country": "Costa Rica",
  "environment": "Development",
  "timestamp": "2026-11-26T16:15:00Z",
  "database": {
    "connected": true,
    "provider": "PostgreSQL (Npgsql / EF Core)",
    "latencyMs": "4 ms",
    "errorMessage": null
  },
  "modules": {
    "Core / Health": "Activo (Fase 1)",
    "Auditoría Base": "Activo (Fase 1)",
    "CRM (Clientes y Oportunidades)": "Planificado (Fase 2)",
    "Reclutamiento y Selección": "Planificado (Fase 2)",
    "BPM (Flujos de Trabajo)": "Planificado (Fase 3)",
    "ERP Ligero (Finanzas)": "Planificado (Fase 3)",
    "Dashboard Ejecutivo": "Activo (Fase 1 - Métricas Base)"
  }
}
```

---

## 🔒 Seguridad y Buenas Prácticas

1. **Gestión de Secretos:** Las contraseñas y cadenas de conexión no se almacenan en código fuente. Se inyectan mediante variables de entorno a través de `.env` (ignorado por Git).
2. **Contenedores Seguros:** El Dockerfile del backend utiliza un usuario sin privilegios `appuser` (evitando ejecución como root).
3. **CORS Restringido:** Configurado exclusivamente para los orígenes autorizados de la plataforma.
4. **Independencia Operativa:** Usa exclusivamente la instancia oficial local de PostgreSQL en Docker Compose (`agile_talent_db`), sin conectarse a Neon, Supabase ni Odoo.

---

## 🕒 Política de Fechas y Zonas Horarias

- **Almacenamiento (PostgreSQL):** Todas las marcas de tiempo (`DateTime`) se almacenan estrictamente en **UTC** utilizando `timestamp with time zone` (`timestamptz`), normalizadas globalmente en `ApplicationDbContext`.
- **Presentación y Consultas Analíticas (Costa Rica `UTC-6`):**
  - En C# / API: `CostaRicaTimeHelper` convierte desde UTC hacia `America/Costa_Rica` (`UTC-06:00`, sin horario de verano).
  - En SQL / Metabase: convertir con `("OpenedAtUtc" AT TIME ZONE 'America/Costa_Rica')::date` para evaluar fechas locales consistentes en Costa Rica.

---

## 📊 Conexión de Solo Lectura para Metabase (BTI29)

El sistema aprovisiona automáticamente al iniciar un rol de PostgreSQL restringido a **solo lectura** (configurado mediante `METABASE_READONLY_USER` y `METABASE_READONLY_PASSWORD` en `.env`, nunca versionado en Git):

- **Permisos:** Únicamente `CONNECT`, `USAGE` en `public`, `SELECT` sobre tablas actuales y futuras, y `default_transaction_read_only = on` (cualquier `INSERT`, `UPDATE`, `DELETE` o `DROP` es rechazado por el motor PostgreSQL).
- **Parámetros para conectar Metabase:**
  - **Tipo de base de datos:** PostgreSQL
  - **Host:**
    - Si Metabase corre instalado directamente en macOS: `localhost`
    - Si Metabase corre en otro contenedor Docker en Mac: `host.docker.internal` (o `agile_talent_db` si se une a la red `agile_talent_network`)
  - **Puerto:** `5432`
  - **Nombre de la base de datos:** `agile_talent_360_db`
  - **Usuario:** valor de `METABASE_READONLY_USER` en tu `.env` (`metabase_reader` por defecto)
  - **Contraseña:** valor definido en `METABASE_READONLY_PASSWORD` dentro de tu `.env` local
