# Agile Talent 360

Sistema integral empresarial diseñado exclusivamente para **Agile Talent Partner S.A.** (San José, Costa Rica).

La plataforma integra de manera modular los procesos de **CRM Comercial**, **Reclutamiento y Selección**, **BPM Operativo**, **ERP Ligero**, **Dashboard Ejecutivo** y **Auditoría & Trazabilidad**.

---

## Seguridad funcional — Bloque 6C

El acceso actual utiliza ASP.NET Core Identity. No hay cuentas ni contraseñas
predeterminadas, registro público ni servicios externos de identidad.

- Cookies individuales HttpOnly/Secure/SameSite=Strict, vencimiento absoluto de
  30 minutos, bloqueo por intentos reiterados y protección CSRF.
- Permisos del servidor en todos los endpoints privados; navegación y controles
  de escritura alineados. El cierre de sesión invalida todas las sesiones de la
  cuenta, incluidas copias de cookies. Cambiar rol o actividad invalida sesiones.
- Auditoría de autenticación, cuentas, roles y exportaciones sin copiar
  credenciales ni CSV. Los actores históricos demo siguen como no verificados.
- `metabase_reader` conserva lectura de negocio, sin escritura ni acceso a las
  siete tablas Identity. PostgreSQL y Metabase no se publican fuera de loopback.
- Las migraciones no se aplican al arrancar: requieren respaldo y autorización.
  Este bloque usa exclusivamente la migración `Block6CIdentity` autorizada.

| Rol | Acceso |
| :--- | :--- |
| Administrador | Módulos, usuarios/roles y auditoría; sin cambios de su propio rol/actividad. |
| Gerencia | Dashboard, CRM/servicios y reportes; ERP de solo lectura, sin PII de candidatos. |
| Comercial | CRM, oportunidades, contratos, servicios y reportes comerciales; sin ERP ni candidatos. |
| Reclutamiento | Talento y reportes operativos; sin ERP ni contratos económicos. |
| Auditor | Trazabilidad de solo lectura con detalles sensibles, IP y etiquetas personales reservados. |

La matriz exhaustiva está en
`backend/src/AgileTalent360.WebApi/Security/PermissionCatalog.cs`;
el contrato de integración está en `backend/security-contract.txt`.

### HTTPS y primer administrador

Conservar el `.env` local existente; no reemplazar sus claves al actualizar una
base con datos. `.env.example` no contiene contraseñas. Antes del primer arranque,
configurar TLS fuera de Git (macOS puede solicitar confirmación en el llavero):

```bash
umask 077
mkdir -p "$HOME/.config/agile-talent360/tls"
dotnet dev-certs https --export-path "$HOME/.config/agile-talent360/tls/localhost.pem" --format PEM --no-password
dotnet dev-certs https --trust
chmod 700 "$HOME/.config/agile-talent360/tls"
chmod 600 "$HOME/.config/agile-talent360/tls/"localhost.{pem,key}
docker compose build backend frontend
docker compose up -d
```

Abrir **https://localhost:3443**. HTTP en 3000 redirige a HTTPS. Es un certificado
de desarrollo local, no uno público de producción. Son configurables
`FRONTEND_HTTPS_PORT` y `AGILE_TLS_DIRECTORY`. Las claves de cookies persisten en
el volumen privado `agile_talent_identity_keys`; no eliminarlo.

Solo si no existe ninguna cuenta, el operador aprovisiona al primer administrador:

```bash
docker compose exec backend dotnet AgileTalent360.WebApi.dll --bootstrap-admin
```

Solicita usuario, correo, nombre y contraseña sin eco (mínimo 14 caracteres, con
mayúscula, minúscula, número y símbolo). No pasar contraseñas como argumentos.
Rechaza una segunda inicialización y no abre HTTP ni envía correos. Administrar
las demás cuentas desde **Usuarios**. No usar credenciales reales en demos.

