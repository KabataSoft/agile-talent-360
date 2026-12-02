# Agile Talent 360

Sistema integral empresarial diseñado exclusivamente para **Agile Talent Partner S.A.** (San José, Costa Rica).

La plataforma integra de manera modular los procesos de **CRM Comercial**, **Reclutamiento y Selección**, **BPM Operativo**, **ERP Ligero**, **Dashboard Ejecutivo** y **Auditoría & Trazabilidad**.

---

## Operación y recuperación — Bloque 6D

Guía para la demostración **local**, no para despliegue público. Conservar el
administrador existente: no ejecutar nuevamente el aprovisionamiento inicial,
reinicializar Identity ni aplicar migraciones para resolver problemas de arranque.
Las pruebas mutables usan únicamente PostgreSQL y cuentas sintéticas aislados.

### Iniciar, comprobar y detener

Desde este repositorio, con Docker Desktop disponible y el `.env` existente:

```bash
docker compose up -d db backend frontend
docker start metabase-taller4
docker compose ps
curl --fail --cacert "$HOME/.config/agile-talent360/tls/localhost.pem" https://localhost:3443/api/health
curl --fail http://localhost:3001/api/health
```

La aplicación está en **https://localhost:3443** y Metabase en
**http://localhost:3001**. La API no publica un puerto propio; PostgreSQL y Metabase
están limitados a loopback. Una respuesta 401 al consultar una API privada sin
sesión es correcta; salud no debe mostrar errores internos ni configuración.
Desde **Usuarios**, una cuenta administradora crea las demás cuentas y asigna
un rol; no se puede modificar a sí misma ni desactivar al último administrador.
Desde **Auditoría** se consultan filtros/detalles y trazabilidad de exportaciones,
sin edición ni borrado del historial.

Para detener de forma ordenada, fuera de una demostración:

```bash
docker compose stop frontend backend
docker stop --time 45 metabase-taller4
docker compose stop db
```

Esto interrumpe el servicio, pero conserva contenedores, cuentas y volúmenes.
Nunca usar `down -v`, eliminar volúmenes ni reemplazar `.env` en una instalación
con datos. Un reinicio de la API mantiene sesiones no vencidas si conserva las
claves, la base y las estampas de seguridad; no extiende los 30 minutos absolutos.

### Qué se respalda

Inventario verificado en este entorno; la herramienta vuelve a inspeccionarlo:

| Componente | Persistencia y recuperación |
| :--- | :--- |
| PostgreSQL 16 | `agile_talent_postgres_data`, montado en `/var/lib/postgresql/data`. Dumps lógicos de **todas** las bases no plantilla, incluidas `agile_talent_360_db` y `postgres`; globales, roles, permisos y configuración. |
| Negocio e Identity | Todas las tablas, auditoría, usuarios/hashes/roles, migraciones EF, secuencias y restricciones. No se usa un nuevo semillero ni se reemplazan cuentas. |
| Metabase v0.65.7 | `metabase-taller4-data` en `/metabase-data`; H2 real en `metabase.db/metabase.db.mv.db`. Incluye preguntas, dashboards, colecciones, conexiones y configuración. |
| Data Protection | `agile_talent_identity_keys` en `/var/agile-talent/keys`, directorio privado, necesario para descifrar cookies existentes. |
| TLS y configuración | Certificado/clave de `~/.config/agile-talent360/tls`, `.env` ignorado, configuración de contenedores, Compose, Dockerfiles, dependencias, versiones e identificadores exactos de imágenes. |

El código y las plantillas sin secretos se versionan. Los dumps, H2, `.env`,
claves privadas, inspecciones de contenedores y respaldos **no** se versionan.
La referencia técnica completa y los límites están en `scripts/operations.txt`.
Los binarios de las imágenes y el repositorio completo no se duplican en el
bundle: conservar también el commit indicado y las imágenes exactas en un medio
offline confiable si se requiere recuperación sin Internet.

### Respaldo manual, listado y verificación

Requiere Node 20 o superior y Docker local. No requiere instalar paquetes:

```bash
node scripts/recovery.mjs backup --allow-service-pause
node scripts/recovery.mjs list
node scripts/recovery.mjs verify /ruta/absoluta/al/respaldo
node scripts/recovery.mjs restore-test /ruta/absoluta/al/respaldo
node --test scripts/recovery.test.mjs
```

**Impacto:** el respaldo pausa brevemente la API y Metabase, cierra H2 limpiamente
y mantiene PostgreSQL activo. Durante esa ventana la API no está disponible.
El proceso reinicia solamente los servicios que estaban activos y comprueba su
salud, también ante errores o interrupciones normales. No ejecutar otros
escritores, DDL, rotaciones de claves ni tareas administrativas durante la captura.
Ante una caída del host/daemon o SIGKILL, comprobar y arrancar manualmente los
servicios: ningún script puede garantizar su recuperación en esas condiciones.

Destino predeterminado: `~/.local/share/agile-talent360/backups/FECHA-UTC-ID`,
fuera de Git, directorios 0700 y archivos 0600. `.env` de entrada debe ser propio,
0600, ignorado y no versionado; `--env-file` permite una alternativa privada.
`--root` admite otro directorio privado bajo HOME, nunca temporal, público o Git.
No se sobrescriben ni eliminan respaldos anteriores.
Un bloqueo exclusivo impide dos pausas simultáneas, incluso con destinos distintos.
Si queda `~/.local/share/agile-talent360/backup.lock` tras una caída, revisar su
`owner.json`, el proceso y los servicios antes de retirarlo manualmente; nunca
se rompe automáticamente un bloqueo por su antigüedad.

