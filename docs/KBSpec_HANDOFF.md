# Agile Talent 360 - transferencia a KBSpec

## Fuente canonica y alcance

- Repositorio: `/Users/nati/Documents/repos/Proyecto Agile-talent-360/agile-talent-360`.
- Rama: `main`. Base funcional aprobada: `252954f` (cierre del Bloque 6D).
- Este archivo es un **insumo de transferencia**, no un expediente retrospectivo.
  [KBSpec de Kabata Soft](https://kbspec.kabatasoft.com) gestionara posteriormente
  su repositorio documental y nuevos requerimientos mediante su flujo oficial.
  No se instalo, inicializo ni configuro KBSpec.
- Trabajar sobre esta carpeta, no sobre `agile-talent-360.worktrees` ni sesiones
  de Copilot. No hay funcionalidades del producto pendientes de recuperar alli.

### Comprobacion de consolidacion

Los dos worktrees registrados parten de `d72774f`, ancestro de main, sin commits
exclusivos. El de reportes esta limpio. El de entrevistas conserva 10 archivos
modificados y 3 nuevos: son borradores antiguos, algunos con conflictos de stash;
sus implementaciones fueron integradas/superadas por `b6de1db`, `435e286`,
`b385eb8` y la correccion temporal `23cae7a`. No deben copiarse ni ejecutarse.
El stash existente se conservo sin aplicarlo. Se revisaron las carpetas de cinco
sesiones relacionadas; el antiguo worktree de diagnostico ya no existe y su
correccion esta en main. El bundle historico de migracion tambien apunta a un
ancestro. Por autorizacion del operador, una prueba Chrome/HTTPS ad hoc permanece
como evidencia local de sesion, fuera de Git; no es requisito para operar ni
ejecutar las suites versionadas. No se elimino ningun worktree ni stash.

## Arquitectura y puntos de entrada

- ASP.NET Core 8, EF Core/Npgsql, PostgreSQL 16 y ASP.NET Core Identity.
- React 18, TypeScript, Vite 6, Tailwind CSS y Nginx; Docker Compose; Metabase
  v0.65.7 separado del Compose de la aplicacion. Herramientas operativas: Node 20+.
- Backend: [Program.cs](../backend/src/AgileTalent360.WebApi/Program.cs).
  Dentro de `backend/src/AgileTalent360.WebApi/`, consultar `Controllers/`,
  `Services/`, `DTOs/`, `Models/`, `Domain/DomainWorkflowRules.cs` y `Common/`.
- Frontend: [main.tsx](../frontend/src/main.tsx) ->
  [App.tsx](../frontend/src/App.tsx); pantallas en `frontend/src/pages/`,
  clientes HTTP en `frontend/src/services/` y componentes en `frontend/src/components/`.

### Mapa funcional implementado

Los nombres siguientes corresponden a archivos `.cs` reales bajo `Controllers/`
y `Services/` del backend; las pantallas estan bajo `frontend/src/pages/`.

| Modulo | Controlador / servicio | Pantalla |
| --- | --- | --- |
| Clientes y contactos | ClientsController / ClientManagementService | CrmPage.tsx |
| Oportunidades | OpportunitiesController / OpportunityManagementService | OpportunitiesPage.tsx |
| Contratos | ContractsController / ContractManagementService | ContractsPage.tsx |
| Servicios contratados | ServicesController / ServiceManagementService | ServicesPage.tsx |
| Vacantes | VacanciesController / VacancyManagementService | VacanciesPage.tsx |
| Candidatos y postulaciones | CandidatesController, ApplicationsController / CandidateAndApplicationService | CandidatesPage.tsx |
| Entrevistas | InterviewsController / InterviewManagementService | InterviewsPage.tsx |
| Decisiones y seguimiento BPM | ClientDecisionsController / ClientDecisionManagementService | ClientDecisionsPage.tsx |
| ERP: ingresos, costos, rentabilidad | ErpController / ErpManagementService | ErpPage.tsx |
| Dashboard gerencial | DashboardController / HomeDashboardService | DashboardPage.tsx |
| Reportes y CSV | ReportsController / ManagementReportService, CsvExportBuilder | ReportsPage.tsx |
| Auditoria | AuditController / AuditQueryService, AuditService | AuditPage.tsx |
| Usuarios y autenticacion | AuthController, UsersController / Security/IdentityAdministration | UsersPage.tsx; login en frontend/src/components/common/LoginScreen.tsx |

## Datos, seguridad y contratos que deben preservarse

- Modelo: [ApplicationDbContext.cs](../backend/src/AgileTalent360.WebApi/Data/ApplicationDbContext.cs).
  Cuatro migraciones y snapshot versionados en `Data/Migrations/`: fundamento,
  consolidacion BTI29/equipos, ERP e Identity. Identity agrega siete tablas AspNet.
  El arranque rechaza migraciones pendientes; no aplicar cambios de esquema sin autorizacion.
- Politicas y matriz exhaustiva: [PermissionCatalog.cs](../backend/src/AgileTalent360.WebApi/Security/PermissionCatalog.cs).
  Administrador: gestion y operacion; Gerencia: indicadores/reportes/finanzas en lectura;
  Comercial: CRM/contratos; Reclutamiento: talento/PII autorizada; Auditor:
  trazabilidad de solo lectura y detalles sensibles restringidos.
- [Contrato de seguridad](../backend/security-contract.txt) e
  [IdentitySecurityConfiguration.cs](../backend/src/AgileTalent360.WebApi/Security/IdentitySecurityConfiguration.cs):
  cookies HttpOnly/Secure/SameSite=Strict, 30 minutos absolutos, CSRF obligatorio
  en mutaciones incluido login, bloqueo y limites de intentos. Permisos en servidor,
  no solo botones; logout invalida sesiones de la cuenta. No guardar tokens en localStorage.
  Usar [auth.ts](../frontend/src/services/auth.ts), no crear clientes HTTP paralelos.
- El administrador real ya existe: no reinicializarlo, reemplazarlo ni usar sus
  credenciales en pruebas. Usuarios adicionales se administran desde Usuarios.
- Mantener auditoria inmutable, actores historicos demo no verificados y exportaciones
  registradas sin contenido confidencial. Preservar todas las filas existentes:
  originales BTI29 (8 vacantes/15 postulaciones), DEC-0001/0002, INT-0003, ERP,
  cuentas y roles; los totales actuales pueden incluir registros posteriores.
- No confundir contrato con cobro, entrevista favorable/decision con contratacion,
  ni estimaciones Bizagi con tiempos observados. Mantener postulaciones multiples,
  exclusion de anomalias temporales y separacion CRC/USD.

## Operacion local y materiales privados

Seguir [README](../README.md), [Compose](../docker-compose.yml) y
  [guia operativa](../scripts/operations.txt). Conservar el `.env` local ignorado;
  no copiarlo a documentos ni reemplazarlo con la plantilla.

```bash
docker compose up -d db backend frontend
docker start metabase-taller4
docker compose ps
```

Aplicacion: **https://localhost:3443**; salud: `/api/health`.
HTTP 3000 redirige a HTTPS; API sin puerto propio publicado. Metabase:
**http://localhost:3001**; PostgreSQL: loopback 5432. Es demostracion local,
no infraestructura publica de produccion; no desactivar TLS/CSRF para facilitar UX.

PostgreSQL reside en `agile_talent_postgres_data`; claves Data Protection en
`agile_talent_identity_keys`; H2 de Metabase en `metabase-taller4-data`
(`/metabase-data/metabase.db/metabase.db.mv.db`). TLS esta fuera de Git bajo
`~/.config/agile-talent360/tls`; respaldos privados bajo
`~/.local/share/agile-talent360/backups`. No trasladar estos materiales al codigo.
Metabase conserva preguntas, dashboards y conexiones; su conexion PostgreSQL usa
`metabase_reader`, solo lectura de negocio y sin acceso a las siete tablas Identity.
No copiar H2 en caliente ni eliminar volumenes/claves: afectan recuperacion y sesiones.

### Comandos existentes (no ejecutados de nuevo para esta transferencia)

```bash
dotnet build backend/AgileTalent360.sln
dotnet test backend/AgileTalent360.sln
(cd frontend && npm run build)
node --test scripts/recovery.test.mjs
node scripts/recovery.mjs list
node scripts/recovery.mjs backup --allow-service-pause
node scripts/recovery.mjs verify /ruta/absoluta/BACKUP
node scripts/recovery.mjs restore-test /ruta/absoluta/BACKUP
```

Las pruebas requieren `TEST_POSTGRES_CONNECTION` exclusivamente aislada, con
host/puerto/usuario/base protegidos por las validaciones documentadas en README;
nunca apuntarla a la base principal. Evidencia del 6D: 65/65 pruebas .NET y 14/14
operativas; restauracion PostgreSQL/H2 y navegacion/roles HTTPS comprobadas.
No repetir E2E completos por cambios documentales. El respaldo pausa brevemente
API/Metabase y verifica su recuperacion; el ensayo restaura solo en recursos
nuevos sin red/puertos. No ejecutar esas pausas sin acordar la ventana.

## Etapa siguiente: UX, visual y demostracion

Base aprobada: sidebar oscuro con ondas/degradados, violeta/electrico/cyan,
Inter, cards suaves, badges y drawers. Referencias efectivas:
[Tailwind](../frontend/tailwind.config.js), [CSS](../frontend/src/index.css) y
`frontend/src/components/layout/` (MainLayout, Sidebar, Header, TopWaveBanner).
Reutilizar estos patrones antes de proponer cambios de identidad.

El trabajo pendiente se limita a perfeccionamiento visual/UX, accesibilidad,
responsividad, consistencia de mensajes y documentacion/guion de demostracion
academica, mediante nuevos requerimientos de KBSpec. Por ajustes esteticos,
**no alterar datos, reglas de negocio, autenticacion, permisos, contratos HTTP/DTO,
migraciones ni la trazabilidad**. No crear modulos nuevos, desactivar protecciones,
desplegar publicamente ni generar expedientes ficticios de los bloques terminados.