### Pruebas

Ejecutar `dotnet build`, `dotnet test` y `npm run build`. Las pruebas HTTP requieren
`TEST_POSTGRES_CONNECTION` contra PostgreSQL aislado: host `127.0.0.1`, puerto
distinto de 5432, usuario `identity_preflight_owner` y base marcadora
`agile_talent_360_block1_test`. Crean sus propias bases temporales; nunca apuntar
esa conexión a la base principal ni imprimir sus credenciales. Las pruebas
mutables de autenticación y roles no se ejecutan contra los datos BTI29.

---

## 🏗️ Referencia de arquitectura: Fase 1 — Base del Sistema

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

2. **Preparar TLS según Bloque 6C e iniciar los servicios** (con esquema autorizado):
   ```bash
   docker compose build backend frontend
   docker compose up -d
   ```

3. **Verificar el estado de los contenedores:**
   ```bash
   docker compose ps
   ```

4. **Acceder a las aplicaciones:**
   - **Frontend (Web):** [https://localhost:3443](https://localhost:3443)
   - **Backend API:** mismo origen HTTPS bajo `/api`, sin puerto HTTP público.
   - **Health Check:** [https://localhost:3443/api/health](https://localhost:3443/api/health)
   - **PostgreSQL:** `localhost:5432` (Base de datos: `agile_talent_360_db`)

5. **Detener el sistema:**
   ```bash
   # Detener contenedores manteniendo los datos intactos
   docker compose down

   ```

---

### Opción B: Ejecución Local para Desarrollo (configuración explícita)

El despliegue HTTPS anterior es la opción verificada. Fuera de Docker, proporcionar
`ConnectionStrings__DefaultConnection` mediante entorno local y configurar HTTPS
de ASP.NET Core y Vite en el mismo origen. Las órdenes siguientes solo describen
los procesos históricos; no hay cadenas de conexión predeterminadas en código:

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
*Configurar un listener HTTPS antes de utilizar autenticación. Swagger no se publica
en el despliegue Production.*

#### 3. Ejecutar el Frontend (React + Vite):
```bash
cd frontend
npm install
npm run dev
```
*Vite requiere configuración HTTPS local para sesiones; no desactivar Secure ni
CSRF para hacerlo funcionar por HTTP.*

---

## 🩺 Comprobación de Salud (Health Check)

El endpoint `/api/health` realiza una prueba de conexión activa contra PostgreSQL mediante Entity Framework Core:

**Petición:**
```bash
curl -i https://localhost:3443/api/health
```

**Respuesta esperada (HTTP 200 OK):**
```json
{
  "status": "Healthy"
}
```

El chequeo anónimo es mínimo: no expone configuración, latencia ni errores
internos de PostgreSQL. Devuelve HTTP 503 si la base no está disponible.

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

- **Permisos:** `CONNECT`, `USAGE` en `public` y `SELECT` sobre tablas de negocio
  existentes, sin permisos de escritura y con `default_transaction_read_only = on`.
  No se concede lectura automática a tablas futuras. Las siete tablas `AspNet`
  de Identity se excluyen y se verifican sus privilegios efectivos en cada arranque,
  incluso si no está configurada una nueva contraseña del lector.
- **Parámetros para conectar Metabase:**
  - **Tipo de base de datos:** PostgreSQL
  - **Host:**
    - Si Metabase corre instalado directamente en macOS: `localhost`
    - Si Metabase corre en otro contenedor Docker en Mac: `host.docker.internal` (o `agile_talent_db` si se une a la red `agile_talent_network`)
  - **Puerto:** `5432`
  - **Nombre de la base de datos:** `agile_talent_360_db`
  - **Usuario:** valor de `METABASE_READONLY_USER` en tu `.env` (`metabase_reader` por defecto)
  - **Contraseña:** valor definido en `METABASE_READONLY_PASSWORD` dentro de tu `.env` local