Cada bundle completo contiene `manifest.json`, `SHA256SUMS` y `COMPLETE`.
Se verifican todas las sumas, permisos, rutas, archivos tar y catálogos oficiales
`pg_restore --list`. Los directorios `.partial` no se aceptan como respaldo.
Las sumas detectan corrupción, **no** autentican un archivo adversarial:
restaurar únicamente respaldos confiables y mantener una copia externa cifrada.

El ensayo crea recursos **nuevos**, etiquetados, sin red ni puertos publicados.
Restaura globales y bases con herramientas oficiales, compara tablas/contenido,
secuencias, restricciones, propietarios y permisos; comprueba lectura de negocio
y rechazo de las siete tablas Identity al lector de Metabase. Verifica bytes y
permisos de TLS/H2/claves. Arranca el Metabase recuperado sin acceso al origen,
comprueba salud HTTP y conservación de preguntas/dashboards al detenerlo.
No inicia sesión con usuarios reales ni arranca la API con el administrador
copiado. Los recursos de ensayo quedan detenidos y sus volúmenes se conservan.
El resultado privado queda bajo `backups/restore-tests/FECHA-ID/result.json`.

### Recuperar el servicio ante un fallo

1. Detener las escrituras y diagnosticar salud, espacio, certificados y montajes.
   Si solo falló un proceso, iniciar su contenedor existente; no restaurar ni
   reinicializar una base sana.
2. Elegir un bundle completo, ejecutar `verify` y **realmente** `restore-test`.
   Revisar su resultado y el commit/imágenes del manifiesto.
3. Para una pérdida de almacenamiento, reconstruir en **nuevos** volúmenes y una
   instalación separada: restaurar globales antes de los dumps `--create`, con
   `ON_ERROR_STOP`/`--exit-on-error`, siguiendo el procedimiento del ensayo.
   Restaurar H2 solo con Metabase detenido y con la misma imagen antes de pensar
   en actualizarlo. No copiar archivos H2 abiertos.
4. Recuperar configuración privada, TLS y la política de claves indicada abajo.
   Adaptar rutas, red y `pg_hba.conf` al destino: la configuración PostgreSQL
   archivada es referencia, no se aplica ciegamente. Nunca dar a Metabase acceso
   a Identity. No promover automáticamente los recursos de prueba; retirar el
   rol/base temporales de validación en una recuperación definitiva.
5. Solo con autorización del operador, preparar fuera de Git un override Compose
   que apunte a los volúmenes recuperados y detener los servicios anteriores para
   la conmutación. Conservar los volúmenes originales para reversión. Recrear
   Metabase con su volumen recuperado, entorno privado y puerto **127.0.0.1:3001**;
   no forma parte del Compose de la aplicación.
6. Comprobar salud, cantidades/relaciones, Identity, auditoría, permisos del lector
   y dashboards antes de abrir acceso. La recuperación de producción/local
   principal es una operación humana autorizada, no una acción del ensayo.

**Cookies y certificados:** restaurar las mismas claves Data Protection y la
misma aplicación permite descifrar cookies todavía vigentes si coinciden usuario
y estampa. Un respaldo anterior puede preceder a un logout o cambio de permisos:
para una recuperación de desastre es preferible invalidar todas las sesiones,
seleccionando un **nuevo** volumen privado de claves para todas las réplicas,
sin borrar el anterior ni modificar contraseñas/hashes de usuarios. Requiere
reinicio y nuevo login/CSRF. No rotar claves como supuesto arreglo de un error.
El certificado local puede regenerarse si expiró o se perdió, volver a confiarse
en macOS y reiniciar solo frontend; TLS y las claves de cookies son independientes.

### Retención y programación optativa en macOS

Propuesta: 7 diarios, 4 semanales y 3 mensuales, más un respaldo antes de cada
cambio de esquema y antes de la defensa universitaria. **No hay eliminación
automática**: revisar espacio y autorizar cualquier depuración manual.

Puede prepararse un LaunchAgent con `ProgramArguments` = ruta absoluta de Node,
ruta absoluta de `scripts/recovery.mjs`, `backup`, `--allow-service-pause`;
`WorkingDirectory` = este repositorio; `StartCalendarInterval` = hora/minuto de
una ventana sin usuarios; `Umask` = 63 (077 octal). Sus archivos y logs deben ser
privados fuera de Git. Configurar el PATH de Docker explícitamente si launchd no
lo hereda. **No se instaló ni habilitó ninguna tarea permanente**; requiere
autorización y Docker Desktop disponible bajo la sesión del operador.

Errores comunes: 401 implica sesión ausente/vencida; 403, permiso insuficiente;
400 CSRF requiere recargar y obtener token, no desactivar protección. Si falla
TLS, revisar vencimiento/confianza y montajes. Si falta una migración, detener y
pedir autorización; no migrar automáticamente. Si un respaldo falla, conservar
su `.partial`, revisar la etapa informada, espacio/permisos y salud de servicios,
corregir la causa y generar otro. No declarar recuperación por un simple dump.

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
las demás cuentas desde **Usuarios**. No publicar credenciales ni utilizar cuentas
reales en pruebas automatizadas.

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

1. **Configurar el archivo de entorno solo en una instalación nueva:**
   ```bash
   test -e .env || (umask 077; cp .env.example .env)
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
   docker compose stop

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
